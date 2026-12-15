using System;
using System.IO;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace CodexFloat
{
    internal class UpdateTests : IProgress<int>
    {
        int last;
        void IProgress<int>.Report(int percent)
        {
            if(percent<=last || percent>100) throw new Exception("Invalid byte progress");
            last=percent;
        }
        static void Assert(bool value,string label){if(!value) throw new Exception(label);}
        internal static void Main(string[] args)
        {
            try { Run(args); }
            catch(Exception ex) {Console.Error.WriteLine(ex.GetType().Name+": "+ex.Message);Environment.ExitCode=1;}
        }
        static void Run(string[] args)
        {
            const string tag="v1.10.0",current="1.9.9";
            var name="CodexPulse-Windows-x64-zh-CN.zip";
            var asset=new { name=name, size=900, state="uploaded",digest="sha256:"+new string('a',64),
                browser_download_url=Release.Home+"/releases/download/"+tag+"/"+name };
            var json=new JavaScriptSerializer().Serialize(new { draft=false,prerelease=false,tag_name=tag,assets=new[]{asset} });
            Assert(Release.Parse(json,"zh-CN",current).Tag==tag,"numeric comparison");
            Assert(Release.Parse(json,"zh-CN","1.10.0")==null,"same version");
            Assert(Release.Parse(json,"zh-CN","2.0.0")==null,"downgrade");
            Assert(Release.Parse(json,"en",current)==null,"wrong locale");
            foreach(var bad in new[]{json.Replace("github.com","example.org"),json.Replace("sha256:","md5:"),
                json.Replace(tag,tag+"-beta"),json.Replace("\"draft\":false","\"draft\":true"),
                json.Replace("\"prerelease\":false","\"prerelease\":true"),json.Replace("uploaded","new")})
                Assert(Release.Parse(bad,"zh-CN",current)==null,"invalid release");
            Console.WriteLine("PASS: release versions, channel, host, asset, digest and locale");
            if(args.Length==0) return;
            var release=Release.Query("zh-CN","0.0.0");
            Assert(release!=null,"live GitHub metadata");
            var receiver=new UpdateTests();
            string file=Path.Combine(args[0],Guid.NewGuid().ToString("N")+".zip");
            try {
                release.Download(file,receiver);
                using(var sha=SHA256.Create())
                using(var stream=File.OpenRead(file))
                    Assert(BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant()==release.Digest,"GitHub digest");
                Assert(receiver.last==100,"download finished");
                Console.WriteLine("PASS: {0} {1} bytes and SHA-256",release.Tag,release.Size);
            } finally {File.Delete(file);}
        }
    }
}
