using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

internal static class InstantReplayGuard
{
    private const string DefaultEndpoint = "http://127.0.0.1:13508/mcp";
    private const int PollSeconds = 10;
    private const int DebounceSeconds = 15;
    private const int RetrySeconds = 180;
    private const int MaxAttempts = 3;
    private const int CooldownSeconds = 1800;
    private static readonly string LogFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "InstantReplayGuard", "guard.log");
    private static string lastMessage = "";

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint desiredAccess);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseDesktop(IntPtr desktop);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool GetUserObjectInformation(IntPtr handle, int index, StringBuilder info, int length, out int needed);
    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetWindowDisplayAffinity(IntPtr hwnd, out uint affinity);

    private static int Main()
    {
        bool created;
        using (var mutex = new Mutex(true, "Local\\InstantReplayGuard-NVIDIA-v1", out created))
        {
            if (!created) return 0;
            Directory.CreateDirectory(Path.GetDirectoryName(LogFile));
            Log("Monitor started");
            Run();
        }
        return 0;
    }

    private static void Run()
    {
        DateTime? offSince = null;
        DateTime lastAttempt = DateTime.MinValue;
        DateTime pausedUntil = DateTime.MinValue;
        int attempts = 0;
        while (true)
        {
            string message;
            try
            {
                string status = Call("nvapp_overlay_get_status", "{}");
                bool? enabled = ReadBool(status, "instantReplayEnabled");
                bool? recording = ReadBool(status, "recordingActive");
                if (enabled == true)
                {
                    offSince = null; attempts = 0; pausedUntil = DateTime.MinValue;
                    message = "Instant Replay enabled";
                }
                else if (enabled != false)
                {
                    offSince = null;
                    message = "NVIDIA status unavailable; waiting without changing capture";
                }
                else
                {
                    string safety = SafetyStatus();
                    if (safety != "Ready") { offSince = null; message = safety; }
                    else if (recording != false)
                    {
                        offSince = null;
                        message = "Waiting for NVIDIA recording to stop";
                    }
                    else if (DateTime.UtcNow < pausedUntil)
                    {
                        message = "Recovery paused after repeated NVIDIA errors";
                    }
                    else if (!offSince.HasValue)
                    {
                        offSince = DateTime.UtcNow;
                        message = "Instant Replay off; waiting before recovery";
                    }
                    else if ((DateTime.UtcNow - offSince.Value).TotalSeconds >= DebounceSeconds)
                    {
                        if (attempts >= MaxAttempts)
                        {
                            attempts = 0;
                            pausedUntil = DateTime.UtcNow.AddSeconds(CooldownSeconds);
                            offSince = DateTime.UtcNow;
                            message = "Three recovery attempts failed; cooling down for 30 minutes";
                        }
                        else if (attempts == 0 || (DateTime.UtcNow - lastAttempt).TotalSeconds >= RetrySeconds)
                        {
                            safety = SafetyStatus();
                            if (safety != "Ready") { offSince = null; message = safety; }
                            else
                            {
                                string reply = Call("nvapp_overlay_capture",
                                    "{\"action\":\"toggle_instant_replay\",\"enable\":true}");
                                lastAttempt = DateTime.UtcNow;
                                attempts++;
                                message = "Recovery attempt " + attempts + ": " + Clip(reply, 400);
                            }
                        }
                        else message = "Instant Replay remains off; waiting before retry";
                    }
                    else message = "Instant Replay off; waiting before recovery";
                }
            }
            catch (Exception ex)
            {
                message = "Recovery deferred: " + ex.GetType().Name + ": " + ex.Message;
            }
            if (message != lastMessage) { Log(message); lastMessage = message; }
            Thread.Sleep(PollSeconds * 1000);
        }
    }

    private static string SafetyStatus()
    {
        if (!DesktopUnlocked()) return "Waiting for desktop unlock";
        if (HasVisibleProtectedWindow()) return "Waiting for capture-protected window to close";
        var incident = ReadProtectedIncident();
        if (incident != null && SourceIsRunning(incident.Item1, incident.Item2))
            return "Waiting for protected source process to exit: " + incident.Item2;
        return "Ready";
    }

    private static bool DesktopUnlocked()
    {
        IntPtr desktop = OpenInputDesktop(0, false, 1);
        if (desktop == IntPtr.Zero) return false;
        try
        {
            var name = new StringBuilder(128);
            int needed;
            return GetUserObjectInformation(desktop, 2, name, name.Capacity, out needed)
                && String.Equals(name.ToString(), "Default", StringComparison.OrdinalIgnoreCase)
                && GetForegroundWindow() != IntPtr.Zero;
        }
        finally { CloseDesktop(desktop); }
    }

    private static bool HasVisibleProtectedWindow()
    {
        bool blocked = false;
        bool completed = EnumWindows(delegate(IntPtr hwnd, IntPtr _)
        {
            if (IsWindowVisible(hwnd) && !IsIconic(hwnd))
            {
                uint affinity;
                if (GetWindowDisplayAffinity(hwnd, out affinity) && affinity != 0)
                { blocked = true; return false; }
            }
            return true;
        }, IntPtr.Zero);
        if (!completed && !blocked) throw new InvalidOperationException("Could not inspect visible windows safely.");
        return blocked;
    }

    private static Tuple<int, string> ReadProtectedIncident()
    {
        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "NVIDIA Corporation", "ShadowPlay");
        string sourceStamp = null, confirmedStamp = null, incidentStamp = null;
        int sourcePid = 0; string sourceName = null;
        string[] files = { Path.Combine(root, "CaptureCore.old"), Path.Combine(root, "CaptureCore.log") };
        foreach (string file in files)
        {
            if (!File.Exists(file)) continue;
            string text;
            using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                if (stream.Length > 300000) stream.Seek(stream.Length - 300000, SeekOrigin.Begin);
                text = reader.ReadToEnd();
            }
            foreach (string line in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string stamp = line.Length >= 12 ? line.Substring(0, 12) : "";
                if (line.Contains("StartDVRCapture: IN"))
                { sourceStamp = confirmedStamp = incidentStamp = null; sourcePid = 0; sourceName = null; }
                else if (line.Contains("NVFBC_ERROR_PROTECTED_CONTENT"))
                { if (incidentStamp != null && incidentStamp != stamp) incidentStamp = null; }
                else
                {
                    Match m = Regex.Match(line, @"Protected Content is running by PID:\s*(\d+)\s+App:(.+)");
                    if (m.Success)
                    {
                        int.TryParse(m.Groups[1].Value, out sourcePid);
                        sourceName = Path.GetFileName(m.Groups[2].Value.Trim());
                        sourceStamp = stamp;
                    }
                    if (line.Contains("IsDVRDisableRequired YES"))
                    {
                        confirmedStamp = null;
                        if (line.Contains("err(121:") && sourceStamp == stamp && sourcePid > 0 &&
                            sourceName != null && sourceName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                            confirmedStamp = stamp;
                        sourceStamp = null;
                    }
                    if (line.Contains("StopDVRCapture: IN") && confirmedStamp == stamp)
                        incidentStamp = stamp;
                }
            }
        }
        return incidentStamp != null && sourcePid > 0 && sourceName != null
            ? Tuple.Create(sourcePid, sourceName) : null;
    }

    private static bool SourceIsRunning(int pid, string name)
    {
        try
        {
            foreach (Process p in Process.GetProcesses())
            {
                try { if (p.Id == pid || String.Equals(p.ProcessName + ".exe", name, StringComparison.OrdinalIgnoreCase)) return true; }
                catch { }
                finally { p.Dispose(); }
            }
        }
        catch { return true; }
        return false;
    }

    private static bool? ReadBool(string json, string key)
    {
        Match m = Regex.Match(json, "\\\"" + Regex.Escape(key) + "\\\"\\s*:\\s*(true|false|null)", RegexOptions.IgnoreCase);
        if (!m.Success || m.Groups[1].Value.Equals("null", StringComparison.OrdinalIgnoreCase)) return null;
        return m.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    private static string Call(string tool, string arguments)
    {
        string payload = "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\",\"params\":{\"name\":\"" + tool + "\",\"arguments\":" + arguments + "}}";
        byte[] data = Encoding.UTF8.GetBytes(payload);
        var request = (HttpWebRequest)WebRequest.Create(CurrentEndpoint());
        request.Method = "POST"; request.ContentType = "application/json";
        request.Accept = "application/json, text/event-stream";
        request.Headers.Add("MCP-Protocol-Version", "2025-11-25");
        request.Proxy = null; request.Timeout = 5000; request.ReadWriteTimeout = 5000;
        request.ContentLength = data.Length;
        using (Stream s = request.GetRequestStream()) s.Write(data, 0, data.Length);
        string body;
        using (var response = (HttpWebResponse)request.GetResponse())
        using (var reader = new StreamReader(response.GetResponseStream())) body = reader.ReadToEnd();
        if (body.StartsWith("event:") || body.StartsWith("data:"))
        {
            Match m = Regex.Match(body, "(?m)^data:\\s*(.+)$");
            if (m.Success) body = m.Groups[1].Value.Trim();
        }
        if (body.Contains("\"isError\":true") || body.Contains("\"error\":{"))
            throw new InvalidOperationException(Clip(body, 500));
        return body;
    }

    private static string CurrentEndpoint()
    {
        string discovery = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "NVIDIA Corporation", "NvAppMcpServer", "server.json");
        if (File.Exists(discovery))
        {
            string json = File.ReadAllText(discovery);
            Match match = Regex.Match(json, "\\\"http\\\"\\s*:\\s*\\\"((?:\\\\.|[^\\\"])*)\\\"");
            if (match.Success)
            {
                string value = match.Groups[1].Value.Replace("\\/", "/").Replace("\\\\", "\\");
                Uri uri;
                if (Uri.TryCreate(value, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttp &&
                    (uri.Host == "127.0.0.1" || uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)) &&
                    uri.AbsolutePath.StartsWith("/mcp", StringComparison.OrdinalIgnoreCase))
                    return value.TrimEnd('/');
            }
            throw new InvalidOperationException("NVIDIA App reports no usable local MCP HTTP endpoint.");
        }
        return DefaultEndpoint;
    }

    private static string Clip(string text, int max)
    { return text.Length <= max ? text : text.Substring(0, max); }

    private static void Log(string text)
    {
        try { File.AppendAllText(LogFile, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + text + Environment.NewLine); }
        catch { }
    }
}
