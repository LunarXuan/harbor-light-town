using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

// Only Change writes configuration. Never touch trust settings, project files or transcripts.
internal static class Connect
{
    const string Group = "HarborLight";
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

    internal static string ConfigPath(string tool, string home)
    {
        string root;
        switch (tool)
        {
            case "codex": root = Environment.GetEnvironmentVariable("CODEX_HOME"); break;
            case "claude": root = Environment.GetEnvironmentVariable("CLAUDE_CONFIG_DIR"); break;
            case "antigravity": root = Path.Combine(home, ".gemini", "config"); break;
            case "deepseek":
                root = Environment.GetEnvironmentVariable("DSH_HOME");
                if (String.IsNullOrWhiteSpace(root)) root = Path.Combine(home, ".dsh");
                else if (root == "~") root = home;
                else if (root.StartsWith("~/") || root.StartsWith(@"~\"))
                    root = Path.Combine(home,root.Substring(2).TrimStart('/','\\'));
                if (!Absolute(root)) throw new InvalidDataException("找不到 DeepSeek Harness 的配置目录，请检查 DSH_HOME 路径。");
                return Path.Combine(Path.GetFullPath(root), "profiles", "web", "cordis.patch.yml");
            default: throw new ArgumentException("未识别的工具。");
        }
        if (String.IsNullOrEmpty(root))
            root = Path.Combine(home, tool == "codex" ? ".codex" : ".claude");
        if (!Absolute(root)) throw new InvalidDataException("找不到配置目录，请检查工具的配置路径。");
        return Path.Combine(Path.GetFullPath(root), tool == "claude" ? "settings.json" : "hooks.json");
    }

    static bool Absolute(string path)
    {
        return !String.IsNullOrEmpty(path) && Regex.IsMatch(path, @"^(?:[A-Za-z]:[\\/]|\\\\[^\\]+\\[^\\]+)");
    }

    static object Handler(string tool, string exe, string state)
    {
        // Claude's exec form passes argv and stdin directly, independent of Git Bash.
        if (tool == "claude")
            return new { type = "command", command = exe, args = new[] { "--signal", tool, state }, @async = true, timeout = 3 };

        // CALL avoids cmd's special treatment of a quoted first token after /c.
        // Reject variable expansion and shell operators in the nested command.
        if (exe.IndexOfAny("%!^&|<>$“”\u0060".ToCharArray()) >= 0)
            throw new InvalidDataException("请把程序移到路径中不含命令行特殊符号的目录，再重新关联。");
        string cmd = "\"" + exe + "\" --signal " + tool + " " + state;
        if (tool == "antigravity") return new { type = "command", command = cmd, timeout = 3 };
        string shell = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        if (!Regex.IsMatch(shell, @"^[a-zA-Z]:\\[a-zA-Z0-9_.\\-]+$"))
            throw new InvalidDataException("无法识别系统命令路径，未修改设置。");
        // Codex CLI 0.142 skips the whole handler when async is set.
        return new { type = "command", command = shell + " /d /v:off /c call " + cmd, timeout = 3 };
    }

    internal static string Template(string tool, string exe)
    {
        if (tool == "deepseek") return DeepSeekItem(exe, Environment.NewLine);
        if (tool != "codex" && tool != "claude" && tool != "antigravity") throw new ArgumentException("未识别的工具。");
        if (!Absolute(exe) || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
            exe.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || exe.Contains("$" + "{CLAUDE_"))
            throw new InvalidDataException("请使用本机程序的完整 EXE 路径。");
        exe = Path.GetFullPath(exe);
        bool google = tool == "antigravity";
        var events = new Dictionary<string, object>();
        Action<string,string> add = delegate(string name, string state)
        {
            object handler = Handler(tool, exe, state);
            if (!google) handler = new { hooks = new[] { handler } };
            events.Add(name, new[] { handler });
        };
        add(google ? "PreInvocation" : "UserPromptSubmit", "running");
        if (!google) add("PermissionRequest", "input");
        add("Stop", "done");
        if (tool == "claude") add("StopFailure", "error");
        string body = new JavaScriptSerializer().Serialize(new Dictionary<string,object> { { google ? Group : "hooks", events } });
        return Parser.Parse(body).Render(0, Environment.NewLine, true);
    }

    internal static string Status(string tool, string exe, string home)
    {
        try
        {
            string state;
            byte[] before = Read(ConfigPath(tool, home));
            if (tool == "deepseek")
                MergeDeepSeek(before == null ? "" : Decode(before), exe, false, out state);
            else Merge(Decode(before), Template(tool, exe), tool, true, out state);
            return state;
        }
        catch (Exception) { return "manual"; }
    }

    internal static string Change(string tool, bool install, string exe, string home)
    {
        string path = ConfigPath(tool, home);
        byte[] before = Read(path);
        if (tool == "deepseek") return ChangeDeepSeek(path, before, install, exe);
        string original = Decode(before), status;
        string template = Template(tool, exe);
        string result = Merge(original, template, tool, install, out status);
        if (result == original) return install ? "已经配置，无需重复添加。" : "未找到本程序的配置。";
        Merge(result, template, tool, true, out status);
        if (status != (install ? "connected" : "off")) throw Manual();
        Write(path, before, result);
        if (!install) return "已解除与本程序的关联，请重新打开对应工具。";
        if (tool == "codex") return "已配置，请重启 Codex 并在 /hooks 中检查、信任新增命令。";
        if (tool == "antigravity") return "已配置，请重新打开 Antigravity 并检查 Hooks。";
        return "已配置，请重新打开 Claude Code 并检查 /hooks。";
    }

    const string WebStart = "# >>> HarborLight / dsh web";
    const string WebEnd = "# <<< HarborLight / dsh web";
    const string WebId = "harbor-town-monitor";
    static readonly Regex EmptyList = new Regex(@"^ *\[[ \t]*\](?:[ \t]+(?:#.*)?)?$");

    static string DeepSeekPlugin(string exe)
    {
        if (!Absolute(exe) || !exe.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("找不到程序目录。请重新打开悬浮窗。");
        return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(exe)), "deepseek", "harbor.mjs");
    }

    static string DeepSeekItem(string exe, string nl)
    {
        // JSON string literals are valid double-quoted YAML scalars.
        string name = new JavaScriptSerializer().Serialize(DeepSeekPlugin(exe).Replace('\\','/'));
        return "- insert:" + nl + "    - id: " + WebId + nl + "      name: " + name;
    }

    static string ChangeDeepSeek(string path, byte[] before, bool install, string exe)
    {
        if (install && !File.Exists(DeepSeekPlugin(exe)))
            throw new InvalidDataException("缺少 DeepSeek 插件。请完整解压程序，保留同目录的 deepseek 文件夹。");
        if (before == null && !install) return "未找到与本程序的关联。";
        // A previously absent profile patch should remain a usable empty list after disconnect.
        string text = before == null ? "[]" + Environment.NewLine : Decode(before), state;
        string result = MergeDeepSeek(text,exe,install,out state);
        if (result == text) return install ? "已关联 DeepSeek Harness Web。" : "未找到与本程序的关联。";
        MergeDeepSeek(result,exe,false,out state);
        if (state != (install ? "connected" : "off")) throw Manual();
        Write(path,before,result);
        return install ? "已关联，请重启 DeepSeek Harness Web。" : "已解除关联，请重启 DeepSeek Harness Web。";
    }

    // Do not parse and re-serialize the user's YAML. Only splice a complete, owned list
    // entry at a document boundary. Any edits inside the marked section stop automatic removal.
    static string MergeDeepSeek(string text, string exe, bool install, out string state)
    {
        state = "off";
        int start = text.IndexOf(WebStart,StringComparison.Ordinal);
        if (start >= 0)
        {
            if (start > 0 && text[start-1] != '\n') throw Manual();
            int eol = text.IndexOf('\n',start);
            if (eol < 0) throw Manual();
            string sep = text[eol-1]=='\r' ? "\r\n" : "\n";
            string header = text.Substring(start,eol-start).TrimEnd('\r');
            string old = null;
            if (header != WebStart)
            {
                if (!header.StartsWith(WebStart+" |",StringComparison.Ordinal)) throw Manual();
                old = header.Substring(WebStart.Length+2);
                if (!EmptyList.IsMatch(old)) throw Manual();
            }
            string block = header + sep + DeepSeekItem(exe,sep) + sep + WebEnd;
            if (text.IndexOf(block,start,StringComparison.Ordinal) != start)
                throw new InvalidDataException("DeepSeek 已关联其他路径，或关联配置有改动。已保留原设置。");
            int end = start + block.Length;
            string tail = text.Substring(end);
            int ending = tail.StartsWith("\r\n",StringComparison.Ordinal) ? 2 :
                tail.StartsWith("\n",StringComparison.Ordinal) ? 1 : 0;
            if (tail.Length > 0 && ending == 0) throw Manual();
            string left = text.Substring(0,start), rest = tail.Substring(ending);
            bool hasEntries;
            if (CheckWebList(left+rest,out hasEntries) != null) throw Manual();
            state = "connected";
            if (install) return text;
            if (old == null)
            {
                string original = left + rest;
                if (hasEntries) return original;
                // DSH rejects a present patch that contains only whitespace/comments.
                // Keep all original text, then supply the required empty sequence.
                if (original.Length == 0) return "[]" + sep;
                return original.EndsWith("\n",StringComparison.Ordinal) ?
                    original + "[]" + sep : original + sep + "[]";
            }
            // A user may have appended rows after connecting. Keep any inline comment,
            // but don't restore [] in front of an actual list.
            if (hasEntries) old = Regex.Replace(old, @"^ *\[[ \t]*\]", "");
            return left + old + tail;
        }
        bool existing;
        Match empty = CheckWebList(text,out existing);
        if (!install) return text;
        string nl = text.Contains("\r\n") ? "\r\n" : "\n";
        string section = nl + DeepSeekItem(exe,nl) + nl + WebEnd;
        if (empty == null) return WebStart + section + nl + text;
        // Keep the literal original [] line, including indentation and inline comment,
        // in the start marker so we can restore its exact bytes.
        string line = empty.Value.TrimEnd('\r');
        return text.Substring(0,empty.Index) + WebStart + " |" + line + section + text.Substring(empty.Index+line.Length);
    }

    // Accept the documented block list (patches by id, or insert lists), an empty
    // sequence, or comments only. Treat other root shapes as unsupported.
    static Match CheckWebList(string text, out bool rows)
    {
        rows = false;
        Match empty = null;
        if (text.Contains(WebStart) || text.Contains(WebEnd) || Regex.IsMatch(text,@"\r(?!\n)|[\x00-\x08\x0b\x0c\x0e-\x1f]"))
            throw Manual();
        bool expectInsert = false;
        foreach (Match match in Regex.Matches(text,@"(?m)^.+$"))
        {
            string line = match.Value.TrimEnd('\r'), trim = line.TrimStart(' ');
            if (trim.Length == 0 || trim.StartsWith("#",StringComparison.Ordinal)) continue;
            if (line.Contains(WebId) || line.IndexOf("deepseek/harbor.mjs",StringComparison.OrdinalIgnoreCase)>=0)
                throw new InvalidDataException("DeepSeek 中已有同名关联，已保留原设置。");
            if (empty != null) throw Manual();
            if (!rows && EmptyList.IsMatch(line))
            {
                empty=match;
                continue;
            }
            if (expectInsert)
            {
                if (!Regex.IsMatch(line,@"^ +- +(?:id|name): +[^#\s]")) throw Manual();
                expectInsert = false;
            }
            if (line[0]==' ' && rows && trim[0]!='\t') continue;
            if (Regex.IsMatch(line,@"^- +insert: *(?:#.*)?$")) expectInsert=true;
            else if (!Regex.IsMatch(line,@"^- +id: +[^#\s]") && !Regex.IsMatch(line,@"^- +insert: +\[[ \t]*\](?: +#.*)? *$")) throw Manual();
            rows=true;
        }
        if (expectInsert) throw Manual();
        return empty;
    }

    static InvalidDataException Manual()
    {
        return new InvalidDataException("现有设置的格式无法安全识别，已保留原文件。");
    }

    static byte[] Read(string path)
    {
        try
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("设置文件是指向其他位置的链接，已保留原文件。");
            return File.ReadAllBytes(path);
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    static bool HasBom(byte[] data)
    {
        return data != null && data.Length >= 3 && data[0] == 239 && data[1] == 187 && data[2] == 191;
    }

    static string Decode(byte[] bytes)
    {
        if (bytes == null) return "{}" + Environment.NewLine;
        int start = HasBom(bytes) ? 3 : 0;
        try { return Utf8.GetString(bytes, start, bytes.Length-start); }
        catch (DecoderFallbackException) { throw Manual(); }
    }

    static void Write(string path, byte[] before, string text)
    {
        string dir = Path.GetDirectoryName(path);
        Directory.CreateDirectory(dir);
        string temp = Path.Combine(dir, Path.GetRandomFileName());
        bool created = false;
        try
        {
            using (var fs = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                if (HasBom(before)) fs.Write(before, 0, 3);
                byte[] body = Utf8.GetBytes(text);
                fs.Write(body, 0, body.Length);
                fs.Flush(true);
            }
            if (before == null) { File.Move(temp, path); created = false; return; }
            // ReplaceFile backs up the actual previous file and preserves its ACL.
            string backup = path + ".HarborLight-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff") + ".bak";
            using (var hold = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete))
            {
                byte[] current = Read(path);
                if (current == null || !before.SequenceEqual(current))
                    throw new IOException("配置已被其他程序修改，请刷新后重试。");
                File.Replace(temp, path, backup);
                created = false;
            }
        }
        finally { if (created && File.Exists(temp)) File.Delete(temp); }
    }

