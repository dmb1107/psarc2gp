// Shows the song open in Guitar Pro 8 as your Discord status ("Playing Guitar Pro 8", song and artist).
//
// Cost while Guitar Pro is closed (e.g. while gaming): one process-list snapshot every 5 s, nothing else;
// no connection to Discord. While it is open: one window-title read every 10 s, and a message to Discord
// only when the song changes.
//
// No leftover status: Discord drops an activity when the connection that set it closes, and also when the
// process named in it (Guitar Pro's) exits. The helper also clears it and disconnects as soon as Guitar Pro
// exits (it waits on the process handle), and re-sends it after the PC wakes from sleep.
using System;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;

namespace Psarc2gp.Discord
{
  static class Program
  {
    // Discord application "Guitar Pro 8" (its name is what Discord shows after "Playing"). Pass another
    // Application ID as the first argument to use your own.
    const string DefaultAppId = "1577519046864150710";
    const string GuitarProExe = "GuitarPro.exe";
    const int ClosedPollMs = 5000;
    const int OpenPollMs = 10000;

    static int Main(string[] args)
    {
      string appId = args.Length > 0 ? args[0] : DefaultAppId;
      using (var mutex = new Mutex(true, @"Local\psarc2gp-discord", out bool first))
      {
        if (!first) return 0; // already running
        Log.Open();
        Log.Write("started");
        while (true)
        {
          try
          {
            uint pid = Native.FindProcess(GuitarProExe);
            if (pid == 0) { Thread.Sleep(ClosedPollMs); continue; }
            Watch(appId, pid);
          }
          catch (Exception e)
          {
            Log.Write("error: " + e);
            Thread.Sleep(ClosedPollMs);
          }
        }
      }
    }

    // Runs while one Guitar Pro process lives.
    static void Watch(string appId, uint pid)
    {
      IntPtr process = Native.OpenProcess(Native.SYNCHRONIZE, false, pid);
      if (process == IntPtr.Zero) { Thread.Sleep(ClosedPollMs); return; }
      Log.Write("Guitar Pro started");
      DiscordIpc ipc = null;
      string song = null, sent = null;
      bool needSend = true;
      DateTime lastCheck = DateTime.UtcNow;
      try
      {
        while (true)
        {
          string now = SongFromTitle(Native.MainWindowTitle(pid));
          if (now != song) { song = now; needSend = true; }
          if (ipc != null && !ipc.Alive) { ipc.Dispose(); ipc = null; }
          if (ipc == null) { ipc = DiscordIpc.Connect(appId); needSend = true; }
          if (ipc != null && (needSend || song != sent))
          {
            ipc.SetActivity(pid, Activity(song));
            sent = song;
            needSend = false;
          }
          // returns at once when Guitar Pro exits
          if (Native.WaitForSingleObject(process, OpenPollMs) == 0) break;
          // a gap much longer than the wait means the PC slept: send the status again
          DateTime t = DateTime.UtcNow;
          if (t - lastCheck > TimeSpan.FromMilliseconds(OpenPollMs * 3)) needSend = true;
          lastCheck = t;
        }
      }
      finally
      {
        if (ipc != null) { ipc.Clear(pid); ipc.Dispose(); }
        Native.CloseHandle(process);
        Log.Write("Guitar Pro closed");
      }
    }

    // "Artist - Title - Guitar Pro 8" while a score is shown; just "Guitar Pro 8" on the start screen.
    // Returns "Artist - Title", or null when no song is showing.
    internal static string SongFromTitle(string title)
    {
      if (string.IsNullOrWhiteSpace(title)) return null;
      string s = Regex.Replace(title, @"\s*-?\s*Guitar Pro(\s+\d+)?\s*$", "", RegexOptions.IgnoreCase);
      s = s.Replace("[*]", "").Trim().Trim('*').Trim();
      s = Regex.Replace(s, @"\.(gp|gpx|gp[345])$", "", RegexOptions.IgnoreCase).Trim();
      return s.Length == 0 ? null : s;
    }

    // song name and "by artist"; no timer (the user didn't want one). On the start screen just the app name.
    static string Activity(string song)
    {
      if (song == null) return "{}";
      int i = song.IndexOf(" - ", StringComparison.Ordinal);
      string artist = i > 0 ? song.Substring(0, i).Trim() : null;
      string name = i > 0 ? song.Substring(i + 3).Trim() : song;
      string json = "{\"details\":" + Json.Str(Field(name));
      if (!string.IsNullOrEmpty(artist)) json += ",\"state\":" + Json.Str(Field("by " + artist));
      return json + "}";
    }

    // Discord rejects the whole activity if a field is shorter than 2 or longer than 128 characters
    static string Field(string s)
    {
      if (s.Length > 128) s = s.Substring(0, 127) + "…";
      while (s.Length < 2) s += "⠀";
      return s;
    }
  }

  static class Json
  {
    public static string Str(string s)
    {
      var sb = new System.Text.StringBuilder("\"");
      foreach (char c in s)
      {
        switch (c)
        {
          case '"': sb.Append("\\\""); break;
          case '\\': sb.Append("\\\\"); break;
          case '\n': sb.Append("\\n"); break;
          case '\r': sb.Append("\\r"); break;
          case '\t': sb.Append("\\t"); break;
          default:
            if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4"));
            else sb.Append(c);
            break;
        }
      }
      return sb.Append('"').ToString();
    }
  }

  // %LOCALAPPDATA%\psarc2gp\discord.log: start/stop and errors, a few lines per Guitar Pro session
  static class Log
  {
    static string path;
    static readonly object gate = new object();

    public static void Open()
    {
      try
      {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "psarc2gp");
        Directory.CreateDirectory(dir);
        path = Path.Combine(dir, "discord.log");
        if (File.Exists(path) && new FileInfo(path).Length > 256 * 1024) File.Delete(path);
      }
      catch { path = null; }
    }

    public static void Write(string line)
    {
      if (path == null) return;
      lock (gate)
      {
        try { File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss ") + line + Environment.NewLine); }
        catch { }
      }
    }
  }
}
