using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
#if !UNITY_WEBGL || UNITY_EDITOR
using System.IO;
using System.Net.WebSockets;
using System.Threading;
using System.Threading.Tasks;
#endif

// 跨平台 WebSocket 传输层：
//  - 桌面 / 编辑器：System.Net.WebSockets.ClientWebSocket；
//  - WebGL：浏览器 WebSocket（Assets/Plugins/WebGL/PixelRunnerNet.jslib）。
// 两者都通过二进制帧收发，上层 OnlineSession 负责 MQTT 协议。
public enum NetEventType { Open, Message, Closed, Error }

public struct NetEvent
{
    public NetEventType type;
    public byte[] data;
}

public static class NetTransport
{
    public static readonly Queue<NetEvent> events = new Queue<NetEvent>();
    static bool supported = true;

    public static bool Supported { get { return supported; } }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern int PRWS_IsMobile();
    public static bool IsMobile
    {
        get
        {
            try { return PRWS_IsMobile() != 0; }
            catch (Exception) { return false; }
        }
    }
#else
    public static bool IsMobile { get { return false; } }
#endif

    public static void Clear()
    {
        lock (events) events.Clear();
    }

    public static bool TryDequeue(out NetEvent e)
    {
        lock (events)
        {
            if (events.Count == 0) { e = default(NetEvent); return false; }
            e = events.Dequeue();
            return true;
        }
    }

    static void Enqueue(NetEventType type, byte[] data = null)
    {
        NetEvent e = new NetEvent();
        e.type = type;
        e.data = data;
        lock (events) events.Enqueue(e);
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void PRWS_Connect(string url, string protocol);
    [DllImport("__Internal")] static extern void PRWS_Send(byte[] data, int length);
    [DllImport("__Internal")] static extern void PRWS_Close();
    [DllImport("__Internal")] static extern string PRWS_Poll();
    [DllImport("__Internal")] static extern void PRWS_SetRoom(string room);

    [Serializable]
    class JsEvent
    {
        public string t;
        public string d;
    }

    public static void Connect(string url, string protocol)
    {
        try { PRWS_Connect(url, protocol); }
        catch (Exception) { supported = false; Enqueue(NetEventType.Error); Enqueue(NetEventType.Closed); }
    }

    public static void Send(byte[] data)
    {
        try { PRWS_Send(data, data.Length); }
        catch (Exception) { Enqueue(NetEventType.Error); }
    }

    public static void Disconnect()
    {
        try { PRWS_Close(); }
        catch (Exception) { }
    }

    public static void Pump()
    {
        if (!supported) return;
        for (int guard = 0; guard < 128; guard++)
        {
            string raw = PRWS_Poll();
            if (string.IsNullOrEmpty(raw)) break;
            JsEvent ev = JsonUtility.FromJson<JsEvent>(raw);
            if (ev == null) continue;
            if (ev.t == "open") Enqueue(NetEventType.Open);
            else if (ev.t == "message")
            {
                byte[] bytes = null;
                try { bytes = Convert.FromBase64String(ev.d ?? ""); } catch (Exception) { bytes = null; }
                if (bytes != null) Enqueue(NetEventType.Message, bytes);
            }
            else if (ev.t == "close") Enqueue(NetEventType.Closed);
            else Enqueue(NetEventType.Error);
        }
    }

    public static void SetRoomCode(string room)
    {
        try { PRWS_SetRoom(room ?? ""); } catch (Exception) { }
    }
#else
    static ClientWebSocket ws;
    static CancellationTokenSource cts;
    static int generation;

    public static void Connect(string url, string protocol)
    {
        Disconnect();
        int gen = Interlocked.Increment(ref generation);
        ClientWebSocket sock = new ClientWebSocket();
        sock.Options.AddSubProtocol(protocol);
        CancellationTokenSource token = new CancellationTokenSource();
        ws = sock;
        cts = token;
        Task.Run(async () =>
        {
            try
            {
                await sock.ConnectAsync(new Uri(url), token.Token);
                if (gen != Volatile.Read(ref generation)) return;
                Enqueue(NetEventType.Open);
                byte[] buffer = new byte[16384];
                using (MemoryStream ms = new MemoryStream())
                {
                    while (sock.State == WebSocketState.Open)
                    {
                        WebSocketReceiveResult r = await sock.ReceiveAsync(new ArraySegment<byte>(buffer), token.Token);
                        if (gen != Volatile.Read(ref generation)) return;
                        if (r.MessageType == WebSocketMessageType.Close)
                        {
                            Enqueue(NetEventType.Closed);
                            return;
                        }
                        ms.Write(buffer, 0, r.Count);
                        if (r.EndOfMessage)
                        {
                            Enqueue(NetEventType.Message, ms.ToArray());
                            ms.SetLength(0);
                        }
                    }
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception)
            {
                if (gen == Volatile.Read(ref generation)) Enqueue(NetEventType.Error);
            }
            if (gen == Volatile.Read(ref generation)) Enqueue(NetEventType.Closed);
        });
    }

    public static void Send(byte[] data)
    {
        ClientWebSocket sock = ws;
        CancellationTokenSource token = cts;
        if (sock == null || token == null || sock.State != WebSocketState.Open) return;
        try
        {
            var _ = sock.SendAsync(new ArraySegment<byte>(data), WebSocketMessageType.Binary, true, token.Token);
        }
        catch (Exception) { Enqueue(NetEventType.Error); }
    }

    public static void Disconnect()
    {
        Interlocked.Increment(ref generation);
        ClientWebSocket sock = ws;
        CancellationTokenSource token = cts;
        ws = null;
        cts = null;
        try { if (token != null) token.Cancel(); } catch (Exception) { }
        try { if (sock != null) sock.Dispose(); } catch (Exception) { }
        try { if (token != null) token.Dispose(); } catch (Exception) { }
    }

    public static void Pump() { }

    public static void SetRoomCode(string room) { }
#endif
}
