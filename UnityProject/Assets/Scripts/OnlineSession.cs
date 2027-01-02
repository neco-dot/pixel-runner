using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum OnlineRole { Offline, Host, Guest }

// 房间内消息（JsonUtility 序列化）。不同消息只使用其中一部分字段。
[Serializable]
public class NetMsg
{
    public string t;      // hello / start / finish / hb / leave（input / snap 为旧版兼容保留）
    public string from;   // 发送方 clientId
    public string role;   // host / guest
    public int level;
    public float h;
    public int j;
    public float time;    // 联机通关用时（秒）
    public int lvl;
    public int st;        // 0 playing, 1 roundwon, 2 complete
    public int winner;
    public int w0, w1, c0, c1;
    public float x0, y0, x1, y1;
    public float vx0, vy0, vx1, vy1;
    public int d0, d1, f0, f1;
}

// 联机房间：公共 MQTT over WebSocket 中继（broker.emqx.io，匿名、无需注册）。
// 房主与客人订阅同一个 pixelrunner/v1/<房间号> 主题；双方各自本地闯关，只同步开始、最终通关与用时。
public class OnlineSession : MonoBehaviour
{
    public const string BrokerUrl = "wss://broker.emqx.io:8084/mqtt";
    const string TopicPrefix = "pixelrunner/v1/";
    public const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public OnlineRole Role { get; private set; }
    public string RoomCode { get; private set; }
    public string ClientId { get; private set; }
    public string PeerId { get; private set; }
    public bool BrokerReady { get; private set; }
    public bool P2PReady { get; private set; }
    public bool PeerReady { get; private set; }
    public bool Started { get; set; }
    public bool ConnectionLost { get; private set; }
    public bool Failed { get; private set; }
    public string StatusKey { get; private set; }
    public float LastPeerTime { get; private set; }

    public event Action<NetMsg> OnMessage;

    readonly List<byte> rx = new List<byte>();
    bool mqttConnectSent;
    bool mqttSubscribed;
    bool connectFailed;
    bool leaving;
    bool p2pHelloSent;
    float connectStartTime;
    float lastPingTime;
    float lastHelloTime;
    ushort packetId = 1;
    string topic;

    void Awake()
    {
        ClientId = "pr" + Guid.NewGuid().ToString("N").Substring(0, 10);
        StatusKey = "ui_online_connecting";
    }

    public bool IsActive { get { return Role != OnlineRole.Offline; } }

    public static string MakeRoomCode()
    {
        System.Random rng = new System.Random(unchecked(Environment.TickCount * 31 + Guid.NewGuid().GetHashCode()));
        char[] c = new char[4];
        for (int i = 0; i < c.Length; i++) c[i] = CodeAlphabet[rng.Next(CodeAlphabet.Length)];
        return new string(c);
    }