    static string Merge(string text, string template, string tool, bool install, out string state)
    {
        Node root = Parser.Parse(text), wanted = Parser.Parse(template).Children[0];
        Node hooks = root.Child(wanted.Name);
        if (hooks != null && hooks.Kind != '{') throw Manual();
        state = "off";
        if (hooks == null)
        {
            if (install) root.Add(wanted);
        }
        else if (tool == "antigravity")
        {
            if (!hooks.Same(wanted))
                throw new InvalidDataException("已有其他 HarborLight 关联，已保留原设置。");
            state = "connected";
            if (!install) root.Remove(hooks);
        }
        else
        {
            int found = 0;
            foreach (Node part in wanted.Children)
            {
                Node groups = hooks.Child(part.Name);
                if (groups == null)
                {
                    if (install) hooks.Add(part);
                    continue;
                }
                if (groups.Kind != '[') throw Manual();
                Node target = part.Children[0];
                var ours = new List<Node>();
                foreach (Node group in groups.Children)
                {
                    Node handlers = group.Child("hooks");
                    if (handlers == null || handlers.Kind != '[') throw Manual();
                    if (group.Same(target)) { ours.Add(group); continue; }
                    foreach (Node handler in handlers.Children)
                    {
                        Node cmd = handler.Child("command");
                        if (cmd != null && cmd.Kind != '"') throw Manual();
                        Node args = handler.Child("args");
                        bool similar = (cmd != null && cmd.Value.Contains("--signal " + tool + " ")) ||
                            (args != null && args.Kind == '[' && args.Children.Count >= 2 &&
                             args.Children[0].Value == "--signal" && args.Children[1].Value == tool);
                        if (similar)
                            throw new InvalidDataException("检测到其他版本或路径的关联，已保留原设置。请先在原程序的“AI 设置”中点“解除”。");
                    }
                }
                if (ours.Count > 0) ++found;
                if (install && ours.Count == 0) groups.Add(target);
                if (!install && ours.Count != 0)
                {
                    foreach (var own in ours) groups.Remove(own);
                    if (groups.Children.Count == 0) hooks.Remove(groups);
                }
            }
            state = found == wanted.Children.Count ? "connected" : found == 0 ? "off" : "manual";
            if (!install && found != 0 && hooks.Children.Count == 0) root.Remove(hooks);
        }
        if (!root.Changed()) return text;
        return text.Substring(0,root.Start) + root.Render(0, text.Contains("\r\n") ? "\r\n" : "\n") + text.Substring(root.End);
    }

