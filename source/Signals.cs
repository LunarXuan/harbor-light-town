using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

// A hook only reports state. No output is used to approve, deny or continue a turn.
internal static class Signals
{
    internal static string ChannelSuffix = "";
    const int MaxInput = 2 * 1024 * 1024;
    const int MaxPacket = 192;
    const int StdIn = -10, StdOut = -11;
    const uint PipeType = 3;

    [DllImport("kernel32.dll")] static extern IntPtr GetStdHandle(int code);
    [DllImport("kernel32.dll")] static extern uint GetFileType(IntPtr handle);
    [DllImport("kernel32.dll")] static extern bool PeekNamedPipe(IntPtr h, IntPtr buffer, int size, IntPtr bytesRead, out int available, IntPtr bytesLeft);
    [DllImport("kernel32.dll")] static extern bool ReadFile(IntPtr h, byte[] data, int count, out int read, IntPtr overlapped);
    [DllImport("kernel32.dll")] static extern bool WriteFile(IntPtr h, byte[] data, int count, out int wrote, IntPtr overlapped);

    static SecurityIdentifier User()
    {
        using (var id = WindowsIdentity.GetCurrent()) return id.User;
    }

    static string Name(SecurityIdentifier user)
    {
        return "HarborLights.Events." + user.Value + "." + ChannelSuffix;
    }

    static bool Valid(string tool, string state, string session)
    {
        if (tool != "codex" && tool != "claude" && tool != "antigravity" && tool != "deepseek" && tool != "demo") return false;
        if (state != "running" && state != "done" && state != "input" && state != "error" && state != "cancel" &&
            !(tool == "codex" && state == "permission")) return false;
        if (String.IsNullOrEmpty(session) || session.Length > 128) return false;
        foreach (char c in session)
            if (!(c >= '0' && c <= '9' || c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c == '-' || c == '.' || c == '_' || c == ':'))
                return false;
        return true;
    }

    // WinExe has no console. Use only inherited pipe handles, never open a terminal or a transcript.
    static string ReadHook()
    {
        IntPtr h = GetStdHandle(StdIn);
        if (GetFileType(h) != PipeType) return "";
        var limit = Stopwatch.StartNew();
        byte[] block = new byte[8192];
        using (var data = new MemoryStream())
        {
            while (limit.ElapsedMilliseconds < 400)
            {
                int available, got;
                if (!PeekNamedPipe(h, IntPtr.Zero, 0, IntPtr.Zero, out available, IntPtr.Zero)) break;
                if (available == 0)
                {
                    Thread.Sleep(4);
                    continue;
                }
                if (data.Length + available > MaxInput) return null;
                if (!ReadFile(h, block, Math.Min(available, block.Length), out got, IntPtr.Zero) || got == 0) break;
                data.Write(block, 0, got);
            }
            if (data.Length == 0 && limit.ElapsedMilliseconds >= 400) return null;
            return new UTF8Encoding(false, true).GetString(data.GetBuffer(), 0, (int)data.Length).TrimStart('\uFEFF');
        }
    }

    static string Field(Dictionary<string, object> json, string name)
    {
        object value;
        return json != null && json.TryGetValue(name, out value) ? value as string : null;
    }

    static bool Parse(string raw, string tool, ref string state, out string session)
    {
        session = "default";
        if (raw == null) return false;
        if (raw.Length == 0) return true;
        var json = new JavaScriptSerializer { MaxJsonLength = MaxInput }.DeserializeObject(raw) as Dictionary<string, object>;
        if (json == null || !String.IsNullOrEmpty(Field(json, "agent_id"))) return false;
        if (tool == "antigravity")
        {
            session = Field(json, "conversationId");
            string root = Field(json, "rootConversationId");
            if (!String.IsNullOrEmpty(root) && root != session) return false;
            string evt = Field(json, "hookEventName");
            if (evt == "Stop" || json.ContainsKey("terminationReason") || json.ContainsKey("fullyIdle"))
            {
                if (state != "done" || (evt != null && evt != "Stop")) return false;
                string reason = Field(json, "terminationReason");
                if (reason == "USER_CANCELED") state = "cancel";
                else if (reason == "ERROR" || reason == "MAX_INVOCATIONS" || reason == "MAX_FORCED_INVOCATIONS" ||
                         reason == "MAX_TOKEN_BUDGET_EXCEEDED") state = "error";
                else
                {
                    object idle;
                    if (!json.TryGetValue("fullyIdle", out idle) || !Object.Equals(idle, true)) return false;
                    if (reason != null && reason != "NO_TOOL_CALL" && reason != "TERMINAL_STEP_TYPE" &&
                        reason != "TERMINAL_CUSTOM_HOOK" && reason != "INJECTED_RESPONSE") return false;
                }
                return true;
            }
            if (evt == "PreToolUse")
            {
                object call;
                return state == "input" && json.TryGetValue("toolCall", out call) &&
                    Field(call as Dictionary<string, object>, "name") == "ask_question";
            }
            return evt == null || (state == "running" && evt == "PreInvocation");
        }

        session = Field(json, "session_id");
        string eventName = Field(json, "hook_event_name");
        switch (eventName)
        {
            case null: return true;
            case "UserPromptSubmit": return state == "running";
            case "Stop": return state == "done";
            case "Interrupt": return state == "cancel";
            case "StopFailure": return tool == "claude" && state == "error";
            case "PermissionRequest":
                if (state != "input") return false;
                // The event describes a request. It carries no subsequent approval decision.
                if (tool == "codex") state = "permission";
                return true;
            case "Elicitation": return tool == "claude" && state == "input";
            case "PreToolUse":
                string name = Field(json, "tool_name");
                return state == "input" && ((tool == "claude" && name == "AskUserQuestion") ||
                       (tool == "codex" && (name == "request_user_input" || name == "request_user_input_async")));
            case "Notification":
                string type = Field(json, "notification_type");
                return tool == "claude" && state == "input" && (type == "permission_prompt" ||
                       type == "agent_needs_input" || type == "elicitation_dialog" || type == "elicitation_url_dialog");
            default: return false;
        }
    }

