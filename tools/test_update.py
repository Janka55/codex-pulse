"""Exercise Windows update handoff with throwaway packages and a private Codex profile."""
from pathlib import Path
import hashlib, json, os, subprocess, tempfile, zipfile, uuid, time, shutil, sys
ROOT=Path(__file__).resolve().parents[1]
ZIP=ROOT/'dist/CodexPulse-Windows-x64-zh-CN.zip'
PLUGIN='plugins/codex-pulse/'
HOST=r'''
using System;
using System.IO;
using System.Threading;
using System.Reflection;
using System.Diagnostics;
[assembly: AssemblyVersion("VERSION.0")]
class TestHost {
    static int Main(string[] args){
        string prefix=@"Local\PulseFixture_TOKEN_";
        string nonce=Environment.GetEnvironmentVariable("CODEX_PULSE_HANDOFF");
        string dir=Environment.GetEnvironmentVariable("CODEX_HOME");
        if(nonce!=null){
            File.AppendAllText(Path.Combine(dir,"started"),"VERSION "+Environment.GetEnvironmentVariable("CODEX_PULSE_ROLLBACK")+"\n");
            if("VERSION".Equals("1.9.1") && Environment.GetEnvironmentVariable("FAIL_NEW")=="yes")return 1;
            using(var ready=EventWaitHandle.OpenExisting(prefix+nonce+"Ready"))ready.Set();
            Thread.Sleep(1000);return 0;
        }
        using(var ev=new EventWaitHandle(false,EventResetMode.AutoReset,prefix+args[0]+"Prepared")){
            File.WriteAllText(Path.Combine(dir,"waiting"),"ok");
            return ev.WaitOne(45000)?0:2;
        }
    }
}
'''
MOCK=r'''
function Get-ScheduledTask {
    if (Test-Path -LiteralPath "$env:CODEX_HOME\task") {
        [pscustomobject]@{TaskName=$taskName;Actions=@([pscustomobject]@{Execute=[IO.File]::ReadAllText("$env:CODEX_HOME\task");Arguments='--follow $(AppPid)'})}
    }
}
function Set-ScheduledTask {
    param($TaskName,$TaskPath,$Action)
    if ($env:FAIL_TASK -eq 'yes') { throw 'Blocked task update' }
    [IO.File]::WriteAllText("$env:CODEX_HOME\task",$Action[0].Execute)
}
'''
def sha(b):return hashlib.sha256(b).hexdigest()
def run(root,case):
    token=uuid.uuid4().hex
    home=root/'profile'
    home.mkdir()
    tmp=root/'tmp'
    tmp.mkdir()
    nonce=uuid.uuid4().hex
    env=dict(os.environ,CODEX_HOME=str(home),TMP=str(tmp),TEMP=str(tmp),FAIL_NEW='yes' if case=='rollback' else 'no',FAIL_TASK='yes' if case=='task' else 'no')
    cli=Path(os.environ['APPDATA'])/'npm/node_modules/@openai/codex/node_modules/@openai/codex-win32-x64/vendor/x86_64-pc-windows-msvc/bin/codex.exe'
    if not cli.exists():cli=shutil.which('codex.exe')
    def codex(*args):
        subprocess.run([str(cli),'plugin',*args],cwd=root,env=env,check=True,timeout=25,stdout=subprocess.DEVNULL)
    source=root/'Portable package 测试'
    archive=tmp/('CodexPulse-'+nonce+'.zip')
    for ver in ('1.9.0','1.9.1'):
        cs=root/'host.cs'
        cs.write_text(HOST.replace('VERSION',ver).replace('TOKEN',token))
        exe=root/'CodexPulse.exe'
        subprocess.run([str(Path(os.environ['WINDIR'])/'Microsoft.NET/Framework64/v4.0.30319/csc.exe'),
            '/nologo','/out:'+str(exe),str(cs)],check=True,cwd=root)
        with zipfile.ZipFile(ZIP) as z:
            blobs={name[len('CodexPulse/'):]:z.read(name) for name in z.namelist()}
        blobs[PLUGIN+'CodexPulse.exe']=exe.read_bytes()
        script=(ROOT/PLUGIN/'Update.ps1').read_text()
        assert "$prefix = 'Local\\CodexPulse_28B7167C_'" in script
        script=script.replace('CodexPulse_28B7167C_', 'PulseFixture_'+token+'_')
        script=script.replace("$ErrorActionPreference = 'Stop'", "$ErrorActionPreference = 'Stop'\n"+MOCK)
        script=script.replace("'CodexPulse-Follow-'", "'PulseFixture-"+token+"-'")
        blobs[PLUGIN+'Update.ps1']=script.encode()
        for name in ('plugin.json','.codex-plugin/plugin.json'):
            obj=json.loads(blobs[PLUGIN+name]);obj['version']=ver
            blobs[PLUGIN+name]=json.dumps(obj).encode()
        blobs.pop(PLUGIN+'release.json')
        blobs[PLUGIN+'release.json']=json.dumps(dict(language='zh-CN',version=ver,files={key:sha(b) for key,b in blobs.items()})).encode()
        if ver=='1.9.0':
            for key,b in blobs.items():
                p=source/key;p.parent.mkdir(exist_ok=True,parents=True);p.write_bytes(b)
        else:
            with zipfile.ZipFile(archive,'w',zipfile.ZIP_DEFLATED) as z:
                for key,b in blobs.items():z.writestr('CodexPulse/'+key,b)
                if case=='traversal':z.writestr('CodexPulse/../../escape','bad')
    cached=case in ('plugin','rollback','task')
    folder=source/PLUGIN
    cache=home/'plugins/cache/pulse-local/codex-pulse'
    if cached:
        codex('marketplace','add',str(source))
        codex('add','codex-pulse@pulse-local')
        folder=cache/'1.9.0'
        assert folder.is_dir()
        (home/'task').write_text(str(folder/'CodexPulse.exe'),encoding='utf-8')
    if case=='custom': (source/'mine.txt').write_text('keep')
    digest='0'*64 if case=='hash' else sha(archive.read_bytes())
    lock=None
    if case=='locked':
        import ctypes
        kernel=ctypes.WinDLL('kernel32',use_last_error=True)
        kernel.CreateFileW.restype=ctypes.c_void_p
        lock=kernel.CreateFileW(str(source),0x80000000,1,None,3,0x02000000,None)
        assert lock!=ctypes.c_void_p(-1).value
    owner=subprocess.Popen([str(folder/'CodexPulse.exe'),nonce],env=env,cwd=root)
    try:
        for i in range(100):
            if (home/'waiting').exists():break
            time.sleep(.05)
        result=subprocess.run(['powershell.exe','-NoProfile','-NonInteractive','-File',str(folder/'Update.ps1'),str(owner.pid),'0',nonce,'v1.9.1',digest],cwd=tmp,env=env,timeout=70,stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
        messages=result.stdout.decode('utf-8','replace')
        if case in ('portable','plugin'):assert result.returncode==0,messages
        else:assert result.returncode!=0,'Unexpected success'
        expected='1.9.1' if case in ('portable','plugin') else '1.9.0'
        assert json.loads((source/PLUGIN/'plugin.json').read_text())['version']==expected,messages
        if case in ('hash','custom','traversal'):
            assert owner.poll() is None and not (home/'started').exists(),messages
            if case=='custom':assert (source/'mine.txt').read_text()=='keep'
            assert not (root/'escape').exists()
        else:
            assert owner.poll()==0 and (home/'started').exists(),messages
            assert (home/'started').read_text().splitlines()[-1].strip()==('1.9.0 1' if expected=='1.9.0' else '1.9.1'),messages
        if cached:
            assert (home/'task').read_text(encoding='utf8')==str(cache/expected/'CodexPulse.exe'),messages
            assert (cache/expected/'CodexPulse.exe').exists(),messages
            assert [p.name for p in cache.iterdir()]==[expected],messages
        assert not list(root.glob('.pulse-*')),messages
        print('PASS',case,flush=True)
    finally:
        if lock:kernel.CloseHandle(ctypes.c_void_p(lock))
        if owner.poll() is None:owner.terminate()
        owner.wait()
        time.sleep(.5)
if __name__=='__main__':
    for case in sys.argv[1:] or ['portable','hash','custom','traversal','locked','plugin','rollback','task']:
        sandbox=tempfile.TemporaryDirectory(prefix='pulse-test-')
        try:
            run(Path(sandbox.name).resolve(),case)
        finally:
            # The Windows loader may keep the test executable mapped briefly after exit.
            for attempt in range(20):
                try:
                    sandbox.cleanup()
                    break
                except PermissionError:
                    if attempt==19: raise
                    time.sleep(.25)
