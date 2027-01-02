using System;
using System.Runtime.InteropServices;

// WebRTC 点对点传输（仅 WebGL 浏览器构建）：房间号对应固定 PeerJS ID。
// 连接成功前/失败时仍由已有 MQTT WebSocket 中继兜底；桌面版不使用此文件。
public static class P2PTransport
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void PRP2P_Init(string room, string role);
    [DllImport("__Internal")] static extern void PRP2P_Send(string payload);
    [DllImport("__Internal")] static extern string PRP2P_Poll();
    [DllImport("__Internal")] static extern int PRP2P_IsOpen();
    [DllImport("__Internal")] static extern void PRP2P_Close();

    public static void Init(string room, string role)
    {
        try { PRP2P_Init(room ?? "", role ?? ""); } catch (Exception) { }
    }

    public static void SendPayload(string payload)
    {
        if (string.IsNullOrEmpty(payload)) return;
        try { PRP2P_Send(payload); } catch (Exception) { }
    }

    public static void Pump(Action<string> onPayload)
    {
        try
        {
            for (int guard = 0; guard < 64; guard++)
            {
                string raw = PRP2P_Poll();
                if (string.IsNullOrEmpty(raw)) break;
                if (onPayload != null) onPayload(raw);
            }
        }
        catch (Exception) { }
    }

    public static bool IsOpen
    {
        get
        {
            try { return PRP2P_IsOpen() != 0; } catch (Exception) { return false; }
        }
    }

    public static void Close()
    {
        try { PRP2P_Close(); } catch (Exception) { }
    }
#else
    public static void Init(string room, string role) { }
    public static void SendPayload(string payload) { }
    public static void Pump(Action<string> onPayload) { }
    public static bool IsOpen { get { return false; } }
    public static void Close() { }
#endif
}
