using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace CodexFloat
{
    // Read-only SQLite. Short queries release statements even on early termination.
    internal sealed class ReadDb : IDisposable
    {
        private const string Dll = "winsqlite3.dll";
        private const int ReadOnly = 1, UriFlag = 0x40, Row = 100, Done = 101, SqlNull = 5;
        private static readonly IntPtr Transient = new IntPtr(-1);
        private readonly object gate = new object();
        private IntPtr db;
        private readonly string path;
        private readonly bool liveWal;

        public ReadDb(string path)
        {
            this.path = path = Path.GetFullPath(path);
            if (!File.Exists(path)) throw new FileNotFoundException("SQLite database missing.", path);

            // Even SQLITE_OPEN_READONLY can create -shm and -wal for a closed WAL
            // database. Only use immutable for a *closed* WAL file without sidecars.
            // Live databases must see uncheckpointed data through SQLite's WAL reader.
            liveWal = File.Exists(path + "-wal");
            bool snapshot = false;
            if (!liveWal)
            {
                using (var f = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    f.Position = 18;
                    snapshot = f.ReadByte() == 2;
                }
            }
            CheckWal();
            string name = snapshot ? new Uri(path).AbsoluteUri + "?mode=ro&immutable=1" : path;
            try
            {
                Check(sqlite3_open_v2(Utf8(name), out db, ReadOnly | (snapshot ? UriFlag : 0), IntPtr.Zero));
                Check(sqlite3_busy_timeout(db, 120));
                Query("PRAGMA temp_store=MEMORY");
                Query("PRAGMA trusted_schema=OFF");
                Query("PRAGMA query_only=ON");
                Query("PRAGMA cache_size=-256");
                Check(sqlite3_set_authorizer(db, Authorize, IntPtr.Zero));
            }
            catch { Dispose(); throw; }
        }

        private void CheckWal()
        {
            if (liveWal != File.Exists(path + "-wal") || liveWal != File.Exists(path + "-shm"))
                throw new IOException("SQLite journal changed. Retry with a fresh connection.");
        }

        // Reject ATTACH, writes, and mutable pragmas, even if accidentally passed by a caller.
        private delegate int Authorizer(IntPtr ctx, int op, IntPtr a, IntPtr b, IntPtr schema, IntPtr trigger);
        private static readonly Authorizer Authorize = delegate(IntPtr ctx, int op, IntPtr a, IntPtr b, IntPtr schema, IntPtr trigger)
        {
            if (op == 20 || op == 21 || op == 31 || op == 33) return 0; // READ, SELECT, FUNCTION, RECURSIVE
            if (op == 19 && a != IntPtr.Zero)
            {
                switch (Marshal.PtrToStringAnsi(a).ToLowerInvariant())
                {
                    case "table_info": case "table_xinfo": case "index_list": case "index_info":
                        return 0;
                    case "query_only": case "database_list": case "data_version":
                    case "schema_version": case "user_version": case "journal_mode":
                        return b == IntPtr.Zero ? 0 : 1;
                }
            }
            return 1;
        };

        public List<string[]> Query(string sql, params string[] args)
        {
            return new List<string[]>(Rows(sql,args));
        }

        public IEnumerable<string[]> Rows(string sql, params string[] args)
        {
            lock (gate)
            {
                if (db == IntPtr.Zero) throw new ObjectDisposedException("ReadDb");
                if (String.IsNullOrWhiteSpace(sql) || sql.IndexOf('\0') >= 0) throw new ArgumentException("Invalid SQL.");
                CheckWal();
                if (args == null) args = new string[] { null };
                IntPtr stmt = IntPtr.Zero;
                try
                {
                    Check(sqlite3_prepare_v2(db, Utf8(sql), -1, out stmt, IntPtr.Zero));
                    if (stmt == IntPtr.Zero) throw new ArgumentException("Empty SQL statement.");
                    if (sqlite3_bind_parameter_count(stmt) != args.Length) throw new ArgumentException("SQL argument count mismatch.");
                    for (int i = 0; i < args.Length; i++)
                    {
                        if (args[i] == null) Check(sqlite3_bind_null(stmt, i + 1));
                        else
                        {
                            byte[] bytes = Utf8(args[i]);
                            Check(sqlite3_bind_text(stmt, i + 1, bytes, bytes.Length - 1, Transient));
                        }
                    }
                    int rc;
                    while ((rc = sqlite3_step(stmt)) == Row)
                    {
                        var row = new string[sqlite3_column_count(stmt)];
                        for (int i = 0; i < row.Length; i++)
                        {
                            if (sqlite3_column_type(stmt, i) == SqlNull) continue;
                            IntPtr ptr = sqlite3_column_text16(stmt, i);
                            if (ptr == IntPtr.Zero) throw new IOException("SQLite column conversion failed.");
                            row[i] = Marshal.PtrToStringUni(ptr,sqlite3_column_bytes16(stmt,i)/2);
                        }
                        yield return row;
                    }
                    if (rc != Done) Check(rc);
                }
                finally { if (stmt != IntPtr.Zero) sqlite3_finalize(stmt); }
            }
        }

        private static byte[] Utf8(string text) { return Encoding.UTF8.GetBytes(text + "\0"); }
        private void Check(int rc)
        {
            if (rc != 0) throw new IOException("SQLite " + rc + " " +
                (db == IntPtr.Zero ? "open failed" : Marshal.PtrToStringUni(sqlite3_errmsg16(db))));
        }

        public void Dispose()
        {
            lock (gate)
            {
                if (db != IntPtr.Zero) sqlite3_close_v2(db);
                db = IntPtr.Zero;
            }
            GC.SuppressFinalize(this);
        }
        ~ReadDb() { if (db != IntPtr.Zero) sqlite3_close_v2(db); }

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_open_v2(byte[] name, out IntPtr db, int flags, IntPtr vfs);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_close_v2(IntPtr db);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_busy_timeout(IntPtr db, int ms);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_set_authorizer(IntPtr db, Authorizer callback, IntPtr context);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern IntPtr sqlite3_errmsg16(IntPtr db);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int len, out IntPtr stmt, IntPtr tail);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_bind_parameter_count(IntPtr stmt);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_bind_text(IntPtr stmt, int index, byte[] bytes, int len, IntPtr destructor);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_bind_null(IntPtr stmt, int index);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_column_count(IntPtr stmt);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_column_type(IntPtr stmt, int index);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern IntPtr sqlite3_column_text16(IntPtr stmt, int index);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_column_bytes16(IntPtr stmt, int index);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_step(IntPtr stmt);
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32), DllImport(Dll)]
        private static extern int sqlite3_finalize(IntPtr stmt);
    }
}
