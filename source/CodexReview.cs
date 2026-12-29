using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using JsonMap = System.Collections.Generic.Dictionary<string, object>;

// Read the local Codex hook inventory. Only the summary leaves this class.
internal static class CodexReview
{
    const string PackageFamily = "OpenAI.Codex_2p2nqsd0c76g0";
    const int DeadlineMs = 15000;
    static readonly Encoding Utf8 = new UTF8Encoding(false, true);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int GetPackagesByPackageFamily(string family, ref int count, [Out] IntPtr[] names, ref int length, IntPtr buffer);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern int GetPackagePathByFullName(string fullName, ref int length, StringBuilder path);

    static string Desktop()
    {
        // Resolve the registered MSIX by publisher, never a similarly named process or a PATH entry.
        int count = 0, length = 0;
        if (GetPackagesByPackageFamily(PackageFamily, ref count, null, ref length, IntPtr.Zero) != 122 ||
            count < 1 || length < 1) return null;
        var names = new IntPtr[count];
        var buffer = Marshal.AllocHGlobal(checked(length * 2));
        try
        {
            if (GetPackagesByPackageFamily(PackageFamily, ref count, names, ref length, buffer) != 0) return null;
            for (int i = 0; i < count; i++)
            {
                string fullName = Marshal.PtrToStringUni(names[i]);
                int size = 0;
                if (GetPackagePathByFullName(fullName, ref size, null) != 122 || size < 1) continue;
                var path = new StringBuilder(size);
                if (GetPackagePathByFullName(fullName, ref size, path) != 0) continue;
                string exe = Path.Combine(path.ToString(), @"app\resources\codex.exe");
                if (File.Exists(exe)) return exe;
            }
        }
        finally { Marshal.FreeHGlobal(buffer); }
        return null;
    }

    static string FindServer()
    {
        try
        {
            string packaged = Desktop();
            if (packaged != null) return packaged;
        }
        catch (EntryPointNotFoundException) { }
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        if (String.IsNullOrEmpty(appData) || !Path.IsPathRooted(appData)) return null;
        string exe = Path.Combine(appData,
            @"npm\node_modules\@openai\codex\node_modules\@openai\codex-win32-x64\vendor\x86_64-pc-windows-msvc\bin\codex.exe");
        return File.Exists(exe) ? exe : null;
    }

    static object Get(object obj, string key)
    {
        var map = obj as JsonMap;
        object value;
        return map != null && map.TryGetValue(key, out value) ? value : null;
    }

    static object Single(object array)
    {
        var values = array as object[];
        return values != null && values.Length == 1 ? values[0] : null;
    }

    // Keep exact event + command pairs together, even when another tool uses the same flags.
    internal static string Summarize(string appExe, object[] hooks, Dictionary<string,string> details = null)
    {
        if (details != null) details.Clear();
        if (hooks == null) return "unknown";
        var template = new JavaScriptSerializer().DeserializeObject(Connect.Template("codex", appExe));
        var expected = new Dictionary<string,string>(StringComparer.Ordinal);
        foreach (var item in (JsonMap)Get(template, "hooks"))
        {
            string name = Char.ToLowerInvariant(item.Key[0]) + item.Key.Substring(1);
            object handler = Single(Get(Single(item.Value), "hooks"));
            string cmd = Get(handler, "command") as string;
            if (String.IsNullOrEmpty(cmd)) return "unknown";
            expected.Add(name, cmd);
        }
        var seen = new Dictionary<string,string>(StringComparer.Ordinal);
        bool review = false, disabled = false;
        foreach (var item in hooks)
        {
            string evt = Get(item, "eventName") as string, cmd;
            if (evt == null || !expected.TryGetValue(evt, out cmd) || !Object.Equals(Get(item, "source"), "user") ||
                !Object.Equals(Get(item, "command"), cmd) || !Object.Equals(Get(item, "handlerType"), "command")) continue;
            object enabled = Get(item, "enabled");
            if (!(enabled is bool) || seen.ContainsKey(evt)) return "unknown";
            switch (Get(item, "trustStatus") as string)
            {
                case "modified":
                case "untrusted": review = true; seen.Add(evt, "review"); break;
                case "trusted":
                    if (!(bool)enabled) disabled = true;
                    seen.Add(evt, (bool)enabled ? "ready" : "disabled");
                    break;
                default: return "unknown";
            }
        }
        if (seen.Count != 3 || expected.Count != 3) return "unknown";
        if (details != null) foreach (var row in seen) details.Add(row.Key, row.Value);
        return review ? "review" : disabled ? "disabled" : "ready";
    }

    static object ReadReply(Process process, Stopwatch elapsed, JavaScriptSerializer parser, int request)
    {
        while (elapsed.ElapsedMilliseconds < DeadlineMs)
        {
            var read = process.StandardOutput.ReadLineAsync();
            int timeout = Math.Max(1, DeadlineMs - (int)elapsed.ElapsedMilliseconds);
            if (!read.Wait(timeout) || read.Result == null) return null;
            object message = parser.DeserializeObject(read.Result);
            if (!Object.Equals(Get(message, "id"), request) || Get(message, "method") != null) continue;
            return Get(message, "error") == null ? Get(message, "result") : null;
        }
        return null;
    }

    internal static string Check(string appExe, string home, Dictionary<string,string> details = null)
    {
        if (details != null) details.Clear();
        try
        {
            string root = Path.GetDirectoryName(Connect.ConfigPath("codex", home));
            if (!Directory.Exists(root)) return "unknown";
            string cli = FindServer();
            if (cli == null) return "unknown";
            var start = new ProcessStartInfo(cli, "app-server --stdio") {
                WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardOutputEncoding = Utf8
            };
            start.EnvironmentVariables["CODEX_HOME"] = root;
            start.EnvironmentVariables.Remove("OPENAI_API_KEY");
            start.EnvironmentVariables.Remove("CODEX_API_KEY");
            start.EnvironmentVariables.Remove("RUST_LOG");
            var parser = new JavaScriptSerializer();
            var clock = Stopwatch.StartNew();
            using (var process = Process.Start(start))
            {
                try
                {
                    process.StandardError.BaseStream.CopyToAsync(Stream.Null);
                    var writer = new StreamWriter(process.StandardInput.BaseStream, Utf8) { AutoFlush = true, NewLine = "\n" };
                    writer.WriteLine(parser.Serialize(new {
                        id = 1, method = "initialize",
                        @params = new {
                            clientInfo = new { name = "harbor_light", title = "Harbor Light", version = "1.1.1" },
                            capabilities = new { experimentalApi = true }
                        }
                    }));
                    if (ReadReply(process, clock, parser, 1) == null) return "unknown";
                    writer.WriteLine("{\"method\":\"initialized\"}");
                    writer.WriteLine(parser.Serialize(new { id = 2, method = "hooks/list", @params = new { cwds = new[] { root } } }));
                    object result = ReadReply(process, clock, parser, 2);
                    object entry = Single(Get(result, "data"));
                    return Summarize(appExe, Get(entry, "hooks") as object[], details);
                }
                finally
                {
                    try { process.StandardInput.Close(); } catch (IOException) { }
                    if (!process.WaitForExit(350))
                    {
                        process.Kill();
                        process.WaitForExit(350);
                    }
                }
            }
        }
        catch (Exception) { return "unknown"; }
    }
}