    // Preserve lexemes of untouched values, including large numbers and escaped text.
    // JavaScriptSerializer alone accepts duplicate keys and rewrites legacy date strings.
    sealed class Node
    {
        internal string Name, Value, Raw;
        internal char Kind;
        internal List<Node> Children;
        internal int Start, End;
        bool dirty;
        internal Node Child(string key)
        {
            if (Kind != '{') throw Manual();
            return Children.Find(child => child.Name == key);
        }
        internal void Add(Node n) { Children.Add(n); dirty = true; }
        internal void Remove(Node n) { Children.Remove(n); dirty = true; }
        internal bool Changed() { return dirty || (Children != null && Children.Any(c => c.Changed())); }
        internal bool Same(Node n)
        {
            if (n == null || Kind != n.Kind) return false;
            if (Children == null) return Value == n.Value;
            if (Children.Count != n.Children.Count) return false;
            for (int i=0; i<Children.Count; i++)
            {
                Node x = Children[i];
                if (!x.Same(Kind == '{' ? n.Child(x.Name) : n.Children[i])) return false;
            }
            return true;
        }
        internal string Render(int depth, string nl, bool format = false)
        {
            if (Children == null || (!format && !Changed())) return Raw;
            string pad = new String(' ', depth * 2);
            var serializer = new JavaScriptSerializer();
            var b = new StringBuilder().Append(Kind);
            for (int i=0; i<Children.Count; ++i)
            {
                var item = Children[i];
                if (i > 0) b.Append(',');
                b.Append(nl).Append(pad).Append("  ");
                if (Kind == '{') b.Append(serializer.Serialize(item.Name)).Append(": ");
                b.Append(item.Render(depth+1,nl,format));
            }
            if (Children.Count != 0) b.Append(nl).Append(pad);
            return b.Append(Kind == '{' ? '}' : ']').ToString();
        }
    }

