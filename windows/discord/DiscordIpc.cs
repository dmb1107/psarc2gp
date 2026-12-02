using System;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;

namespace Psarc2gp.Discord
{
  // Discord's local Rich Presence connection: a named pipe (\\.\pipe\discord-ipc-0..9) carrying frames of
  // [opcode int32 LE][length int32 LE][UTF-8 JSON]. Opcodes: 0 handshake, 1 frame, 2 close, 3 ping, 4 pong.
  sealed class DiscordIpc : IDisposable
  {
    readonly NamedPipeClientStream pipe;
    readonly object writeLock = new object();
    readonly ManualResetEventSlim ready = new ManualResetEventSlim();
    volatile bool alive = true;

    public bool Alive => alive && pipe.IsConnected;

    DiscordIpc(NamedPipeClientStream pipe) { this.pipe = pipe; }

    // null when Discord isn't running or refuses the connection
    public static DiscordIpc Connect(string appId)
    {
      for (int i = 0; i < 10; i++)
      {
        // Asynchronous (overlapped) handle: on a synchronous one Windows runs one operation at a time, so the
        // reader's pending Read blocked every write (the status was never sent and the helper hung)
        var pipe = new NamedPipeClientStream(".", "discord-ipc-" + i, PipeDirection.InOut, PipeOptions.Asynchronous);
        try { pipe.Connect(50); }
        catch { pipe.Dispose(); continue; }
        var ipc = new DiscordIpc(pipe);
        try
        {
          new Thread(ipc.ReadLoop) { IsBackground = true, Name = "discord-ipc reader" }.Start();
          ipc.Send(0, "{\"v\":1,\"client_id\":" + Json.Str(appId) + "}");
          if (ipc.ready.Wait(5000) && ipc.Alive)
          {
            Log.Write("connected to Discord (discord-ipc-" + i + ")");
            return ipc;
          }
          Log.Write("no answer from Discord (discord-ipc-" + i + "); trying again later");
        }
        catch (Exception e) { Log.Write("Discord handshake failed: " + e.Message); }
        ipc.Dispose(); // also ends the reader, which is blocked in Read
        return null;
      }
      return null;
    }

    public void SetActivity(uint pid, string activityJson) => Command(pid, activityJson);

    public void Clear(uint pid) => Command(pid, "null");

    void Command(uint pid, string activityJson)
    {
      if (!Alive) return;
      try
      {
        Send(1, "{\"cmd\":\"SET_ACTIVITY\",\"args\":{\"pid\":" + pid + ",\"activity\":" + activityJson +
          "},\"nonce\":\"" + Guid.NewGuid().ToString("N") + "\"}");
      }
      catch (Exception e) { alive = false; Log.Write("Discord write failed: " + e.Message); }
    }

    void Send(int op, string json)
    {
      byte[] body = Encoding.UTF8.GetBytes(json);
      byte[] frame = new byte[8 + body.Length];
      BitConverter.GetBytes(op).CopyTo(frame, 0);
      BitConverter.GetBytes(body.Length).CopyTo(frame, 4);
      body.CopyTo(frame, 8);
      lock (writeLock) { pipe.Write(frame, 0, frame.Length); pipe.Flush(); }
    }

    void ReadLoop()
    {
      var header = new byte[8];
      try
      {
        while (true)
        {
          ReadExactly(header, 8);
          int op = BitConverter.ToInt32(header, 0), len = BitConverter.ToInt32(header, 4);
          if (len < 0 || len > 1 << 20) throw new IOException("bad frame length " + len);
          var body = new byte[len];
          ReadExactly(body, len);
          string json = Encoding.UTF8.GetString(body);
          if (op == 1)
          {
            if (json.Contains("\"evt\":\"READY\"")) ready.Set();
            else if (json.Contains("\"evt\":\"ERROR\"")) Log.Write("Discord error: " + json);
          }
          else if (op == 2) { Log.Write("Discord closed the connection: " + json); break; }
          else if (op == 3) Send(4, json);
        }
      }
      catch (Exception) { }
      alive = false;
      ready.Set();
    }

    void ReadExactly(byte[] buf, int count)
    {
      int got = 0;
      while (got < count)
      {
        int n = pipe.Read(buf, got, count - got);
        if (n <= 0) throw new EndOfStreamException();
        got += n;
      }
    }

    public void Dispose()
    {
      alive = false;
      try { pipe.Dispose(); } catch { }
    }
  }
}