    // 允许用户手输大小写；只保留合法字符，最多 4 位。
    public static string NormalizeRoomCode(string input)
    {
        if (string.IsNullOrEmpty(input)) return "";
        string s = input.Trim().ToUpperInvariant();
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < s.Length && sb.Length < 4; i++)
            if (CodeAlphabet.IndexOf(s[i]) >= 0) sb.Append(s[i]);
        return sb.ToString();
    }

    public void HostRoom(string code)
    {
        Begin(OnlineRole.Host, code);
    }

    public void JoinRoom(string code)
    {
        Begin(OnlineRole.Guest, code);
    }

    void Begin(OnlineRole role, string code)
    {
        ResetSession();
        Role = role;
        RoomCode = NormalizeRoomCode(code);
        NetTransport.SetRoomCode(RoomCode);
        topic = TopicPrefix + RoomCode.ToLowerInvariant();
        leaving = false;
        connectFailed = false;
        connectStartTime = Time.unscaledTime;
        lastPingTime = Time.unscaledTime;
        lastHelloTime = 0f;
        StatusKey = "ui_online_connecting";
        P2PTransport.Init(RoomCode, role == OnlineRole.Host ? "host" : "guest");
        if (!NetTransport.Supported)
        {
            Failed = true;
            StatusKey = "ui_online_failed";
            return;
        }
        NetTransport.Clear();
        NetTransport.Connect(BrokerUrl, "mqtt");
    }

    public void Leave()
    {
        if (Role != OnlineRole.Offline && mqttSubscribed)
            SendPublish(JsonUtility.ToJson(MakeMessage("leave")));
        leaving = true;
        NetTransport.Disconnect();
        P2PTransport.Close();
        ResetSession();
    }

    void ResetSession()
    {
        Role = OnlineRole.Offline;
        RoomCode = "";
        PeerId = "";
        BrokerReady = false;
        P2PReady = false;
        p2pHelloSent = false;
        PeerReady = false;
        Started = false;
        ConnectionLost = false;
        Failed = false;
        StatusKey = "ui_online_connecting";
        LastPeerTime = 0f;
        rx.Clear();
        mqttConnectSent = false;
        mqttSubscribed = false;
        topic = null;
        packetId = 1;
        NetTransport.SetRoomCode("");
        NetTransport.Clear();
    }

    void OnDisconnectedWhileActive()
    {
        if (leaving || Role == OnlineRole.Offline) return;
        if (P2PReady)
        {
            // MQTT 中继断开但点对点仍在工作：保留对局，继续通过 WebRTC 通信。
            BrokerReady = false;
            return;
        }
        BrokerReady = false;
        PeerReady = false;
        ConnectionLost = true;
        Failed = true;
        StatusKey = "ui_online_failed";
    }

    void UpdateStatusKey()
    {
        if (Failed) { StatusKey = "ui_online_failed"; return; }
        if (!BrokerReady && !P2PReady) { StatusKey = "ui_online_connecting"; return; }
        if (Role == OnlineRole.Host) StatusKey = PeerReady ? "ui_online_ready" : "ui_online_wait";
        else StatusKey = "ui_online_wait_host";
    }

    NetMsg MakeMessage(string type)
    {
        NetMsg m = new NetMsg();
        m.t = type;
        m.from = ClientId;
        m.role = Role == OnlineRole.Host ? "host" : "guest";
        return m;
    }

    void SendHello()
    {
        SendPublish(JsonUtility.ToJson(MakeMessage("hello")));
        lastHelloTime = Time.unscaledTime;
    }

    void Update()
    {
        if (Role == OnlineRole.Offline) return;
        NetTransport.Pump();
        bool p2pOpen = P2PTransport.IsOpen;
        if (p2pOpen != P2PReady)
        {
            P2PReady = p2pOpen;
            if (p2pOpen) { Failed = false; connectFailed = false; }
            else p2pHelloSent = false;
            UpdateStatusKey();
        }
        if (P2PReady && !p2pHelloSent)
        {
            p2pHelloSent = true;
            SendHello();
        }
        P2PTransport.Pump(OnPayload);

        NetEvent ev;
        while (NetTransport.TryDequeue(out ev))
        {
            if (ev.type == NetEventType.Open)
            {
                mqttConnectSent = true;
                SendConnect();
            }
            else if (ev.type == NetEventType.Message && ev.data != null)
            {
                rx.AddRange(ev.data);
                ParseMqtt();
            }
            else if (ev.type == NetEventType.Closed)
            {
                OnDisconnectedWhileActive();
            }
            else if (ev.type == NetEventType.Error)
            {
                if (Time.unscaledTime - connectStartTime > 2f) OnDisconnectedWhileActive();
            }
        }

        if (leaving || Role == OnlineRole.Offline) return;
        float now = Time.unscaledTime;

        if (!BrokerReady && !P2PReady && !Failed && !connectFailed && now - connectStartTime > 9f)
        {
            connectFailed = true;
            Failed = true;
            StatusKey = "ui_online_failed";
            NetTransport.Disconnect();
        }

        if (BrokerReady || P2PReady)
        {
            if (!PeerReady && now - lastHelloTime > 1f) SendHello();
            if (now - lastPingTime > 20f)
            {
                lastPingTime = now;
                SendMqtt(new byte[] { 0xC0, 0x00 });
            }
        }
    }

    // ------------------------------------------------------------------ MQTT 3.1.1 (QoS 0) encoding
    static void AppendUtf8(List<byte> list, string s)
    {
        byte[] b = Encoding.UTF8.GetBytes(s ?? "");
        list.Add((byte)(b.Length >> 8));
        list.Add((byte)(b.Length & 0xFF));
        list.AddRange(b);
    }

    static void AppendRemainingLength(List<byte> list, int len)
    {
        do
        {
            byte b = (byte)(len & 0x7F);
            len >>= 7;
            if (len > 0) b |= 0x80;
            list.Add(b);
        } while (len > 0);
    }

    static byte[] BuildPacket(byte header, List<byte> body)
    {
        List<byte> packet = new List<byte>();
        packet.Add(header);
        AppendRemainingLength(packet, body.Count);
        packet.AddRange(body);
        return packet.ToArray();
    }

    void SendMqtt(byte[] packet)
    {
        NetTransport.Send(packet);
    }

    void SendConnect()
    {
        List<byte> body = new List<byte>();
        AppendUtf8(body, "MQTT");
        body.Add(4);          // MQTT 3.1.1
        body.Add(0x02);       // clean session
        body.Add(0x00); body.Add(0x3C); // keepalive 60s
        AppendUtf8(body, ClientId);
        SendMqtt(BuildPacket(0x10, body));
    }

    void SendSubscribe()
    {
        List<byte> body = new List<byte>();
        ushort id = packetId++;
        if (packetId == 0) packetId = 1;
        body.Add((byte)(id >> 8)); body.Add((byte)(id & 0xFF));
        AppendUtf8(body, topic);
        body.Add(0);          // requested QoS 0
        SendMqtt(BuildPacket(0x82, body));
    }

    void SendPublish(string payload)
    {
        P2PTransport.SendPayload(payload);
        SendMqttPayload(payload);
    }

    void SendMqttPayload(string payload)
    {
        if (!mqttSubscribed || string.IsNullOrEmpty(topic)) return;
        List<byte> body = new List<byte>();
        AppendUtf8(body, topic);
        body.AddRange(Encoding.UTF8.GetBytes(payload ?? ""));
        SendMqtt(BuildPacket(0x30, body));
    }

    // 对手幽灵位置：仅用于显示，不参与碰撞/死亡。P2P 可用时只走 P2P，失败时回退 MQTT。
    public void SendGhost(float x, float y, float vx, float vy, bool dead, bool frozen, int level)
    {
        NetMsg m = MakeMessage("pos");
        m.lvl = level;
        m.x0 = x; m.y0 = y;
        m.vx0 = vx; m.vy0 = vy;
        m.d0 = dead ? 1 : 0; m.f0 = frozen ? 1 : 0;
        string payload = JsonUtility.ToJson(m);
        if (P2PReady) P2PTransport.SendPayload(payload);
        else SendMqttPayload(payload);
    }

    public void SendStart(int level)
    {
        NetMsg m = MakeMessage("start");
        m.level = level;
        SendPublish(JsonUtility.ToJson(m));
    }

    public void SendInput(float h, bool jump)
    {
        NetMsg m = MakeMessage("input");
        m.h = h;
        m.j = jump ? 1 : 0;
        SendPublish(JsonUtility.ToJson(m));
    }

    public void SendSnapshot(NetMsg snap)
    {
        snap.t = "snap";
        snap.from = ClientId;
        snap.role = "host";
        SendPublish(JsonUtility.ToJson(snap));
    }

    // 联机只上报通关与用时；不再同步位置/死亡/关卡。
    public void SendFinish(float seconds)
    {
        NetMsg m = MakeMessage("finish");
        m.level = 0;
        m.time = seconds;
        SendPublish(JsonUtility.ToJson(m));
    }

    public void SendHeartbeat()
    {
        SendPublish(JsonUtility.ToJson(MakeMessage("hb")));
    }

    public void SendLeave()
    {
        if (mqttSubscribed) SendPublish(JsonUtility.ToJson(MakeMessage("leave")));
    }

    // ------------------------------------------------------------------ MQTT packet parsing
    void ParseMqtt()
    {
        while (rx.Count >= 2)
        {
            int pos = 1;
            int multiplier = 1;
            int value = 0;
            bool complete = false;
            while (pos < rx.Count)
            {
                byte b = rx[pos++];
                value += (b & 0x7F) * multiplier;
                if ((b & 0x80) == 0) { complete = true; break; }
                multiplier *= 128;
                if (multiplier > 128 * 128 * 128) { OnDisconnectedWhileActive(); return; }
            }
            if (!complete) return;
            if (rx.Count < pos + value) return;

            byte header = rx[0];
            List<byte> body = rx.GetRange(pos, value);
            rx.RemoveRange(0, pos + value);
            HandleBrokerPacket((byte)(header >> 4), header, body);
        }
    }

    void HandleBrokerPacket(byte type, byte header, List<byte> body)
    {
        if (type == 2) // CONNACK
        {
            if (body.Count >= 2 && body[1] == 0)
            {
                // 服务器接受连接，订阅房间主题。
                SendSubscribe();
            }
            else
            {
                Failed = true;
                OnDisconnectedWhileActive();
                NetTransport.Disconnect();
            }
        }
        else if (type == 9) // SUBACK
        {
            mqttSubscribed = true;
            BrokerReady = true;
            UpdateStatusKey();
            lastHelloTime = 0f;
            SendHello();
        }
        else if (type == 3) // PUBLISH
        {
            int qos = (header >> 1) & 0x03;
            if (body.Count < 4) return;
            int topicLen = (body[0] << 8) | body[1];
            int p = 2 + topicLen;
            if (qos > 0) p += 2;
            if (p > body.Count) return;
            string text = Encoding.UTF8.GetString(body.GetRange(p, body.Count - p).ToArray());
            OnPayload(text);
        }
    }

    void OnPayload(string json)
    {
        NetMsg msg;
        try { msg = JsonUtility.FromJson<NetMsg>(json); }
        catch (Exception) { return; }
        if (msg == null || string.IsNullOrEmpty(msg.t) || msg.from == ClientId) return;
        float now = Time.unscaledTime;

        if (msg.t == "hello")
        {
            if (msg.role == "host" && Role == OnlineRole.Guest)
            {
                if (string.IsNullOrEmpty(PeerId))
                {
                    PeerId = msg.from;
                    PeerReady = true;
                    LastPeerTime = now;
                    UpdateStatusKey();
                }
            }
            else if (msg.role == "guest" && Role == OnlineRole.Host)
            {
                if (string.IsNullOrEmpty(PeerId))
                {
                    PeerId = msg.from;
                    PeerReady = true;
                    LastPeerTime = now;
                    UpdateStatusKey();
                }
            }
            return;
        }

        if (msg.t == "start" && Role == OnlineRole.Guest)
        {
            if (string.IsNullOrEmpty(PeerId) || msg.from == PeerId)
            {
                PeerId = msg.from;
                PeerReady = true;
                Started = true;
                LastPeerTime = now;
                UpdateStatusKey();
                if (OnMessage != null) OnMessage(msg);
            }
            return;
        }

        if (msg.t == "leave")
        {
            if (msg.from == PeerId)
            {
                PeerReady = false;
                PeerId = "";
                LastPeerTime = now;
                UpdateStatusKey();
                if (OnMessage != null) OnMessage(msg);
            }
            return;
        }

        // 其余消息只接受当前对手的消息。
        if (string.IsNullOrEmpty(PeerId) || msg.from != PeerId) return;
        if (msg.t != "input" && msg.t != "snap" && msg.t != "finish" && msg.t != "hb" && msg.t != "pos") return;
        if (msg.t == "input" && Role != OnlineRole.Host) return;
        if (msg.t == "snap" && Role != OnlineRole.Guest) return;
        LastPeerTime = now;
        if (OnMessage != null) OnMessage(msg);
    }
}
