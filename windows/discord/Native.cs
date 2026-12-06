using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Psarc2gp.Discord
{
  static class Native
  {
    public const uint SYNCHRONIZE = 0x00100000;
    const uint TH32CS_SNAPPROCESS = 0x2;
    static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct PROCESSENTRY32W
    {
      public uint dwSize, cntUsage, th32ProcessID;
      public IntPtr th32DefaultHeapID;
      public uint th32ModuleID, cntThreads, th32ParentProcessID;
      public int pcPriClassBase;
      public uint dwFlags;
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szExeFile;
    }

    [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32FirstW(IntPtr snap, ref PROCESSENTRY32W e);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32NextW(IntPtr snap, ref PROCESSENTRY32W e);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] public static extern uint WaitForMultipleObjects(int count, IntPtr[] handles, bool waitAll, int ms);

    delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowTextW(IntPtr hwnd, StringBuilder s, int max);

    // Away Mode notifications through a callback (no window or message loop needed)
    public const uint PBT_POWERSETTINGCHANGE = 0x8013;
    const uint DEVICE_NOTIFY_CALLBACK = 2;
    static Guid GUID_SYSTEM_AWAYMODE = new Guid("98a7f580-01f7-48aa-9c0f-44352c29e5c0");
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    public delegate uint PowerSettingCallback(IntPtr context, uint type, IntPtr setting);
    [StructLayout(LayoutKind.Sequential)]
    struct DEVICE_NOTIFY_SUBSCRIBE_PARAMETERS { public PowerSettingCallback Callback; public IntPtr Context; }
    [DllImport("powrprof.dll")]
    static extern uint PowerSettingRegisterNotification(ref Guid setting, uint flags, ref DEVICE_NOTIFY_SUBSCRIBE_PARAMETERS recipient, out IntPtr handle);

    public static bool WatchAwayMode(PowerSettingCallback callback)
    {
      var p = new DEVICE_NOTIFY_SUBSCRIBE_PARAMETERS { Callback = callback };
      return PowerSettingRegisterNotification(ref GUID_SYSTEM_AWAYMODE, DEVICE_NOTIFY_CALLBACK, ref p, out _) == 0;
    }

    // the process list without thread or module details (cheaper than Process.GetProcessesByName)
    public static System.Collections.Generic.List<uint> FindProcesses(string exeName)
    {
      var found = new System.Collections.Generic.List<uint>();
      IntPtr snap = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
      if (snap == INVALID_HANDLE_VALUE) return found;
      try
      {
        var e = new PROCESSENTRY32W { dwSize = (uint)Marshal.SizeOf(typeof(PROCESSENTRY32W)) };
        for (bool ok = Process32FirstW(snap, ref e); ok; ok = Process32NextW(snap, ref e))
          if (string.Equals(e.szExeFile, exeName, StringComparison.OrdinalIgnoreCase)) found.Add(e.th32ProcessID);
        return found;
      }
      finally { CloseHandle(snap); }
    }

    // the title of the process's visible top-level window that has no owner (the main window)
    public static string MainWindowTitle(uint pid)
    {
      string title = null;
      var sb = new StringBuilder(512);
      EnumWindows((hwnd, _) =>
      {
        GetWindowThreadProcessId(hwnd, out uint p);
        if (p != pid || !IsWindowVisible(hwnd) || GetWindow(hwnd, 4 /* GW_OWNER */) != IntPtr.Zero) return true;
        sb.Clear();
        if (GetWindowTextW(hwnd, sb, sb.Capacity) == 0) return true;
        title = sb.ToString();
        return false;
      }, IntPtr.Zero);
      return title;
    }
  }
}