    sealed class Parser
    {
        // Strict JSON: no comments, duplicate properties, bare keys, trailing commas or NaN.
        static readonly Regex Token = new Regex(
            @"\G(?:""(?>[^""\\\x00-\x1F]+|\\(?:[""\\/bfnrt]|u[0-9a-fA-F]{4}))*""|-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?|true|false|null)");
        readonly JavaScriptSerializer serializer = new JavaScriptSerializer();
        readonly string s;
        int p;
        Parser(string input) { s = input; }
        internal static Node Parse(string input)
        {
            var parser = new Parser(input);
            var node = parser.ReadValue(0);
            parser.Space();
            if (parser.p != input.Length || node.Kind != '{') throw Manual();
            return node;
        }
        void Space() { while (p < s.Length && " \t\r\n".IndexOf(s[p]) >= 0) ++p; }
        bool Eat(char c)
        {
            Space();
            if (p == s.Length || s[p] != c) return false;
            ++p; return true;
        }
        string Scalar()
        {
            var m = Token.Match(s,p);
            if (!m.Success) throw Manual();
            p += m.Length;
            if (m.Value[0] != '"') return m.Value;
            // Prefix prevents ASP.NET's legacy date auto-conversion.
            return serializer.Deserialize<string>("\"_" + m.Value.Substring(1)).Substring(1);
        }
        Node ReadValue(int depth)
        {
            Space();
            if (p == s.Length || depth > 100) throw Manual();
            var node = new Node { Kind = s[p], Start = p };
            bool obj = node.Kind == '{';
            if (obj || node.Kind == '[')
            {
                ++p;
                char close = obj ? '}' : ']';
                node.Children = new List<Node>();
                var seen = obj ? new HashSet<string>(StringComparer.Ordinal) : null;
                if (!Eat(close))
                {
                    do
                    {
                        string name = null;
                        if (obj)
                        {
                            Space();
                            if (p == s.Length || s[p] != '"') throw Manual();
                            name = Scalar();
                            if (!seen.Add(name) || !Eat(':')) throw Manual();
                        }
                        Node item = ReadValue(depth + 1);
                        item.Name = name;
                        node.Children.Add(item);
                    } while (Eat(','));
                    if (!Eat(close)) throw Manual();
                }
            }
            else node.Value = Scalar();
            node.End = p;
            node.Raw = s.Substring(node.Start, p - node.Start);
            return node;
        }
    }
}

