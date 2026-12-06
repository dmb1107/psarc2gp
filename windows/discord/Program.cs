// Shows the song open in Guitar Pro 8 as your Discord status ("Playing Guitar Pro 8", song and artist).
//
// Cost while Guitar Pro is closed (e.g. while gaming): one process-list snapshot every 5 s, nothing else;
// no connection to Discord. While it is open: one window-title read every 10 s, and a message to Discord
// only when the song changes.
//
// No leftover status: Discord drops an activity when the connection that set it closes, and also when the
// process named in it (Guitar Pro's) exits. The helper also clears it and disconnects as soon as Guitar Pro
// exits (it waits on the process handle). It clears it when the PC is locked and before it sleeps (a
// sleeping PC can't tell Discord anything, and Discord's servers keep the last status until they notice),
// and sets it again on unlock and wake.
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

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

    // Lock and sleep hide the status. SystemEvents raises these on its own thread (Main is MTA, so it
    // creates a hidden window with its own message loop); Watch does the Discord work.
    // Away Mode is a "sleep" where the PC keeps running with the screen and sound off (Windows uses it
    // instead of sleep when an app asks for it): no suspend event, and Discord stays online.
    static volatile bool locked, suspended, away;
    static bool Hidden => locked || suspended || away;
    static Native.PowerSettingCallback awayCallback; // kept alive: Windows calls it from its thread pool

    static uint OnAwayModeChanged(IntPtr context, uint type, IntPtr setting)
    {
      if (type != Native.PBT_POWERSETTINGCHANGE || setting == IntPtr.Zero) return 0;
      // POWERBROADCAST_SETTING: GUID (16 bytes), DataLength (4), Data: 1 entering Away Mode, 0 leaving it
      bool now = Marshal.ReadInt32(setting, 20) != 0;
      if (now == away) return 0;
      if (now) { Log.Write("entering Away Mode"); away = true; WaitUntilCleared(true); }
      else { Log.Write("leaving Away Mode"); away = false; wake.Set(); }
      return 0;
    }
    static readonly AutoResetEvent wake = new AutoResetEvent(false);      // Watch: look at the state now
    static readonly ManualResetEventSlim clear = new ManualResetEventSlim(true); // no status is showing

    static void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
      if (e.Reason == SessionSwitchReason.SessionLock) { Log.Write("locked"); locked = true; WaitUntilCleared(false); }
      else if (e.Reason == SessionSwitchReason.SessionUnlock) { Log.Write("unlocked"); locked = false; wake.Set(); }
    }

    static void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
      if (e.Mode == PowerModes.Suspend) { Log.Write("going to sleep"); suspended = true; WaitUntilCleared(true); }
      else if (e.Mode == PowerModes.Resume) { Log.Write("woke up"); suspended = false; wake.Set(); }
    }

    // Holding up the event briefly matters before sleep: Windows suspends everything once it returns.
    static void WaitUntilCleared(bool beforeSleep)
    {
      if (clear.IsSet) return;
      wake.Set();
      // then give Discord a moment to pass the change on to its servers before the network goes
      if (clear.Wait(2000) && beforeSleep) Thread.Sleep(700);
    }

    static int Main(string[] args)
    {
      string appId = args.Length > 0 ? args[0] : DefaultAppId;
      using (var mutex = new Mutex(true, @"Local\psarc2gp-discord", out bool first))
      {
        if (!first) return 0; // already running
        Log.Open();
        Log.Write("started");
        SystemEvents.SessionSwitch += OnSessionSwitch;
        SystemEvents.PowerModeChanged += OnPowerModeChanged;
        awayCallback = OnAwayModeChanged;
        if (!Native.WatchAwayMode(awayCallback)) Log.Write("can't watch Away Mode");
        while (true)
        {
          try
          {
            if (Native.FindProcesses(GuitarProExe).Count == 0) { Thread.Sleep(ClosedPollMs); continue; }
            Watch(appId);
          }
          catch (Exception e)
          {
            Log.Write("error: " + e);
            Thread.Sleep(ClosedPollMs);
          }
        }
      }
    }

    // Runs while any Guitar Pro process lives. There can be more than one GuitarPro.exe (two started together
    // on 2026-12-02, one titled just "Guitar Pro 8"): the status follows the one whose window shows a song.
    static void Watch(string appId)
    {
      Log.Write("Guitar Pro started");
      DiscordIpc ipc = null;
      string song = null;
      uint owner = 0, sentOwner = 0; // the process the status names (Discord drops it when that one exits)
      IntPtr ownerHandle = IntPtr.Zero;
      bool needSend = true;
      DateTime lastCheck = DateTime.UtcNow;
      try
      {
        while (true)
        {
          var pids = Native.FindProcesses(GuitarProExe);
          if (pids.Count == 0) break;
          uint who = pids[0];
          string now = null;
          foreach (uint p in pids)
          {
            string s = SongFromTitle(Native.MainWindowTitle(p));
            if (s != null) { now = s; who = p; break; }
          }
          if (who != owner)
          {
            if (ownerHandle != IntPtr.Zero) Native.CloseHandle(ownerHandle);
            ownerHandle = Native.OpenProcess(Native.SYNCHRONIZE, false, who);
            owner = who;
          }
          if (ownerHandle == IntPtr.Zero) { owner = 0; Thread.Sleep(1000); continue; } // it just exited

          if (Hidden)
          {
            // keep the connection (reconnecting right after a disconnect can take Discord ~30 s)
            if (ipc != null && !clear.IsSet) { ipc.Clear(owner); Log.Write("status cleared"); }
            needSend = true;
            clear.Set();
          }
          else
          {
            if (now != song) { song = now; needSend = true; }
            if (owner != sentOwner) needSend = true;
            if (ipc != null && !ipc.Alive) { ipc.Dispose(); ipc = null; }
            if (ipc == null) { ipc = DiscordIpc.Connect(appId); needSend = true; }
            if (ipc != null && needSend)
            {
              clear.Reset();
              ipc.SetActivity(owner, Activity(song));
              sentOwner = owner;
              needSend = false;
            }
          }
          // returns at once when that Guitar Pro exits (then the loop looks for others) or on lock, unlock,
          // sleep or wake
          Native.WaitForMultipleObjects(2, new[] { ownerHandle, wake.SafeWaitHandle.DangerousGetHandle() }, false, OpenPollMs);
          // a gap much longer than the wait means the PC slept: send the status again
          DateTime t = DateTime.UtcNow;
          if (t - lastCheck > TimeSpan.FromMilliseconds(OpenPollMs * 3)) needSend = true;
          lastCheck = t;
        }
      }
      finally
      {
        if (ipc != null) { ipc.Clear(owner); ipc.Dispose(); }
        clear.Set();
        if (ownerHandle != IntPtr.Zero) Native.CloseHandle(ownerHandle);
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
