using System;

namespace CodexFloat
{
    internal static class PreviewTests
    {
        static int count;
        static void Is(string expected, string actual)
        {
            count++;
            if (expected != actual)
            {
                Console.Error.WriteLine("Case " + count + " expected [" + expected + "] got [" + actual + "]");
                Environment.ExitCode = 1;
            }
        }
        static void Main()
        {
            Loc.Set("zh-CN"); // This fixture also checks that user text survives unchanged.
            Is("正在检查 __init__.py · 2*3*4",Preview.Format("agentMessage","{\"text\":\"正在检查 __init__.py · 2*3*4\"}"));
            Is("已完成检查",Preview.Format("agentMessage","{\"text\":\"已完成检查\",\"status\":\"completed\"}"));
            Is("pwsh.exe private",Preview.Format("commandExecution","{\"title\":\"Update scripts\",\"command\":\"pwsh.exe private\",\"durationMs\":5000}"));
            Is("Review overlay",Preview.Format("plan","{\"text\":\"Review overlay\",\"plan\":[{\"step\":\"stale\"}]}"));
            Is("Inspect layout · +1 −0",Preview.Format("fileChange","{\"title\":\"Inspect layout\",\"changes\":[{\"path\":\"private/x.cs\",\"diff\":\"+ok\"}]}"));
            Is("Progress",Preview.Format("agentMessage","{\"text\":\"Progress\",\"questions\":[{\"title\":\"Confirm?\"}]}"));
            Is("git status --short --token private",Preview.Format("commandExecution","{\"command\":\"git status --short --token private\"}"));
            Is(null, Preview.Format("agentMessage", "{"));
            Is(null, Preview.Format("reasoning", "{\"text\":\"internal\"}"));
            Is(null, Preview.Format("functionCallOutput", "{\"text\":\"private\"}"));
            Is(null, Preview.Format("message", "{\"role\":\"developer\",\"content\":\"private\"}"));
            Is("压缩上下文", Preview.Format("contextCompaction", "{}"));
            Is("正在压缩上下文", Preview.Format("contextCompaction", "{}",false));
            Is("上下文已压缩", Preview.Format("contextCompaction", "{}",true));
            Is("正在压缩上下文", Preview.Format("compaction", "{\"status\":\"inProgress\"}"));
            Is("上下文已压缩", Preview.Format("contextCompaction", "{\"status\":\"completed\"}"));
            Is("压缩上下文失败", Preview.Format("contextCompaction", "{\"status\":\"failed\"}",true));
            Is("## **已修复**\n[登录问题](https://example.com)", Preview.Format("agentMessage", "{\"text\":\"## **已修复**\\n[登录问题](https://example.com)\"}"));
            Is("请求", Preview.Format("userMessage", "{\"content\":[{\"type\":\"text\",\"text\":\"请求\"},{\"type\":\"localImage\",\"path\":\"hidden\"},{\"type\":\"input_file\",\"file\":\"hidden\"}]}"));
            Is("1. 测试一\n2. 测试二", Preview.Format("plan", "{\"text\":\"1. 测试一\\n2. 测试二\"}"));
            Is("abc.cs (2)", Preview.Format("fileChange", "{\"changes\":[{\"path\":\"src/abc.cs\",\"diff\":\"private\"},{}],\"status\":\"completed\"}"));
            Is("pytest /private", Preview.Format("commandExecution", "{\"command\":\"pytest /private\",\"status\":\"inProgress\",\"aggregatedOutput\":\"private\"}"));
            Is("X:\\dir\\md.txt", Preview.Format("commandExecution", "{\"commandActions\":[{\"type\":\"read\",\"path\":\"X:\\\\dir\\\\md.txt\"}]}"));
            Is("wait", Preview.Format("collabAgentToolCall", "{\"tool\":\"wait\",\"prompt\":\"private\"}"));
            Is("子任务已完成", Preview.Format("subAgentActivity", "{\"kind\":\"completed\"}"));
            Is("子任务有新消息", Preview.Format("subAgentActivity", "{\"kind\":\"interacted\"}"));
            Is("正在检查数据库",Preview.Format("mcpToolCall","{\"arguments\":{\"title\":\"准备\"},\"progress\":{\"title\":\"正在检查数据库\"}}"));
            Is("这条也要标红", Preview.Format("userMessage", "{\"content\":[{\"type\":\"text\",\"text\":\"# Files mentioned by the user:\\nprivate\\n## My request:\\n这条也要标红\"},{\"type\":\"localImage\",\"path\":\"private\"}]}"));
            Is("〔音频〕",Preview.Format("userMessage","{\"content\":[{\"type\":\"localAudio\",\"path\":\"private\"}]}"));
            Is("〔已隐藏〕",Preview.Format("agentMessage","{\"text\":\"private\",\"moderation\":{\"display\":{\"mode\":\"hide\"}}}"));
            Is("a.cs → b.cs · +1 −1",Preview.Format("fileChange","{\"changes\":[{\"kind\":{\"type\":\"update\",\"move_path\":\"other/b.cs\"},\"path\":\"a.cs\",\"diff\":\"@@ -1 +1 @@\\n-before\\n+after\"}]}"));
            Is("a.md · +3 −0",Preview.Format("fileChange","{\"changes\":[{\"kind\":{\"type\":\"add\"},\"path\":\"a.md\",\"diff\":\"--- title\\n+++ second\\nthird\"}]}"));
            Is("b.cs",Preview.Format("commandExecution","{\"commandActions\":[{\"type\":\"unknown\"},{\"type\":\"read\",\"path\":\"b.cs\"}],\"status\":\"completed\"}"));
            Is("连接中断，正在重试",Preview.Format("error","{\"willRetry\":true,\"error\":{\"message\":\"private\"}}"));
            Is("多次重连失败，请检查网络",Preview.Error("{\"codexErrorInfo\":{\"responseTooManyFailedAttempts\":{\"httpStatusCode\":null}}}"));
            Is("连接出现问题，请检查网络",Preview.Error("{\"codexErrorInfo\":{\"responseStreamDisconnected\":{}}}"));
            Is(null,Preview.Format("hookPrompt","{\"text\":\"private\"}"));
            Is("private", Preview.Format("mcpToolCall", "{\"tool\":\"search\",\"arguments\":{\"query\":\"private\"},\"status\":\"inProgress\"}"));
            Is("private", Preview.Format("webSearch", "{\"action\":{\"type\":\"openPage\",\"url\":\"private\"}}"));
            Is("查看图片", Preview.Format("imageView", "{\"path\":\"private\"}"));
            Is("工具", Preview.Format("dynamicToolCall", "{\"status\":\"failed\"}"));
            Is("等待下一次检查", Preview.Format("sleep", "{}"));
            Is("等待你确认操作权限", Preview.Waiting("item/commandExecution/requestApproval", "{\"command\":\"private\"}"));
            Is("请选择", Preview.Waiting("agentMessage","{\"delivery\":\"async\",\"questions\":[{\"title\":\"请选择\"}]}"));
            Is("哪一个？", Preview.Waiting("request_user_input","{\"questions\":[{\"question\":\"哪一个？\"}]}"));
            Is(null, Preview.Waiting("request_user_input","{\"questions\":[{\"title\":\"请选择\"}],\"status\":\"completed\"}"));
            Is(null, Preview.Waiting("agentMessage", "{\"text\":\"需要帮助吗？\"}"));
            Is("可用额度已用完", Preview.Error("{\"codexErrorInfo\":\"usageLimitExceeded\"}"));
            Is("timeout private", Preview.Error("{\"error\":{\"message\":\"timeout private\"}}"));
            Is("标题", Preview.Format("userMessage","{\"text\":\"<environment_context>private</environment_context>标题\"}"));
            Is("完成\n```js\nprivate\n```", Preview.Clean("完成\n\x60\x60\x60js\nprivate\n\x60\x60\x60", 100));
            Is("access_token=private", Preview.Clean("access_token=private", 100));
            Is("sk-test-1234abcd", Preview.Clean("sk-test-1234abcd", 100));
            Is("这是sk-abcd-1234abcd，请妥善保管", Preview.Clean("这是sk-abcd-1234abcd，请妥善保管", 100));
            Is("查看链接https://example.com/path", Preview.Clean("查看链接https://example.com/path", 100));
            Is("标题…", Preview.Clean("标题" + new String('中', 8192), 3));
            Is("甲…", Preview.Clean("甲🙂乙", 3));
            Is("", Preview.Clean(null, 40));
            Is(200.ToString(), Preview.Format("agentMessage","{\"text\":\"" + new String('中', 200) + "\"}").Length.ToString());
            Is("检查新版浮窗是否恢复上次的模式和位置", Preview.Format("mcpToolCall", "{\"server\":\"node_repl\",\"tool\":\"js\",\"status\":\"inProgress\",\"arguments\":{\"title\":\"检查新版浮窗是否恢复上次的模式和位置\",\"code\":\"internal-code\"},\"result\":{\"text\":\"internal-output\"}}"));
            Is("检查界面", Preview.Format("dynamicToolCall","{\"arguments\":\"{\\\"title\\\":\\\"检查界面\\\"}\",\"status\":\"completed\"}"));
            Is("比较布局", Preview.Format("mcpToolCall","{\"tool\":\"js\",\"progress\":{\"title\":\"比较布局\"},\"status\":\"failed\"}"));
            Is("internal --token pw", Preview.Format("mcpToolCall","{\"tool\":\"js\",\"arguments\":{\"title\":\"internal --token pw\"}}"));
            Is("token=private", Preview.Format("mcpToolCall","{\"tool\":\"js\",\"arguments\":{\"title\":\"token=private\"}}"));
            Is("Preview.cs · +2 −1", Preview.Format("fileChange","{\"status\":\"completed\",\"changes\":[{\"kind\":{\"type\":\"update\"},\"path\":\"src/Preview.cs\",\"diff\":\"--- a/Preview.cs\\n+++ b/Preview.cs\\n@@ -1 +1,2 @@\\n-foo\\n+bar\\n+baz\\n\"}]}"));
            Is("A.cs, B.cs · +2 −1", Preview.Format("fileChange","{\"changes\":[{\"kind\":{\"type\":\"add\"},\"path\":\"D:/private/A.cs\",\"diff\":\"foo\\nbar\\n\"},{\"kind\":{\"type\":\"delete\"},\"path\":\"B.cs\",\"diff\":\"baz\\n\"}]}"));
            Is("pytest ../tests/test_login.py --token private", Preview.Format("commandExecution","{\"command\":\"pytest ../tests/test_login.py --token private\"}"));
            Is("Get-Content -LiteralPath 'D:/private/示例.cs'", Preview.Format("commandExecution","{\"status\":\"completed\",\"durationMs\":1500,\"command\":\"pwsh.exe -Command \\\"Get-Content -LiteralPath 'D:/private/示例.cs'\\\"\"}"));
            Is("dotnet build src/App.csproj", Preview.Format("commandExecution","{\"command\":\"dotnet build src/App.csproj\"}"));
            Is("node -e 'private()'", Preview.Format("commandExecution","{\"command\":\"node -e 'private()'\"}"));
            Is("cat path/.env.local", Preview.Format("commandExecution","{\"command\":\"cat path/.env.local\"}"));
            Is("查验截图", Preview.Format("plan","{\"plan\":[{\"step\":\"检查数据\",\"status\":\"completed\"},{\"step\":\"查验截图\",\"status\":\"in_progress\"},{\"step\":\"测试\",\"status\":\"pending\"}]}"));
            Is("wait", Preview.Format("collabAgentToolCall","{\"tool\":\"wait\",\"receiverThreadIds\":[\"privateA\",\"privateB\"]}"));
            Is("preview.png", Preview.Format("imageView","{\"path\":\"C:/private/preview.png\"}"));
            Is("设计.pdf", Preview.Format("userMessage","{\"content\":[{\"type\":\"attachment\",\"filename\":\"private/设计.pdf\"}]}"));
            Is("最新的开发文档", Preview.Format("webSearch","{\"action\":{\"type\":\"search\",\"query\":\"最新的开发文档\"}}"));
            Is("https://www.example.com/?token=private", Preview.Format("webSearch","{\"action\":{\"type\":\"openPage\",\"url\":\"https://www.example.com/?token=private\"}}"));
            Is("WPF", Preview.Format("webSearch","{\"action\":{\"type\":\"findInPage\",\"url\":\"https://example.com/private\",\"pattern\":\"WPF\"}}"));
            Is("password=private", Preview.Format("webSearch","{\"query\":\"password=private\"}"));
            Is("New-Item -ItemType File -Path .\\work\\testStop -Force | Out-Null",Preview.Format("commandExecution","{\"command\":\"New-Item -ItemType File -Path .\\\\work\\\\testStop -Force | Out-Null\",\"status\":\"completed\",\"durationMs\":2000}"));
            Is("Get-Process -Name CodexLyrics",Preview.Format("commandExecution","{\"command\":\"Get-Process -Name CodexLyrics\"}"));
            Is("Get-Content -Path X",Preview.Format("commandExecution","{\"command\":\"pwsh.exe -Command outer\",\"commandActions\":[{\"type\":\"unknown\",\"command\":\"Get-Content -Path X\"}]}"));
            Is("node -v",Preview.Format("commandExecution","{\"command\":[\"node\",\"-v\"]}"));
            Is("x = 2\nprint(x)",Preview.Format("mcpToolCall","{\"tool\":\"python\",\"arguments\":{\"code\":\"x = 2\\nprint(x)\"}}"));
            Is("A B C",Preview.SingleLine("A\r\nB\tC"));
            Is("第一行\n第二行",Preview.Expanded("commandExecution","{\"command\":\"echo\",\"aggregatedOutput\":\"第一行\\n第二行\"}","echo"));
            Is("src/a.cs\n-a\n+b",Preview.Expanded("fileChange","{\"changes\":[{\"path\":\"src/a.cs\",\"diff\":\"-a\\n+b\"}]}","a.cs"));
            Is("run()\n\nok",Preview.Expanded("mcpToolCall","{\"arguments\":{\"title\":\"执行\",\"code\":\"run()\"},\"result\":{\"content\":[{\"type\":\"text\",\"text\":\"ok\"},{\"type\":\"image\",\"data\":\"base64\"}]}}","执行"));
            Is(null,Preview.Expanded("commandExecution","{\"moderation\":{\"display\":{\"mode\":\"hide\"}},\"aggregatedOutput\":\"x\"}",""));
            Is("文字增量",Preview.Format("agentMessageDelta","{\"delta\":\"文字增量\"}"));
            Is("12 passed",Preview.Format("commandExecution","{\"command\":\"pytest -q\",\"aggregatedOutput\":\"start\\n12 passed\\n\"}",false));
            Is("pytest -q",Preview.Format("commandExecution","{\"command\":\"pytest -q\",\"aggregatedOutput\":\"start\\n12 passed\\n\"}",true));
            Is("second",Preview.Expanded("webSearch","{\"action\":{\"query\":\"first\",\"queries\":[\"first\",\"second\"]}}","first"));
            Is("print(5)",Preview.Format("mcpToolCall","{\"tool\":\"python\",\"title\":\"python\",\"arguments\":{\"code\":\"print(5)\"}}"));
            Is("用户原文…", Preview.Format("agentMessage","{\"text\":\"用户原文…\"}"));
            string question,outcome;
            EditStats edit;
            foreach(var sample in new[]{
                new[]{"agentMessage","{\"text\":\"a · +37 −12\"}"},
                new[]{"commandExecution","{\"command\":\"echo · +37 -12\"}"},
                new[]{"mcpToolCall","{\"title\":\"a · +37 −12\"}"},
                new[]{"fileChange","{\"changes\":[{\"path\":\"a · +37 −12\"}]}"},
                new[]{"fileChange","{\"title\":\"a · +37 −12\",\"changes\":[]}"}
            }) {
                Preview.Format(sample[0],sample[1],true,out question,out outcome,out edit);
                Is(null,edit==null?null:edit.Text);
            }
            Preview.Format("applyPatch","{\"title\":\"a · +37 −12\",\"changes\":[{\"diff\":\"+x\\n-y\\n+z\"}]}",true,out question,out outcome,out edit);
            Is("a · +37 −12",edit.Label);
            Is("2,1",edit.Added+","+edit.Removed);
            Console.WriteLine("Preview tests: {0} · {1}", count, Environment.ExitCode == 0 ? "PASS" : "FAIL");
        }
    }
}