    internal static int Send(string[] args)
    {
        bool google = args != null && args.Length >= 2 && args[1] == "antigravity";
        try
        {
            if (args == null || args.Length < 3 || args.Length > 4 || args[0] != "--signal") return 0;
            string tool = args[1], state = args[2], session;
            if (!Valid(tool, state, "default")) return 0;
            if (args.Length == 4) session = args[3];
            else if (!Parse(ReadHook(), tool, ref state, out session)) return 0;
            if (!Valid(tool, state, session)) return 0;

            SecurityIdentifier user = User();
            using (var pipe = new NamedPipeClientStream(".", Name(user), PipeDirection.InOut, PipeOptions.Asynchronous,
                                                        TokenImpersonationLevel.Identification))
            {
                pipe.Connect(90);
                // Refuse a spoofed listener even if it chose this user's pipe name.
                if (!user.Equals(pipe.GetAccessControl().GetOwner(typeof(SecurityIdentifier)))) return 0;
                byte[] packet = Encoding.ASCII.GetBytes(tool + "\t" + state + "\t" + session);
                pipe.Write(packet, 0, packet.Length);
                // Do not close the client before the listener accepts the connection.
                // A bounded acknowledgement also avoids a hanging WaitForPipeDrain.
                pipe.ReadAsync(new byte[1], 0, 1).Wait(100);
            }
        }
        catch (Exception) { /* A missing window or malformed hook must not alter the agent's action. */ }
        finally
        {
            if (google)
            {
                int n;
                WriteFile(GetStdHandle(StdOut), new byte[] { 123, 125 }, 2, out n, IntPtr.Zero);
            }
        }
        return 0;
    }

    static NamedPipeServerStream Open(string name, SecurityIdentifier user)
    {
        var acl = new PipeSecurity();
        acl.SetAccessRuleProtection(true, false);
        acl.SetOwner(user);
        acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null),
                                             PipeAccessRights.FullControl, AccessControlType.Deny));
        acl.AddAccessRule(new PipeAccessRule(user, PipeAccessRights.FullControl, AccessControlType.Allow));
        return new NamedPipeServerStream(name, PipeDirection.InOut, 1, PipeTransmissionMode.Message,
                                         PipeOptions.Asynchronous, MaxPacket, MaxPacket, acl);
    }

    internal static void Listen(Action<string, string, string> receive)
    {
        if (receive == null) return;
        SecurityIdentifier user = User();
        string name = Name(user);
        var thread = new Thread(delegate()
        {
            for (;;)
            {
                try
                {
                    using (var pipe = Open(name, user))
                    {
                        while (true)
                        {
                            pipe.WaitForConnection();
                            var bytes = new byte[MaxPacket];
                            var read = pipe.ReadAsync(bytes, 0, bytes.Length);
                            if (!read.Wait(500) || read.Result == 0 || !pipe.IsMessageComplete) break;
                            string[] fields = Encoding.ASCII.GetString(bytes, 0, read.Result).Split('\t');
                            if (fields.Length == 3 && Valid(fields[0], fields[1], fields[2]))
                                receive(fields[0], fields[1], fields[2]);
                            pipe.WriteByte(1);
                            pipe.Disconnect();
                        }
                    }
                }
                catch (Exception) { Thread.Sleep(80); }
            }
        });
        thread.IsBackground = true;
        thread.Name = "Harbor status";
        thread.Start();
    }
}

