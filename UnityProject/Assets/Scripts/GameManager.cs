using System.Collections.Generic;
using System.Text;
using UnityEngine;

public enum GameMode { Single, TwoPlayer, Adventure, Custom }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public GameMode Mode { get { return mode; } }
    public int LevelIndex { get; private set; }
    public int TotalCoins { get; private set; }
    public float KillY { get { return -5f; } }
    public PlayerController[] Players { get; private set; } = new PlayerController[2];
    public PlayerController Player { get { return players[0]; } }
    public bool IsPaused { get { return state == State.Paused; } }
    // 联机进行中：每个客户端只显示自己的角色（全屏），本地 2P 仍使用左右分屏。
    public bool OnlinePlayActive { get { return online != null && online.IsActive && onlineStarted; } }
    public int OnlineLocalIndex { get { return OnlinePlayActive && online.Role == OnlineRole.Guest ? 1 : 0; } }

    PlayerController[] players = new PlayerController[2];
    CameraFollow cameraFollow;
    CameraFollow cameraFollowP2;
    Camera cam;
    Camera camP2;
    GameObject levelRoot;
    Checkpoint[] checkpoints;
    Turret[] turrets;
    SpriteRenderer backgroundRenderer;
    Sprite generatedBg;
    int lastBackgroundLevel = -1;

    enum State { Menu, KeyMenu, DisplayMenu, CheatsMenu, OnlineLobby, CustomImport, Playing, Paused, Dead, RoundWon, Complete }
    State state = State.Menu;
    GameMode mode = GameMode.Single;

    int[] coins = new int[2];
    int[] roundWins = new int[2];
    float[] respawnTimers = new float[2];
    readonly int[] checkpointCols = new int[] { -1, -1 };
    readonly float[] headBounceCooldown = new float[2];
    readonly float[] headStompPrevFeet = new float[] { float.NaN, float.NaN };
    readonly float[] headStompPrevHead = new float[] { float.NaN, float.NaN };
    int roundWinner = -1;
    float timer;
    float completeCooldown;

    int menuIndex = 0;
    int keyMenuIndex = 0;
    int pauseIndex = 0;
    int displayIndex = 0;
    int cheatIndex = 0;
    bool capturingKey = false;
    [System.Serializable]
    class CustomMapJson
    {
        public string name;
        public string map;
    }

    [System.Serializable]
    class CustomSetJson
    {
        public int v;
        public string name;
        public CustomMapJson[] maps;
    }

    // 自定义地图/地图集：按列表顺序游玩；单张地图就是只有一张的地图集。
    readonly List<string[]> customMaps = new List<string[]>();
    readonly List<string> customMapNames = new List<string>();
    string customSetName = "";
    string customHudLabel = "";
    string verifyToken = "";
    string verifyHash = "";
    string customText = "";
    string customError;
    string customStatus;
    Rect customStartRect, customCopyRect, customBackRect, customClearRect;
    OnlineSession online;
    bool onlineStarted;
    bool onlineJoining;
    string onlineCode = "";
    string peerRoomCode = "";
    int onlineIndex = 0;
    float onlineSnapshotTimer;
    float onlineInputTimer;
    float onlineHeartbeatTimer;
    float onlineGhostTimer;
    float onlineRaceStartTime;
    float onlineLocalFinishTime;
    float onlinePeerFinishTime = -1f;
    bool onlineLocalFinished;
    string menuNotice;
    float menuNoticeTimer;
    Font dynamicUiFont;
    GUIStyle dynamicTextStyle;
    GUIStyle dynamicShadowStyle;
    Rect[] onlineRowRects = new Rect[3];
    Rect onlineConnectRect, onlineCancelRect;
    Rect onlineBackspaceRect;
    readonly Rect[] onlineKeyRects = new Rect[32];

    readonly Rect[] menuRects = new Rect[8];
    readonly Rect[] cheatRects = new Rect[4];
    readonly Rect[] keyRects = new Rect[6];
    readonly Rect[] pauseRects = new Rect[2];
    readonly Rect[] displayRects = new Rect[3];
    Rect keyResetRect;
    Rect keyBackRect;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Object.FindObjectOfType<GameManager>() == null)
            new GameObject("GameManager").AddComponent<GameManager>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DisplaySettings.Apply();
        SetupCamera();
        SetupBackground();
        online = gameObject.AddComponent<OnlineSession>();
        online.OnMessage += OnOnlineMessage;
        EnterMenu();
        StartCustomFromUrlIfPresent();
    }

    // 地图编辑器「试玩 / 分享」会把地图集 JSON 以 base64url 放在 ?maps= 中；
    // 旧版单张地图链接仍然使用 ?map=。只有校验通过才会直接进入自定义模式。
    static string GetUrlParam(string url, string key)
    {
        if (string.IsNullOrEmpty(url)) return null;
        int q = url.IndexOf('?');
        if (q < 0) return null;
        string query = url.Substring(q + 1);
        int hash = query.IndexOf('#');
        if (hash >= 0) query = query.Substring(0, hash);
        foreach (string part in query.Split('&'))
        {
            int eq = part.IndexOf('=');
            if (eq <= 0) continue;
            if (part.Substring(0, eq) == key) return part.Substring(eq + 1);
        }
        return null;
    }

    static string DecodeBase64Url(string val)
    {
        val = System.Uri.UnescapeDataString(val);
        val = val.Replace('-', '+').Replace('_', '/');
        while (val.Length % 4 != 0) val += "=";
        return Encoding.UTF8.GetString(System.Convert.FromBase64String(val));
    }

    static string SanitizeVerifyToken(string value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        StringBuilder sb = new StringBuilder();
        foreach (char ch in value)
        {
            if (char.IsLetterOrDigit(ch) || ch == '-' || ch == '_') sb.Append(ch);
            if (sb.Length >= 64) break;
        }
        return sb.ToString();
    }

    void StartCustomFromUrlIfPresent()
    {
        string url = Application.absoluteURL;
        if (string.IsNullOrEmpty(url)) return;
        string encodedSet = GetUrlParam(url, "maps");
        if (!string.IsNullOrEmpty(encodedSet))
        {
            try
            {
                string text = DecodeBase64Url(encodedSet);
                string setName;
                List<string> names;
                List<string[]> maps;
                string err;
                if (TryParseCustomSet(text, out setName, out names, out maps, out err))
                {
                    customSetName = setName;
                    customMapNames.Clear(); customMapNames.AddRange(names);
                    customMaps.Clear(); customMaps.AddRange(maps);
                    customText = text;
                    verifyToken = SanitizeVerifyToken(GetUrlParam(url, "verify"));
                    verifyHash = GetUrlParam(url, "vhash") ?? "";
                    PlayerPrefs.SetString("pr_custom_text", text);
                    PlayerPrefs.Save();
                    StartGame(GameMode.Custom);
                }
            }
            catch (System.Exception) { }
            return;
        }
        string encoded = GetUrlParam(url, "map");
        if (string.IsNullOrEmpty(encoded)) return;
        try
        {
            string text = DecodeBase64Url(encoded);
            string[] parsed;
            string err;
            if (TryParseCustomMap(text, out parsed, out err))
            {
                customText = text;
                customSetName = "";
                verifyToken = SanitizeVerifyToken(GetUrlParam(url, "verify"));
                verifyHash = GetUrlParam(url, "vhash") ?? "";
                customMapNames.Clear();
                customMaps.Clear();
                customMaps.Add(parsed);
                PlayerPrefs.SetString("pr_custom_text", text);
                PlayerPrefs.Save();
                StartGame(GameMode.Custom);
            }
        }
        catch (System.Exception) { }
    }

    // ------------------------------------------------------------------ camera / background
    void SetupCamera()
    {
        var camGo = GameObject.Find("Main Camera");
        if (camGo == null)
        {
            camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
        }
        cam = camGo.GetComponent<Camera>();
        if (cam == null) cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(223f / 255f, 246f / 255f, 245f / 255f, 1f);
        cam.transform.position = new Vector3(5f, 3.5f, -10f);
        if (camGo.GetComponent<AudioListener>() == null)
            camGo.AddComponent<AudioListener>();
        cameraFollow = camGo.GetComponent<CameraFollow>();
        if (cameraFollow == null) cameraFollow = camGo.AddComponent<CameraFollow>();
        cameraFollow.fixedY = 3.5f;

        var cam2Go = new GameObject("Second Camera (P2)");
        camP2 = cam2Go.AddComponent<Camera>();
        camP2.orthographic = true;
        camP2.orthographicSize = 5f;
        camP2.clearFlags = CameraClearFlags.SolidColor;
        camP2.backgroundColor = cam.backgroundColor;
        camP2.depth = cam.depth;
        camP2.cullingMask = cam.cullingMask;
        cam2Go.transform.position = new Vector3(5f, 3.5f, -10f);
        camP2.enabled = false;
        cameraFollowP2 = cam2Go.AddComponent<CameraFollow>();
        cameraFollowP2.fixedY = 3.5f;
        cameraFollowP2.target = null;
    }

    void SetupBackground()
    {
        var go = new GameObject("Background");
        go.transform.position = new Vector3(62f, 5f, 0f);   // 140 格宽背景：覆盖 x=-8..132
        backgroundRenderer = go.AddComponent<SpriteRenderer>();
        backgroundRenderer.sortingOrder = -100;
    }

    void ApplyTheme(int index)
    {
        if (backgroundRenderer == null) return;
        int theme = index % 3;
        if (generatedBg == null || lastBackgroundLevel != index)
        {
            if (generatedBg != null)
            {
                Texture2D oldTex = generatedBg.texture;
                Destroy(generatedBg);
                if (oldTex != null) Destroy(oldTex);
            }
            int seed = unchecked(System.Environment.TickCount * 397 ^ (index + 1) * 7919);
            generatedBg = BackgroundGenerator.Generate(theme, seed);
            backgroundRenderer.sprite = generatedBg;
            lastBackgroundLevel = index;
        }
        Color sky;
        if (theme == 0) sky = new Color(223f / 255f, 246f / 255f, 245f / 255f, 1f);
        else if (theme == 1) sky = new Color(127f / 255f, 240f / 255f, 165f / 255f, 1f);
        else sky = new Color(251f / 255f, 201f / 255f, 123f / 255f, 1f);
        cam.backgroundColor = sky;
        if (camP2 != null) camP2.backgroundColor = sky;
    }

    // ------------------------------------------------------------------ menu / game flow
    void EnterMenu()
    {
        Time.timeScale = 1f;
        if (online != null && online.IsActive) online.Leave();
        onlineStarted = false;
        onlineJoining = false;
        onlineCode = "";
        peerRoomCode = "";
        onlineIndex = 0;
        if (levelRoot != null) Destroy(levelRoot);
        levelRoot = null;
        checkpoints = null;
        turrets = null;
        DestroyPlayers();
        mode = GameMode.Single;
        state = State.Menu;
        menuIndex = 0;
        capturingKey = false;
        displayIndex = 0;
        pauseIndex = 0;
        roundWins[0] = roundWins[1] = 0;
        roundWinner = -1;

        if (camP2 != null) camP2.enabled = false;
        cam.rect = new Rect(0f, 0f, 1f, 1f);
        cam.orthographicSize = 5f;
        cameraFollow.target = null;
        cameraFollowP2.target = null;
        Vector3 p = new Vector3(5f, 3.5f, -10f);
        cameraFollow.transform.position = p;
        cameraFollowP2.transform.position = p;
        ApplyTheme(0);
    }

    void StartGame(GameMode m)
    {
        mode = m;
        roundWins[0] = roundWins[1] = 0;
        LevelIndex = 0;
        LoadLevel(0);
    }

    void DestroyPlayers()
    {
        for (int i = 0; i < 2; i++)
        {
            if (players[i] != null)
            {
                players[i].gameObject.SetActive(false);
                Destroy(players[i].gameObject);
            }
            players[i] = null;
            Players[i] = null;
        }
    }

    void LoadLevel(int index)
    {
        LevelIndex = index;
        Time.timeScale = 1f;
        coins[0] = coins[1] = 0;
        roundWinner = -1;
        respawnTimers[0] = respawnTimers[1] = 0f;
        checkpointCols[0] = checkpointCols[1] = -1;
        headBounceCooldown[0] = headBounceCooldown[1] = 0f;
        headStompPrevFeet[0] = headStompPrevFeet[1] = float.NaN;
        headStompPrevHead[0] = headStompPrevHead[1] = float.NaN;
        capturingKey = false;
        state = State.Playing;

        if (levelRoot != null) Destroy(levelRoot);
        levelRoot = new GameObject("Level");
        string[] map;
        if (mode == GameMode.Adventure) map = LevelData.AdventureLevel;
        else if (mode == GameMode.Custom && customMaps.Count > 0)
            map = customMaps[Mathf.Clamp(index, 0, customMaps.Count - 1)];
        else map = LevelData.Levels[index];
        customHudLabel = "";
        if (mode == GameMode.Custom && customMaps.Count > 0)
        {
            int ci = Mathf.Clamp(index, 0, customMaps.Count - 1);
            string mapName = ci < customMapNames.Count ? customMapNames[ci] : "";
            string label = "";
            if (!string.IsNullOrEmpty(customSetName) && !string.IsNullOrEmpty(mapName)) label = customSetName + " · " + mapName;
            else if (!string.IsNullOrEmpty(mapName)) label = mapName;
            else if (!string.IsNullOrEmpty(customSetName)) label = customSetName;
            if (customMaps.Count > 1 && !string.IsNullOrEmpty(label)) label += "  " + (ci + 1) + "/" + customMaps.Count;
            customHudLabel = label;
        }
        LevelBuilder.Build(map, levelRoot.transform);
        checkpoints = levelRoot.GetComponentsInChildren<Checkpoint>();
        turrets = levelRoot.GetComponentsInChildren<Turret>();
        FitBackground(map[0].Length);

        TotalCoins = 0;
        foreach (string row in map)
            foreach (char c in row)
                if (c == LevelData.Coin) TotalCoins++;

        DestroyPlayers();
        SpawnPlayer(0, 2f, 2f);
        if (mode == GameMode.TwoPlayer)
        {
            SpawnPlayer(1, 2.6f, 2f);
            Physics2D.IgnoreCollision(players[0].GetComponent<Collider2D>(), players[1].GetComponent<Collider2D>(), true);
        }

        cameraFollow.target = players[0].transform;
        cameraFollow.fixedY = 3.5f;
        cameraFollow.transform.position = new Vector3(players[0].transform.position.x, 3.5f, -10f);

        if (mode == GameMode.TwoPlayer)
        {
            cam.rect = new Rect(0f, 0f, 0.5f, 1f);
            cam.orthographicSize = 4.4f;
            camP2.enabled = true;
            camP2.rect = new Rect(0.5f, 0f, 0.5f, 1f);
            camP2.orthographicSize = 4.4f;
            cameraFollowP2.target = players[1].transform;
            cameraFollowP2.fixedY = 3.5f;
            cameraFollowP2.transform.position = new Vector3(players[1].transform.position.x, 3.5f, -10f);
        }
        else
        {
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            cam.orthographicSize = 5f;
            camP2.enabled = false;
            cameraFollowP2.target = null;
        }
        ApplyTheme(mode == GameMode.Adventure ? 3 : index);
        if (OnlinePlayActive) ApplyOnlineViewForRole();
    }

    // 联机：双方各玩各的本地角色（房主 P1、客人 P2）；对手只作为隐藏、不参与物理的木偶占位。
    void ApplyOnlineViewForRole()
    {
        if (online == null || !online.IsActive) return;
        int local = online.Role == OnlineRole.Guest ? 1 : 0;
        int remote = 1 - local;
        if (players[remote] != null)
        {
            players[remote].SetPuppet(true);
            players[remote].SetLocked(false);
        }
        if (players[local] != null)
        {
            players[local].SetPuppet(false);
            players[local].UseRemoteInput = false;
            players[local].SetLocked(false);
        }
        if (camP2 != null) camP2.enabled = false;
        if (cam != null)
        {
            cam.rect = new Rect(0f, 0f, 1f, 1f);
            cam.orthographicSize = 5f;
        }
        if (cameraFollow != null && players[local] != null)
        {
            cameraFollow.target = players[local].transform;
            cameraFollow.fixedY = 3.5f;
            cameraFollow.transform.position = new Vector3(players[local].transform.position.x, 3.5f, -10f);
        }
        if (cameraFollowP2 != null) cameraFollowP2.target = null;
        ApplyOnlineVisibility();
    }

    // 联机对手是“幽灵位置”：默认隐藏，收到同关卡位置后才显示；不参与碰撞、死亡或关卡推进。
    void ApplyOnlineVisibility()
    {
        if (online == null || !online.IsActive || !onlineStarted) return;
        int remote = 1 - OnlineLocalIndex;
        if (players[OnlineLocalIndex] != null) players[OnlineLocalIndex].SetVisualVisible(true);
        if (players[remote] != null) players[remote].SetVisualVisible(false);
    }

    // 背景底图 140 格宽；长图冒险 / 自定义地图加宽时横向拉伸覆盖整张地图，避免天空出现空白边。
    void FitBackground(int mapWidth)
    {
        if (backgroundRenderer == null) return;
        float bgWidth = Mathf.Max(140f, mapWidth + 16f);
        backgroundRenderer.transform.localScale = new Vector3(bgWidth / 140f, 1f, 1f);
        backgroundRenderer.transform.position = new Vector3(bgWidth * 0.5f - 8f, 5f, 0f);
    }

    void SpawnPlayer(int index, float x, float y)
    {
        var go = new GameObject(index == 0 ? "Player 1" : "Player 2");
        go.transform.position = new Vector3(x, y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.player_idle;
        sr.sortingOrder = 5;
        sr.color = index == 0 ? Color.white : new Color(0.72f, 0.86f, 1f, 1f);
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.6f, 1.05f);
        col.offset = new Vector2(0f, 0.525f);
        col.sharedMaterial = PhysicsMaterials.NoFriction;
        go.AddComponent<Rigidbody2D>();
        var pc = go.AddComponent<PlayerController>();
        pc.PlayerIndex = index;
        players[index] = pc;
        Players[index] = pc;
    }

    // ------------------------------------------------------------------ gameplay callbacks
    public void OnPlayerDeath(int index)
    {
        if (state != State.Playing || index < 0 || index > 1) return;
        PlayerController p = players[index];
        if (p == null || p.Dead) return;
        ClearTurretLocks();
        p.Kill();
        if (mode != GameMode.TwoPlayer)
        {
            state = State.Dead;
            timer = 1.0f;
        }
        else
        {
            respawnTimers[index] = 1.0f; // 2P：倒下 1 秒后回到起点继续追
        }
    }

    public void OnCoinCollected(int index, GameObject coin)
    {
        if (state != State.Playing || index < 0 || index > 1) return;
        coins[index]++;
        Destroy(coin);
    }

    public void OnCheckpoint(int index, Checkpoint cp)
    {
        if (state != State.Playing || index < 0 || index > 1 || cp == null) return;
        if (cp.Column > checkpointCols[index])
        {
            checkpointCols[index] = cp.Column;
            cp.Activate();
        }
    }

    Vector3 SpawnPos(int index)
    {
        int col = checkpointCols[index];
        if (col >= 0) return new Vector3(col + 0.5f, 2f, 0f);
        return new Vector3(index == 0 ? 2f : 2.6f, 2f, 0f);
    }

    public void OnReachGoal(int index)
    {
        if (state != State.Playing || index < 0 || index > 1) return;
        ClearTurretLocks();
        roundWinner = index;
        var door = Object.FindObjectOfType<GoalDoor>();
        if (door != null) door.Open();

        if (mode == GameMode.Adventure)
        {
            players[0].StopForWin();
            state = State.Complete;
            completeCooldown = 0.8f;
            return;
        }
        if (mode == GameMode.Custom)
        {
            players[0].StopForWin();
            if (LevelIndex + 1 >= customMaps.Count)
            {
                // 编辑器验证通关：最后一张地图完成后写入本地通关凭据，解锁云端发布。
                MapProof.MarkCleared(verifyToken, verifyHash);
                verifyToken = "";
                state = State.Complete;
                completeCooldown = 0.8f;
            }
            else
            {
                state = State.RoundWon;
                timer = 1.6f;
            }
            return;
        }
        if (OnlinePlayActive)
        {
            // 联机只在本机判定自己的通关与用时；不等待、不推动对手的关卡，也不受对手死亡影响。
            if (index != OnlineLocalIndex || players[index] == null) return;
            players[index].StopForWin();
            if (LevelIndex + 1 >= LevelData.LevelCount)
            {
                if (!onlineLocalFinished)
                {
                    onlineLocalFinished = true;
                    onlineLocalFinishTime = Mathf.Max(0f, Time.time - onlineRaceStartTime);
                    online.SendFinish(onlineLocalFinishTime);
                }
                state = State.Complete;
                completeCooldown = 0.8f;
            }
            else
            {
                state = State.RoundWon;
                timer = 1.2f;
            }
            return;
        }
        if (mode == GameMode.Single)
        {
            players[0].StopForWin();
        }
        else
        {
            roundWins[index]++;
            for (int i = 0; i < 2; i++)
                if (players[i] != null && !players[i].Dead) players[i].StopForWin();
        }

        if (LevelIndex + 1 >= LevelData.LevelCount)
        {
            state = State.Complete;
            completeCooldown = 0.8f;
        }
        else
        {
            state = State.RoundWon;
            timer = mode == GameMode.TwoPlayer ? 1.9f : 1.6f;
        }
    }

    // ------------------------------------------------------------------ update
    void Update()
    {
        if (menuNoticeTimer > 0f) menuNoticeTimer -= Time.unscaledDeltaTime;
        if (state == State.Menu) { HandleMenuInput(); return; }
        if (state == State.KeyMenu) { HandleKeyMenuInput(); return; }
        if (state == State.DisplayMenu) { HandleDisplayMenuInput(); return; }
        if (state == State.CheatsMenu) { HandleCheatMenuInput(); return; }
        if (state == State.OnlineLobby)
        {
            HandleOnlineLobbyInput();
            if (state == State.OnlineLobby && online != null && online.Role == OnlineRole.Host &&
                (online.BrokerReady || online.P2PReady) && online.PeerReady && !onlineStarted)
                StartOnlineHost();
            return;
        }
        if (state == State.CustomImport) { HandleCustomImportInput(); return; }
        if (state == State.Paused) { HandlePauseInput(); return; }
        if (state == State.Playing)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { PauseGame(); return; }
            UpdateTurretLocks();
            if (mode == GameMode.TwoPlayer)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (players[i] != null && players[i].Dead)
                    {
                        respawnTimers[i] -= Time.deltaTime;
                        if (respawnTimers[i] <= 0f)
                        {
                            players[i].RespawnAt(SpawnPos(i));
                            respawnTimers[i] = 0f;
                        }
                    }
                    // 踩别人的头弹起（本地 2P 保留；联机时对手是不可碰撞的占位，不再参与踩头）。
                    if (headBounceCooldown[i] > 0f) headBounceCooldown[i] -= Time.deltaTime;
                    if (!OnlinePlayActive)
                    {
                        PlayerController a = players[i], b = players[1 - i];
                        if (a != null && b != null && !a.Dead && !b.Dead && !a.Frozen && !b.Frozen)
                        {
                            float dx = Mathf.Abs(a.transform.position.x - b.transform.position.x);
                            float topB = b.transform.position.y + 1.08f;
                            float feetA = a.transform.position.y;
                            bool inBand = feetA <= topB + 0.15f && feetA >= topB - 0.60f;
                            bool crossed = !float.IsNaN(headStompPrevFeet[i]) && !float.IsNaN(headStompPrevHead[1 - i]) &&
                                           headStompPrevFeet[i] >= headStompPrevHead[1 - i] - 0.05f &&
                                           feetA <= topB + 0.10f;
                            if (headBounceCooldown[i] <= 0f && a.VerticalVelocity < 1.0f && dx < 0.78f && (inBand || crossed))
                            {
                                a.BounceFrom(12.5f);
                                headBounceCooldown[i] = 0.25f;
                            }
                        }
                    }
                }
                // 跨帧追踪放在两名玩家都判定完之后，避免先更新的一方污染另一方的“上一帧头顶”数据。
                for (int i = 0; i < 2; i++)
                {
                    PlayerController p = players[i];
                    if (p == null || p.Dead || p.Frozen)
                    {
                        headStompPrevFeet[i] = float.NaN;
                        headStompPrevHead[i] = float.NaN;
                    }
                    else
                    {
                        headStompPrevFeet[i] = p.transform.position.y;
                        headStompPrevHead[i] = p.transform.position.y + 1.08f;
                    }
                }
            }
        }
        else if (state == State.Dead)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                if (players[0] != null) players[0].RespawnAt(SpawnPos(0));
                state = State.Playing;
            }
        }
        else if (state == State.RoundWon)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) LoadLevel(LevelIndex + 1);
        }
        else if (state == State.Complete)
        {
            if (completeCooldown > 0f) completeCooldown -= Time.deltaTime;
            else if (OnlinePlayActive)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) { EnterMenu(); return; }
                bool resolved = onlineLocalFinished && onlinePeerFinishTime >= 0f;
                if (resolved && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                                 Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0)))
                    EnterMenu();
            }
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                     Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
                EnterMenu();
        }
    }

    void UpdateTurretLocks()
    {
        ClearTurretLocks();
        if (turrets == null) return;
        for (int i = 0; i < turrets.Length; i++)
        {
            if (turrets[i] == null) continue;
            int idx = turrets[i].FindTargetPlayer();
            if (idx >= 0 && idx < players.Length && players[idx] != null && !players[idx].Dead)
                players[idx].SetLocked(true);
        }
    }

    void ClearTurretLocks()
    {
        for (int i = 0; i < 2; i++)
            if (players[i] != null) players[i].SetLocked(false);
    }

    void PauseGame()
    {
        if (state != State.Playing) return;
        state = State.Paused;
        pauseIndex = 0;
        Time.timeScale = 0f;
        ClearTurretLocks();
    }

    void ResumeGame()
    {
        if (state != State.Paused) return;
        state = State.Playing;
        Time.timeScale = 1f;
    }

    void HandlePauseInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { ResumeGame(); return; }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            pauseIndex = (pauseIndex + 1) % 2;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            ActivatePauseOption();
    }

    void ActivatePauseOption()
    {
        if (pauseIndex == 0) ResumeGame();
        else EnterMenu();
    }

    void HandleMenuInput()
    {
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            menuIndex = (menuIndex + 7) % 8;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            menuIndex = (menuIndex + 1) % 8;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            ActivateMenuOption();
    }

    void ActivateMenuOption()
    {
        if (menuIndex == 0) StartGame(GameMode.Single);
        else if (menuIndex == 1) StartGame(GameMode.TwoPlayer);
        else if (menuIndex == 2) StartGame(GameMode.Adventure);
        else if (menuIndex == 3) { state = State.OnlineLobby; EnterOnlineLobby(); }
        else if (menuIndex == 4) OpenCustomImport();
        else if (menuIndex == 5) { state = State.KeyMenu; keyMenuIndex = 0; capturingKey = false; }
        else if (menuIndex == 6) { state = State.DisplayMenu; displayIndex = 0; }
        else { state = State.CheatsMenu; cheatIndex = 0; }
    }

    void HandleDisplayMenuInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) { state = State.Menu; menuIndex = 6; return; }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            displayIndex = (displayIndex + 2) % 3;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            displayIndex = (displayIndex + 1) % 3;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            ActivateDisplayOption();
    }

    void ActivateDisplayOption()
    {
        if (displayIndex == 0) DisplaySettings.ToggleFullscreen();
        else if (displayIndex == 1) DisplaySettings.CycleResolution();
        else { state = State.Menu; menuIndex = 6; }
    }

    void HandleCheatMenuInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) { state = State.Menu; menuIndex = 7; return; }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) cheatIndex = (cheatIndex + 2) % 3;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) cheatIndex = (cheatIndex + 1) % 3;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            ActivateCheatRow();
    }

    void ActivateCheatRow()
    {
        if (cheatIndex == 0) Cheats.KillEnemiesOnStomp = !Cheats.KillEnemiesOnStomp;
        else if (cheatIndex == 1) Cheats.InfiniteAirJumps = !Cheats.InfiniteAirJumps;
        else { state = State.Menu; menuIndex = 7; }
    }

    void HandleKeyMenuInput()
    {
        if (capturingKey)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { capturingKey = false; return; }
            for (int i = 0; i < KeyBindings.AllowedKeys.Length; i++)
            {
                KeyCode k = KeyBindings.AllowedKeys[i];
                if (Input.GetKeyDown(k))
                {
                    KeyBindings.Set(keyMenuIndex, k);
                    capturingKey = false;
                    break;
                }
            }
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) { EnterMenu(); return; }
        if (Input.GetKeyDown(KeyCode.R)) { KeyBindings.ResetDefaults(); return; }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            keyMenuIndex = (keyMenuIndex + 5) % 6;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            keyMenuIndex = (keyMenuIndex + 1) % 6;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            capturingKey = true;
    }

    // ------------------------------------------------------------------ custom map import
    void OpenCustomImport()
    {
        state = State.CustomImport;
        customText = PlayerPrefs.GetString("pr_custom_text", customText);
        customError = null;
        customStatus = null;
    }

    void HandleCustomImportInput()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) { EnterMenu(); return; }
        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
                    Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
        if (ctrl && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            StartCustomFromText();
    }

    void StartCustomFromText()
    {
        string setName;
        List<string> names;
        List<string[]> maps;
        string err;
        if (!TryParseCustomSet(customText, out setName, out names, out maps, out err))
        {
            customError = err;
            customStatus = null;
            return;
        }
        customSetName = setName;
        verifyToken = "";
        verifyHash = "";
        customMapNames.Clear(); customMapNames.AddRange(names);
        customMaps.Clear(); customMaps.AddRange(maps);
        customError = null;
        customStatus = "ui_custom_ok";
        PlayerPrefs.SetString("pr_custom_text", customText);
        PlayerPrefs.Save();
        StartGame(GameMode.Custom);
    }

    void CopyCustomMapText()
    {
        GUIUtility.systemCopyBuffer = customText;
        customStatus = "ui_custom_copied";
        customError = null;
    }

    static bool IsCustomChar(char c)
    {
        return c == LevelData.Ground || c == LevelData.Platform || c == LevelData.Spike ||
               c == LevelData.Coin || c == LevelData.Flag || c == LevelData.Turret ||
               c == LevelData.Lava || c == LevelData.Enemy || c == LevelData.Checkpoint ||
               c == LevelData.Trampoline ||
               c == LevelData.Empty;
    }

    static string SanitizeCustomName(string value, string fallback, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return fallback;
        StringBuilder sb = new StringBuilder();
        foreach (char ch in value)
        {
            if (ch == '\n' || ch == '\r' || ch == '\t') sb.Append(' ');
            else if (!char.IsControl(ch)) sb.Append(ch);
            if (sb.Length >= maxLength) break;
        }
        string result = sb.ToString().Trim();
        return result.Length == 0 ? fallback : result;
    }

    // 支持三种输入：单张地图（11 行字符文本）、地图集 JSON、或者只含一张地图的地图集 JSON。
    static bool TryParseCustomSet(string text, out string setName, out List<string> names, out List<string[]> maps, out string errorTexture)
    {
        setName = "";
        names = new List<string>();
        maps = new List<string[]>();
        errorTexture = null;
        if (string.IsNullOrEmpty(text)) { errorTexture = "ui_custom_err_empty"; return false; }
        if (!text.TrimStart().StartsWith("{"))
        {
            string[] single;
            string err;
            if (!TryParseCustomMap(text, out single, out err)) { errorTexture = err; return false; }
            names.Add("");
            maps.Add(single);
            return true;
        }
        CustomSetJson set = null;
        try { set = JsonUtility.FromJson<CustomSetJson>(text); }
        catch (System.Exception) { errorTexture = "ui_custom_err_set"; return false; }
        if (set == null || set.maps == null || set.maps.Length == 0 || set.maps.Length > 60)
        {
            errorTexture = "ui_custom_err_set";
            return false;
        }
        for (int i = 0; i < set.maps.Length; i++)
        {
            CustomMapJson entry = set.maps[i];
            string[] parsed;
            string err;
            if (entry == null || !TryParseCustomMap(entry.map, out parsed, out err))
            {
                errorTexture = "ui_custom_err_set";
                return false;
            }
            names.Add(SanitizeCustomName(entry.name, "地图 " + (i + 1), 40));
            maps.Add(parsed);
        }
        setName = SanitizeCustomName(set.name, "自定义地图集", 40);
        return true;
    }

    // 地图约定：11 行；至少 20 列、最多 240 列；行尾不足的列自动补空；必须含木门和地面。
    static bool TryParseCustomMap(string text, out string[] map, out string errorTexture)
    {
        map = null;
        errorTexture = null;
        if (string.IsNullOrEmpty(text)) { errorTexture = "ui_custom_err_empty"; return false; }
        string[] raw = text.Replace("\r", "").Split('\n');
        List<string> rows = new List<string>();
        foreach (string line in raw)
        {
            string trimmed = line.Trim();
            if (trimmed.Length > 0) rows.Add(trimmed);
        }
        if (rows.Count == 0) { errorTexture = "ui_custom_err_empty"; return false; }
        if (rows.Count != 11) { errorTexture = "ui_custom_err_rows"; return false; }

        int width = 0;
        foreach (string row in rows) if (row.Length > width) width = row.Length;
        if (width < 20 || width > 240) { errorTexture = "ui_custom_err_width"; return false; }

        bool hasGoal = false, hasGround = false;
        for (int r = 0; r < rows.Count; r++)
        {
            string row = rows[r].PadRight(width, LevelData.Empty);
            for (int c = 0; c < width; c++)
            {
                char ch = row[c];
                if (!IsCustomChar(ch)) { errorTexture = "ui_custom_err_chars"; return false; }
                if (ch == LevelData.Flag) hasGoal = true;
                if (ch == LevelData.Ground) hasGround = true;
            }
            rows[r] = row;
        }
        if (!hasGround) { errorTexture = "ui_custom_err_ground"; return false; }
        if (!hasGoal) { errorTexture = "ui_custom_err_goal"; return false; }
        map = rows.ToArray();
        return true;
    }

    // ------------------------------------------------------------------ online lobby / game flow
    void EnterOnlineLobby()
    {
        if (online != null && online.IsActive) online.Leave();
        onlineStarted = false;
        onlineJoining = false;
        onlineIndex = 0;
        onlineCode = "";
        peerRoomCode = "";
        menuNoticeTimer = 0f;
        menuNotice = null;
    }

    void HandleOnlineLobbyInput()
    {
        if (online != null && online.IsActive)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
            {
                online.Leave();
                EnterMenu();
            }
            return;
        }
        if (onlineJoining)
        {
            onlineCode = OnlineSession.NormalizeRoomCode(onlineCode);
            if (Input.GetKeyDown(KeyCode.Escape)) { onlineJoining = false; onlineCode = ""; return; }
            if (Input.GetKeyDown(KeyCode.Backspace) && onlineCode.Length > 0)
                onlineCode = onlineCode.Substring(0, onlineCode.Length - 1);
            if (onlineCode.Length < 4)
            {
                for (int i = (int)KeyCode.A; i <= (int)KeyCode.Z; i++)
                {
                    if (!Input.GetKeyDown((KeyCode)i)) continue;
                    char ch = (char)('A' + (i - (int)KeyCode.A));
                    string next = OnlineSession.NormalizeRoomCode(onlineCode + ch);
                    if (next.Length > onlineCode.Length) onlineCode = next;
                    i = (int)KeyCode.Z + 1; // 一帧只取一个字符
                }
                for (int d = 0; d <= 9 && onlineCode.Length < 4; d++)
                {
                    if (!Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0 + d))) continue;
                    string next = OnlineSession.NormalizeRoomCode(onlineCode + (char)('0' + d));
                    if (next.Length > onlineCode.Length) onlineCode = next;
                    break;
                }
            }
            if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && onlineCode.Length == 4)
            {
                onlineJoining = false;
                onlineStarted = false;
                peerRoomCode = onlineCode;
                online.JoinRoom(onlineCode);
            }
            return;
        }
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace)) { EnterMenu(); return; }
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            onlineIndex = (onlineIndex + 2) % 3;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            onlineIndex = (onlineIndex + 1) % 3;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            ActivateOnlineOption();
    }

    void ActivateOnlineOption()
    {
        if (onlineIndex == 0)
        {
            if (online == null || online.IsActive) return;
            string code = OnlineSession.MakeRoomCode();
            onlineCode = code;
            peerRoomCode = code;
            onlineJoining = false;
            onlineStarted = false;
            online.HostRoom(code);
        }
        else if (onlineIndex == 1)
        {
            onlineJoining = true;
            onlineCode = "";
        }
        else EnterMenu();
    }

    void ResetOnlineRaceState()
    {
        onlineLocalFinished = false;
        onlineLocalFinishTime = 0f;
        onlinePeerFinishTime = -1f;
        onlineRaceStartTime = Time.time;
        onlineHeartbeatTimer = Time.unscaledTime;
        onlineGhostTimer = Time.unscaledTime;
    }

    void StartOnlineHost()
    {
        if (online == null || online.Role != OnlineRole.Host || !online.PeerReady || onlineStarted) return;
        onlineStarted = true;
        online.Started = true;
        ResetOnlineRaceState();
        StartGame(GameMode.TwoPlayer);
        onlineRaceStartTime = Time.time;
        online.SendStart(0);
    }

    void OnOnlineMessage(NetMsg msg)
    {
        if (msg == null || online == null) return;
        if (msg.t == "start" && online.Role == OnlineRole.Guest)
        {
            if (onlineStarted) return;
            onlineStarted = true;
            online.Started = true;
            mode = GameMode.TwoPlayer;
            roundWins[0] = roundWins[1] = 0;
            ResetOnlineRaceState();
            LoadLevel(msg.level);
            onlineRaceStartTime = Time.time;
            return;
        }
        if (!onlineStarted) return;
        if (msg.t == "finish")
        {
            // 对手只上报最终通关用时；不接收位置、死亡、金币或关卡推进。
            if (msg.time >= 0f) onlinePeerFinishTime = msg.time;
            return;
        }
        if (msg.t == "pos")
        {
            // 只用于显示对手：同关卡才显示，不同关卡隐藏；绝不会触发本地死亡/碰撞。
            int remote = 1 - OnlineLocalIndex;
            PlayerController ghost = players[remote];
            if (ghost != null)
            {
                if (msg.lvl == LevelIndex)
                {
                    ghost.SetVisualVisible(true);
                    ghost.ApplyNetState(msg.x0, msg.y0, msg.vx0, msg.vy0, msg.d0 == 1, msg.f0 == 1);
                }
                else
                {
                    ghost.SetVisualVisible(false);
                }
            }
            return;
        }
        if (msg.t == "hb") return;
        if (msg.t == "leave") OnlinePeerLost();
    }

    void OnlinePeerLost()
    {
        if (menuNoticeTimer <= 0f)
        {
            menuNotice = "ui_online_left";
            menuNoticeTimer = 5f;
        }
        EnterMenu();
    }

    void LateUpdate()
    {
        if (online == null || !online.IsActive || !onlineStarted) return;
        float now = Time.unscaledTime;
        // 联机只保留心跳与最终通关消息；每 0.8 秒一次心跳用于检测掉线。
        if (now - onlineHeartbeatTimer >= 0.8f)
        {
            onlineHeartbeatTimer = now;
            online.SendHeartbeat();
        }
        if (now - onlineGhostTimer >= 0.1f)
        {
            onlineGhostTimer = now;
            PlayerController localPlayer = players[OnlineLocalIndex];
            if (localPlayer != null)
                online.SendGhost(localPlayer.transform.position.x, localPlayer.transform.position.y,
                    localPlayer.HorizontalVelocity, localPlayer.VerticalVelocity,
                    localPlayer.Dead, localPlayer.Frozen, LevelIndex);
        }
        if (online.Started && now - online.LastPeerTime > 12f) OnlinePeerLost();
    }

    // ------------------------------------------------------------------ UI drawing helpers
    static void DrawTex(string name, float x, float y, float scale)
    {
        Texture2D tex = PixelUI.Get(name);
        if (tex == null) return;
        GUI.DrawTexture(new Rect(x, y, tex.width * scale, tex.height * scale), tex, ScaleMode.StretchToFill, true);
    }

    static void DrawCentered(string name, float centerX, float y, float scale)
    {
        Texture2D tex = PixelUI.Get(name);
        if (tex == null) return;
        float w = tex.width * scale;
        GUI.DrawTexture(new Rect(centerX - w * 0.5f, y, w, tex.height * scale), tex, ScaleMode.StretchToFill, true);
    }

    // 动态文字（地图集名 / 地图名）：使用随包发布的 Fusion Pixel 中文字体。
    void DrawDynamicText(string text, float x, float y, int size, Color color,
                         TextAnchor anchor = TextAnchor.UpperLeft, float width = -1f)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (dynamicUiFont == null) dynamicUiFont = Resources.Load<Font>("Fonts/fusion-pixel-12px-proportional-zh_hans");
        if (dynamicUiFont == null) return;
        if (dynamicTextStyle == null)
        {
            dynamicTextStyle = new GUIStyle();
            dynamicShadowStyle = new GUIStyle();
        }
        if (width <= 0f) width = Screen.width - x - 16f;
        foreach (GUIStyle style in new[] { dynamicTextStyle, dynamicShadowStyle })
        {
            style.font = dynamicUiFont;
            style.fontSize = size;
            style.alignment = anchor;
            style.wordWrap = false;
            style.clipping = TextClipping.Clip;
            style.richText = false;
        }
        Color prev = GUI.color;
        GUI.color = Color.white;
        float h = size + 10f;
        dynamicShadowStyle.normal.textColor = new Color(0.06f, 0.07f, 0.11f, 0.95f);
        GUI.Label(new Rect(x + 2f, y + 2f, width, h), text, dynamicShadowStyle);
        dynamicTextStyle.normal.textColor = color;
        GUI.Label(new Rect(x, y, width, h), text, dynamicTextStyle);
        GUI.color = prev;
    }

    static Color[] MenuColors()
    {
        return new[]
        {
            new Color(250f / 255f, 225f / 255f, 74f / 255f, 1f),
            new Color(124f / 255f, 255f / 255f, 138f / 255f, 1f),
            new Color(255f / 255f, 180f / 255f, 90f / 255f, 1f),
        };
    }

    void OnGUI()
    {
        if (state == State.Menu) { DrawMenu(); return; }
        if (state == State.KeyMenu) { DrawKeyMenu(); return; }
        if (state == State.DisplayMenu) { DrawDisplayMenu(); return; }
        if (state == State.CheatsMenu) { DrawCheatsMenu(); return; }
        if (state == State.OnlineLobby) { DrawOnlineLobby(); return; }
        if (state == State.CustomImport) { DrawCustomImport(); return; }
        if (state == State.Paused) { DrawPause(); return; }

        if (OnlinePlayActive) DrawOnlineHud();
        else if (mode == GameMode.TwoPlayer) DrawTwoPlayerHud();
        else DrawSingleHud();

        if (state == State.Dead)
            DrawOverlay("ui_overlay_fail");
        else if (state == State.RoundWon)
        {
            DrawOverlay(OnlinePlayActive ? "ui_overlay_clear" :
                (mode == GameMode.TwoPlayer ? (roundWinner == 0 ? "ui_overlay_p1_win" : "ui_overlay_p2_win") : "ui_overlay_clear"));
            if (mode == GameMode.Custom && LevelIndex + 1 < customMaps.Count && LevelIndex + 1 < customMapNames.Count)
                DrawDynamicText("下一张 · " + customMapNames[LevelIndex + 1], 0f, Screen.height * 0.60f, 24,
                    new Color(1f, 0.95f, 0.75f, 1f), TextAnchor.UpperCenter, Screen.width);
        }
        else if (state == State.Complete)
        {
            if (OnlinePlayActive)
            {
                DrawOnlineRaceComplete();
            }
            else
            {
                if (mode == GameMode.TwoPlayer)
                {
                    string nm = roundWins[0] > roundWins[1] ? "ui_overlay_champion_p1" :
                                roundWins[1] > roundWins[0] ? "ui_overlay_champion_p2" : "ui_overlay_draw";
                    DrawOverlay(nm);
                }
                else if (mode == GameMode.Adventure) DrawOverlay("ui_overlay_adventure_clear");
                else if (mode == GameMode.Custom)
                {
                    DrawOverlay("ui_overlay_custom_clear");
                    if (!string.IsNullOrEmpty(customSetName) && customMaps.Count > 1)
                        DrawDynamicText(customSetName + " · 共 " + customMaps.Count + " 张地图", 0f, Screen.height * 0.56f, 24,
                            new Color(1f, 0.95f, 0.75f, 1f), TextAnchor.UpperCenter, Screen.width);
                }
                else DrawOverlay("ui_overlay_complete");
                DrawCentered("ui_overlay_return_tip", Screen.width * 0.5f, Screen.height * 0.64f, 2f);
            }
        }
        if (state == State.Playing) TouchControls.DrawOnGUI();
    }

    void DrawSingleHud()
    {
        bool adventure = mode == GameMode.Adventure;
        if (adventure)
        {
            DrawTex("ui_hud_adventure", 16f, 14f, 2f);
            DrawTex("ui_hud_adv_coins_" + Mathf.Min(coins[0], TotalCoins), 16f, 48f, 2f);
        }
        else if (mode == GameMode.Custom)
        {
            if (!string.IsNullOrEmpty(customHudLabel))
                DrawDynamicText(customHudLabel, 16f, 10f, 24, new Color(0.49f, 1f, 0.54f, 1f));
            else
                DrawTex("ui_hud_custom", 16f, 14f, 2f);
            DrawTex("ui_hud_custom_coins_" + Mathf.Min(coins[0], 400), 16f, 48f, 2f);
        }
        else
        {
            DrawTex("ui_hud_level_" + LevelIndex, 16f, 14f, 2f);
            DrawTex("ui_hud_coins_" + LevelIndex + "_" + Mathf.Min(coins[0], TotalCoins), 16f, 48f, 2f);
        }
        if (TouchControls.Enabled) DrawTex("ui_hud_controls_touch", 16f, 82f, 2f);
        else DrawControlsHint(16f, 82f, 0);
    }

    // 联机全屏 HUD：只显示自己这一侧的角色数据与操作提示。
    void DrawOnlineHud()
    {
        bool guest = online != null && online.Role == OnlineRole.Guest;
        int local = guest ? 1 : 0;
        float elapsed = onlineLocalFinished ? onlineLocalFinishTime : Mathf.Max(0f, Time.time - onlineRaceStartTime);
        DrawDynamicText("用时 " + elapsed.ToString("0.00") + " 秒", 0f, 54f, 24,
            new Color(1f, 0.95f, 0.75f, 1f), TextAnchor.UpperRight, Screen.width - 16f);
        DrawTex("ui_hud_level_" + LevelIndex, 16f, 14f, 2f);
        string coinsName = (guest ? "ui_hud_p2_coins_" : "ui_hud_p1_coins_") +
                           LevelIndex + "_" + Mathf.Min(coins[local], TotalCoins);
        DrawTex(coinsName, 16f, 48f, 2f);
        if (TouchControls.Enabled) DrawTex("ui_hud_controls_touch", 16f, 82f, 2f);
        else DrawControlsHint(16f, 82f, local);
    }

    // 联机结束：只比较双方各自上报的最终通关用时。
    void DrawOnlineRaceComplete()
    {
        float W = Screen.width, H = Screen.height;
        bool both = onlinePeerFinishTime >= 0f;
        string title;
        Color titleColor;
        if (!both)
        {
            title = "已通关！";
            titleColor = new Color(1f, 0.95f, 0.75f, 1f);
        }
        else
        {
            float diff = onlineLocalFinishTime - onlinePeerFinishTime;
            if (diff < -0.005f) { title = "你赢了！"; titleColor = new Color(0.49f, 1f, 0.54f, 1f); }
            else if (diff > 0.005f) { title = "你输了"; titleColor = new Color(1f, 0.45f, 0.45f, 1f); }
            else { title = "平局！"; titleColor = new Color(1f, 0.95f, 0.75f, 1f); }
        }
        DrawDynamicText(title, 0f, H * 0.28f, 40, titleColor, TextAnchor.UpperCenter, W);
        DrawDynamicText("你的用时：" + onlineLocalFinishTime.ToString("0.00") + " 秒", 0f, H * 0.42f, 24,
            Color.white, TextAnchor.UpperCenter, W);
        if (both)
        {
            DrawDynamicText("对手用时：" + onlinePeerFinishTime.ToString("0.00") + " 秒", 0f, H * 0.48f, 24,
                Color.white, TextAnchor.UpperCenter, W);
            DrawDynamicText("按 Enter / 空格返回主菜单", 0f, H * 0.60f, 24,
                new Color(1f, 0.95f, 0.75f, 1f), TextAnchor.UpperCenter, W);
        }
        else
        {
            DrawDynamicText("等待对手完成全部关卡…", 0f, H * 0.50f, 24,
                new Color(1f, 0.95f, 0.75f, 1f), TextAnchor.UpperCenter, W);
            DrawDynamicText("按 Esc 可离开比赛", 0f, H * 0.60f, 24,
                new Color(0.82f, 0.80f, 0.72f, 1f), TextAnchor.UpperCenter, W);
        }
    }

    void DrawTwoPlayerHud()
    {
        // 本地 2P：关卡标题放顶部正中，两边的玩家金币/键位提示各自靠本半屏左上角
        Texture2D lvl = PixelUI.Get("ui_hud_level_" + LevelIndex);
        if (lvl != null)
            GUI.DrawTexture(new Rect((Screen.width - lvl.width * 2f) * 0.5f, 8f, lvl.width * 2f, lvl.height * 2f), lvl, ScaleMode.StretchToFill, true);
        float half = Screen.width * 0.5f;
        DrawTex("ui_hud_p1_coins_" + LevelIndex + "_" + Mathf.Min(coins[0], TotalCoins), 12f, 44f, 2f);
        DrawTex("ui_hud_p2_coins_" + LevelIndex + "_" + Mathf.Min(coins[1], TotalCoins), half + 12f, 44f, 2f);
        DrawControlsHint(12f, 78f, 0, half);
        DrawControlsHint(half + 12f, 78f, 1, half);

        // 分屏中线
        GUI.color = new Color(0.1f, 0.12f, 0.18f, 0.85f);
        GUI.DrawTexture(new Rect(Screen.width * 0.5f - 2f, 0f, 4f, Screen.height), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    // 用当前键位的贴图 + 移动/跳跃标签拼一行动态操作提示
    void DrawControlsHint(float x, float y, int playerIndex, float maxWidth = 10000f)
    {
        const float s = 2f;
        float cx = x;
        KeyCode left = KeyBindings.Get(playerIndex * 3 + 0);
        KeyCode right = KeyBindings.Get(playerIndex * 3 + 1);
        KeyCode jump = KeyBindings.Get(playerIndex * 3 + 2);

        Texture2D t = PixelUI.Get(KeyBindings.TextureName(left));
        if (t != null) { GUI.DrawTexture(new Rect(cx, y, t.width * s, t.height * s), t, ScaleMode.StretchToFill, true); cx += t.width * s + 4f; }
        t = PixelUI.Get(KeyBindings.TextureName(right));
        if (t != null) { GUI.DrawTexture(new Rect(cx, y, t.width * s, t.height * s), t, ScaleMode.StretchToFill, true); cx += t.width * s + 6f; }
        t = PixelUI.Get("ui_hud_move");
        if (t != null) { GUI.DrawTexture(new Rect(cx, y, t.width * s, t.height * s), t, ScaleMode.StretchToFill, true); cx += t.width * s + 14f; }
        t = PixelUI.Get(KeyBindings.TextureName(jump));
        if (t != null) { GUI.DrawTexture(new Rect(cx, y, t.width * s, t.height * s), t, ScaleMode.StretchToFill, true); cx += t.width * s + 6f; }
        t = PixelUI.Get("ui_hud_jump");
        if (t != null) { GUI.DrawTexture(new Rect(cx, y, t.width * s, t.height * s), t, ScaleMode.StretchToFill, true); cx += t.width * s; }
    }

    void DrawOverlay(string name)
    {
        Texture2D tex = PixelUI.Get(name);
        if (tex == null) return;
        int scale = Mathf.Clamp(Mathf.FloorToInt(Screen.width * 0.9f / Mathf.Max(1, tex.width)), 2, 4);
        float w = tex.width * scale;
        float h = tex.height * scale;
        float x = (Screen.width - w) * 0.5f;
        float y = Screen.height * 0.38f - h * 0.5f;
        GUI.DrawTexture(new Rect(x, y, w, h), tex, ScaleMode.StretchToFill, true);
    }

    // ------------------------------------------------------------------ main menu / key menu drawing
    void DrawMenu()
    {
        float W = Screen.width, H = Screen.height, cx = W * 0.5f;
        int optScale = Mathf.Clamp(Mathf.FloorToInt(W / 400f), 2, 4);
        bool compact = H < 480f;
        int titleScale = compact ? 2 : Mathf.Clamp(optScale + 1, 3, 5);

        float panelW = Mathf.Min(W * 0.90f, 820f);
        float panelH = H * (compact ? 0.94f : 0.78f);
        float panelY = (H - panelH) * 0.5f;

        GUI.color = new Color(0.05f, 0.07f, 0.11f, 0.58f);
        GUI.DrawTexture(new Rect(cx - panelW * 0.5f, panelY, panelW, panelH), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float y = compact ? H * 0.035f : H * 0.12f;
        Texture2D tt = PixelUI.Get("ui_menu_title");
        DrawCentered("ui_menu_title", cx, y, titleScale);
        y += (tt != null ? tt.height * titleScale : 52f) + (compact ? Mathf.Max(4f, H * 0.012f) : 12f);
        if (!compact)
        {
            Texture2D st = PixelUI.Get("ui_menu_sub");
            DrawCentered("ui_menu_sub", cx, y, optScale);
            y += (st != null ? st.height * optScale : 26f) + Mathf.Max(22f, H * 0.045f);
        }
        y += compact ? Mathf.Max(4f, H * 0.018f) : Mathf.Max(4f, H * 0.015f);

        string[] baseNames = { "ui_menu_1p", "ui_menu_2p", "ui_menu_adv", "ui_menu_online",
                               "ui_menu_custom", "ui_menu_keys", "ui_menu_display", "ui_menu_cheats" };
        int cols = 2;
        float rowGap = compact ? Mathf.Max(4f, H * 0.018f) : Mathf.Max(8f, Mathf.Min(14f, H * 0.02f));
        float colGap = compact ? Mathf.Max(16f, W * 0.04f) : Mathf.Max(32f, W * 0.06f);
        float colW = Mathf.Min((panelW - 40f - colGap) * 0.5f, 310f);
        float left = cx - colW - colGap * 0.5f;
        float itemH = 13f * optScale;
        for (int i = 0; i < baseNames.Length; i++)
        {
            string nm = baseNames[i] + (i == menuIndex ? "_sel" : "");
            Texture2D tex = PixelUI.Get(nm);
            if (tex == null) continue;
            float w = tex.width * optScale, h = tex.height * optScale;
            int col = i % cols, row = i / cols;
            float centerX = left + col * (colW + colGap) + colW * 0.5f;
            float ry = y + row * (itemH + rowGap) + (itemH - h) * 0.5f;
            float x = centerX - w * 0.5f;
            GUI.DrawTexture(new Rect(x, ry, w, h), tex, ScaleMode.StretchToFill, true);
            menuRects[i] = new Rect(centerX - colW * 0.5f, y + row * (itemH + rowGap) - 3f, colW, itemH + rowGap);
        }
        DrawCentered("ui_menu_tip", cx, compact ? H - 30f : panelY + panelH - 42f, Mathf.Max(2, optScale - 1));
        if (menuNoticeTimer > 0f && !string.IsNullOrEmpty(menuNotice))
            DrawCentered(menuNotice, cx, H * 0.94f, 2f);

        var ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && ev.button == 0)
        {
            for (int i = 0; i < menuRects.Length; i++)
            {
                if (menuRects[i].Contains(ev.mousePosition))
                {
                    menuIndex = i;
                    ev.Use();
                    ActivateMenuOption();
                    return;
                }
            }
        }
    }

    void DrawKeyMenu()
    {
        float W = Screen.width, H = Screen.height, cx = W * 0.5f;
        int optScale = Mathf.Clamp(Mathf.FloorToInt(W / 400f), 2, 4);
        int titleScale = Mathf.Clamp(optScale + 1, 3, 5);
        float panelW = Mathf.Min(W * 0.88f, 840f);
        float panelX = cx - panelW * 0.5f;
        float panelY = H * 0.035f;
        float panelH = H * 0.93f;

        GUI.color = new Color(0.05f, 0.07f, 0.11f, 0.66f);
        GUI.DrawTexture(new Rect(panelX, panelY, panelW, panelH), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float y = H * 0.06f;
        Texture2D tt = PixelUI.Get("ui_keymenu_title");
        DrawCentered("ui_keymenu_title", cx, y, titleScale);
        y += (tt != null ? tt.height * titleScale : 52f) + 8f;
        Texture2D tip = PixelUI.Get("ui_keymenu_tip");
        DrawCentered("ui_keymenu_tip", cx, y, optScale);
        y += (tip != null ? tip.height * optScale : 26f) + Mathf.Max(12f, H * 0.025f);

        float rowScale = 2f;
        float rowH = Mathf.Max(32f, Mathf.Min(40f, H * 0.075f));
        float rowW = panelW * 0.84f;
        float rowX = cx - rowW * 0.5f;

        for (int i = 0; i < 6; i++)
        {
            bool sel = (i == keyMenuIndex);
            Rect rr = new Rect(rowX, y - 4f, rowW, rowH - 4f);
            keyRects[i] = rr;
            if (sel)
            {
                GUI.color = new Color(1f, 0.85f, 0.30f, capturingKey ? 0.34f : 0.24f);
                GUI.DrawTexture(rr, Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            string nm = "ui_keyrow_" + i + (sel ? "_sel" : "");
            DrawTex(nm, rowX + 24f, y + 3f, rowScale);
            Texture2D kt = PixelUI.Get(KeyBindings.TextureName(KeyBindings.Get(i)));
            if (kt != null)
            {
                float kw = kt.width * rowScale, kh = kt.height * rowScale;
                GUI.DrawTexture(new Rect(rowX + rowW * 0.76f - kw * 0.5f, y + 3f, kw, kh), kt, ScaleMode.StretchToFill, true);
            }
            y += rowH;
        }

        if (capturingKey)
            DrawCentered("ui_keymenu_capture", cx, Mathf.Min(y + 4f, H - 100f), optScale);

        float by = H - 64f;
        Texture2D rb = PixelUI.Get("ui_btn_reset");
        Texture2D bk = PixelUI.Get("ui_btn_back");
        if (rb != null)
        {
            float w = rb.width * 2f, h = rb.height * 2f;
            float x = cx - Mathf.Min(400f, W * 0.34f) - w * 0.5f;
            GUI.DrawTexture(new Rect(x, by, w, h), rb, ScaleMode.StretchToFill, true);
            keyResetRect = new Rect(x - 18f, by - 8f, w + 36f, h + 16f);
        }
        if (bk != null)
        {
            float w = bk.width * 2f, h = bk.height * 2f;
            float x = cx + Mathf.Min(400f, W * 0.34f) - w * 0.5f;
            GUI.DrawTexture(new Rect(x, by, w, h), bk, ScaleMode.StretchToFill, true);
            keyBackRect = new Rect(x - 18f, by - 8f, w + 36f, h + 16f);
        }

        var ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && ev.button == 0)
        {
            Vector2 mp = ev.mousePosition;
            for (int i = 0; i < 6; i++)
            {
                if (keyRects[i].Contains(mp))
                {
                    keyMenuIndex = i;
                    capturingKey = true;
                    ev.Use();
                    return;
                }
            }
            if (keyResetRect.Contains(mp)) { KeyBindings.ResetDefaults(); capturingKey = false; ev.Use(); return; }
            if (keyBackRect.Contains(mp)) { capturingKey = false; ev.Use(); EnterMenu(); return; }
        }
    }

    // ------------------------------------------------------------------ pause / display menus
    void DrawPause()
    {
        float W = Screen.width, H = Screen.height, cx = W * 0.5f;
        int optScale = Mathf.Clamp(Mathf.FloorToInt(W / 400f), 2, 4);
        int titleScale = Mathf.Clamp(optScale + 1, 3, 5);

        GUI.color = new Color(0.03f, 0.04f, 0.07f, 0.72f);
        GUI.DrawTexture(new Rect(0f, 0f, W, H), Texture2D.whiteTexture);
        GUI.color = Color.white;
        float panelW = Mathf.Min(W * 0.78f, 640f);
        float panelH = H * 0.62f;
        float panelY = (H - panelH) * 0.5f;
        GUI.color = new Color(0.09f, 0.11f, 0.17f, 0.96f);
        GUI.DrawTexture(new Rect(cx - panelW * 0.5f, panelY, panelW, panelH), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float y = H * 0.22f;
        Texture2D tt = PixelUI.Get("ui_pause_title");
        DrawCentered("ui_pause_title", cx, y, titleScale);
        y += (tt != null ? tt.height * titleScale : 60f) + Mathf.Max(24f, H * 0.06f);

        for (int i = 0; i < 2; i++)
        {
            string nm = (i == 0 ? "ui_pause_resume" : "ui_pause_menu") + (i == pauseIndex ? "_sel" : "");
            Texture2D tex = PixelUI.Get(nm);
            if (tex == null) continue;
            float w = tex.width * optScale, h = tex.height * optScale;
            float x = cx - w * 0.5f;
            GUI.DrawTexture(new Rect(x, y, w, h), tex, ScaleMode.StretchToFill, true);
            pauseRects[i] = new Rect(x - 40f, y - 8f, w + 80f, h + 16f);
            y += h + Mathf.Max(16f, H * 0.03f);
        }
        DrawCentered("ui_pause_tip", cx, panelY + panelH - 38f, Mathf.Max(2, optScale - 1));

        var ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && ev.button == 0)
        {
            for (int i = 0; i < 2; i++)
            {
                if (pauseRects[i].Contains(ev.mousePosition))
                {
                    pauseIndex = i;
                    ev.Use();
                    ActivatePauseOption();
                    return;
                }
            }
        }
    }

    void DrawDisplayMenu()
    {
        float W = Screen.width, H = Screen.height, cx = W * 0.5f;
        int optScale = Mathf.Clamp(Mathf.FloorToInt(W / 400f), 2, 4);
        int titleScale = Mathf.Clamp(optScale + 1, 3, 5);

        float panelW = Mathf.Min(W * 0.86f, 760f);
        float panelH = H * 0.72f;
        float panelY = (H - panelH) * 0.5f;
        GUI.color = new Color(0.05f, 0.07f, 0.11f, 0.72f);
        GUI.DrawTexture(new Rect(cx - panelW * 0.5f, panelY, panelW, panelH), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float y = H * 0.16f;
        Texture2D tt = PixelUI.Get("ui_display_title");
        DrawCentered("ui_display_title", cx, y, titleScale);
        y += (tt != null ? tt.height * titleScale : 60f) + Mathf.Max(22f, H * 0.05f);

        for (int i = 0; i < 3; i++)
        {
            string nm;
            if (i == 0) nm = DisplaySettings.Fullscreen ? "ui_display_full" : "ui_display_window";
            else if (i == 1) nm = "ui_display_res_" + DisplaySettings.ResIndex;
            else nm = "ui_display_back";
            if (i == displayIndex) nm += "_sel";
            Texture2D tex = PixelUI.Get(nm);
            if (tex == null) continue;
            float w = tex.width * optScale, h = tex.height * optScale;
            float x = cx - w * 0.5f;
            GUI.DrawTexture(new Rect(x, y, w, h), tex, ScaleMode.StretchToFill, true);
            displayRects[i] = new Rect(x - 36f, y - 8f, w + 72f, h + 16f);
            y += h + Mathf.Max(14f, H * 0.028f);
        }
        if (Application.platform == RuntimePlatform.WebGLPlayer)
            DrawCentered("ui_display_web_tip", cx, panelY + panelH - 82f, optScale);
        DrawCentered("ui_display_tip", cx, panelY + panelH - 38f, Mathf.Max(2, optScale - 1));

        var ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && ev.button == 0)
        {
            for (int i = 0; i < 3; i++)
            {
                if (displayRects[i].Contains(ev.mousePosition))
                {
                    displayIndex = i;
                    ev.Use();
                    ActivateDisplayOption();
                    return;
                }
            }
        }
    }

    // ------------------------------------------------------------------ cheat options UI
    void DrawCheatsMenu()
    {
        float W = Screen.width, H = Screen.height, cx = W * 0.5f;
        int optScale = Mathf.Clamp(Mathf.FloorToInt(W / 400f), 2, 4);
        bool compact = H < 480f;
        int titleScale = compact ? 2 : Mathf.Clamp(optScale + 1, 3, 5);
        int smallScale = Mathf.Max(2, optScale - 1);
        int rowScale = compact ? 2 : optScale;
        float panelW = Mathf.Min(W * 0.90f, 820f);
        float panelH = H * (compact ? 0.94f : 0.80f);
        float panelY = (H - panelH) * 0.5f;
        GUI.color = new Color(0.05f, 0.07f, 0.11f, 0.72f);
        GUI.DrawTexture(new Rect(0f, 0f, W, H), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.color = new Color(0.08f, 0.10f, 0.16f, 0.96f);
        GUI.DrawTexture(new Rect(cx - panelW * 0.5f, panelY, panelW, panelH), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float y = compact ? H * 0.035f : H * 0.11f;
        Texture2D title = PixelUI.Get("ui_cheat_title");
        DrawCentered("ui_cheat_title", cx, y, titleScale);
        y += (title != null ? title.height * titleScale : 45f) + (compact ? 4f : 10f);
        Texture2D tip = PixelUI.Get("ui_cheat_tip");
        DrawCentered("ui_cheat_tip", cx, y, smallScale);
        y += (tip != null ? tip.height * smallScale : 26f) + (compact ? 8f : 24f);

        string[] labels = { "ui_cheat_kill", "ui_cheat_jumps", "ui_cheat_back" };
        float rowW = Mathf.Min(panelW - 60f, 680f);
        float rowX = cx - rowW * 0.5f;
        float rowH = compact ? 34f : Mathf.Max(40f, H * 0.075f);
        float rowGap = compact ? 4f : 8f;
        float toggleW = 0f;
        Texture2D onTex = PixelUI.Get("ui_cheat_on");
        Texture2D offTex = PixelUI.Get("ui_cheat_off");
        if (onTex != null) toggleW = onTex.width * rowScale;
        for (int i = 0; i < labels.Length; i++)
        {
            Rect rr = new Rect(rowX, y, rowW, rowH);
            cheatRects[i] = rr;
            if (i == cheatIndex)
            {
                GUI.color = new Color(1f, 0.85f, 0.30f, 0.22f);
                GUI.DrawTexture(rr, Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            Texture2D lab = PixelUI.Get(labels[i]);
            if (lab != null)
                GUI.DrawTexture(new Rect(rowX + 18f, y + (rowH - lab.height * rowScale) * 0.5f, lab.width * rowScale, lab.height * rowScale),
                                lab, ScaleMode.StretchToFill, true);
            if (i < labels.Length - 1)
            {
                bool on = i == 0 ? Cheats.KillEnemiesOnStomp : Cheats.InfiniteAirJumps;
                Texture2D tog = on ? onTex : offTex;
                if (tog != null)
                    GUI.DrawTexture(new Rect(rowX + rowW - toggleW - 18f, y + (rowH - tog.height * rowScale) * 0.5f, toggleW, tog.height * rowScale),
                                    tog, ScaleMode.StretchToFill, true);
            }
            y += rowH + rowGap;
        }

        var ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && ev.button == 0)
        {
            for (int i = 0; i < labels.Length; i++)
            {
                if (cheatRects[i].Contains(ev.mousePosition))
                {
                    cheatIndex = i;
                    ev.Use();
                    ActivateCheatRow();
                    return;
                }
            }
        }
    }

    // ------------------------------------------------------------------ custom map import UI
    void DrawCustomImport()
    {
        float W = Screen.width, H = Screen.height, cx = W * 0.5f;
        int optScale = Mathf.Clamp(Mathf.FloorToInt(W / 400f), 2, 4);
        int titleScale = Mathf.Clamp(optScale + 1, 3, 5);
        float panelW = Mathf.Min(W * 0.92f, 980f);
        float panelX = cx - panelW * 0.5f;

        GUI.color = new Color(0.05f, 0.07f, 0.11f, 0.82f);
        GUI.DrawTexture(new Rect(0f, 0f, W, H), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float y = H * 0.055f;
        Texture2D tt = PixelUI.Get("ui_custom_title");
        DrawCentered("ui_custom_title", cx, y, titleScale);
        y += (tt != null ? tt.height * titleScale : 60f) + Mathf.Max(8f, H * 0.018f);
        Texture2D tip = PixelUI.Get("ui_custom_tip");
        DrawCentered("ui_custom_tip", cx, y, Mathf.Max(2, optScale - 1));
        y += (tip != null ? tip.height * Mathf.Max(2, optScale - 1) : 26f) + 1f;
        Texture2D help = PixelUI.Get("ui_custom_help");
        DrawCentered("ui_custom_help", cx, y, Mathf.Max(2, optScale - 1));
        y += (help != null ? help.height * Mathf.Max(2, optScale - 1) : 26f) + 1f;
        Texture2D help2 = PixelUI.Get("ui_custom_help2");
        DrawCentered("ui_custom_help2", cx, y, Mathf.Max(2, optScale - 1));
        y += (help2 != null ? help2.height * Mathf.Max(2, optScale - 1) : 26f) + Mathf.Max(8f, H * 0.02f);

        float textH = Mathf.Max(140f, H * 0.43f);
        Rect area = new Rect(panelX + 36f, y, panelW - 72f, textH);
        GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.95f);
        GUI.DrawTexture(area, Texture2D.whiteTexture);
        GUI.color = Color.white;

        GUIStyle style = new GUIStyle(GUI.skin.textArea);
        style.fontSize = Mathf.Clamp(Mathf.RoundToInt(H * 0.028f), 13, 24);
        style.normal.textColor = new Color(0.92f, 0.97f, 0.96f, 1f);
        style.focused.textColor = new Color(1f, 0.95f, 0.75f, 1f);
        style.wordWrap = false;
        style.padding = new RectOffset(12, 12, 10, 10);
        customText = GUI.TextArea(new Rect(area.x + 4f, area.y + 4f, area.width - 8f, area.height - 8f), customText, style);
        y += textH + Mathf.Max(6f, H * 0.012f);

        if (!string.IsNullOrEmpty(customError))
            DrawCentered(customError, cx, y, Mathf.Max(2, optScale - 1));
        else if (!string.IsNullOrEmpty(customStatus))
            DrawCentered(customStatus, cx, y, Mathf.Max(2, optScale - 1));
        y += 30f;

        float btnScale = Mathf.Max(2f, optScale - 1f);
        string[] names = { "ui_custom_start", "ui_custom_copy", "ui_custom_clear", "ui_custom_back" };
        float totalW = 0f;
        float gap = Mathf.Max(18f, W * 0.018f);
        float[] widths = new float[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            Texture2D tex = PixelUI.Get(names[i]);
            widths[i] = tex != null ? tex.width * btnScale : 60f;
            totalW += widths[i];
        }
        totalW += gap * (names.Length - 1);
        float bx = cx - totalW * 0.5f;
        float by = Mathf.Min(y + 4f, H - 58f);
        Rect[] rects = { customStartRect, customCopyRect, customClearRect, customBackRect };
        for (int i = 0; i < names.Length; i++)
        {
            Texture2D tex = PixelUI.Get(names[i]);
            if (tex != null)
                GUI.DrawTexture(new Rect(bx, by, widths[i], tex.height * btnScale), tex, ScaleMode.StretchToFill, true);
            rects[i] = new Rect(bx - 10f, by - 8f, widths[i] + 20f, (tex != null ? tex.height * btnScale : 30f) + 16f);
            bx += widths[i] + gap;
        }
        customStartRect = rects[0];
        customCopyRect = rects[1];
        customClearRect = rects[2];
        customBackRect = rects[3];

        var ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && ev.button == 0)
        {
            if (customStartRect.Contains(ev.mousePosition)) { ev.Use(); StartCustomFromText(); return; }
            if (customCopyRect.Contains(ev.mousePosition)) { ev.Use(); CopyCustomMapText(); return; }
            if (customClearRect.Contains(ev.mousePosition)) { ev.Use(); customText = ""; customError = null; customStatus = null; return; }
            if (customBackRect.Contains(ev.mousePosition)) { ev.Use(); EnterMenu(); return; }
        }
    }

    // ------------------------------------------------------------------ online lobby UI
    static float DrawRoomCodeSlots(string code, float centerX, float y, float scale)
    {
        Texture2D refTex = PixelUI.Get("ui_key_A");
        float glyphH = refTex != null ? refTex.height * scale : 30f;
        float slotW = (refTex != null ? refTex.width * scale : 24f) + 20f;
        float slotH = glyphH + 18f;
        float gap = 10f;
        float total = slotW * 4f + gap * 3f;
        float x = centerX - total * 0.5f;
        for (int i = 0; i < 4; i++)
        {
            GUI.color = new Color(0.02f, 0.03f, 0.05f, 0.95f);
            GUI.DrawTexture(new Rect(x, y, slotW, slotH), Texture2D.whiteTexture);
            GUI.color = new Color(1f, 0.85f, 0.30f, 0.35f);
            GUI.DrawTexture(new Rect(x, y, slotW, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x, y + slotH - 2f, slotW, 2f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x, y, 2f, slotH), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x + slotW - 2f, y, 2f, slotH), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (i < code.Length)
            {
                char ch = code[i];
                Texture2D tex = PixelUI.Get(char.IsDigit(ch) ? "ui_key_Alpha" + ch : "ui_key_" + ch);
                if (tex != null)
                    GUI.DrawTexture(new Rect(x + (slotW - tex.width * scale) * 0.5f, y + 9f, tex.width * scale, tex.height * scale), tex, ScaleMode.StretchToFill, true);
            }
            else
            {
                GUI.color = new Color(0.55f, 0.55f, 0.62f, 0.8f);
                GUI.DrawTexture(new Rect(x + slotW * 0.28f, y + slotH * 0.66f, slotW * 0.44f, 3f), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            x += slotW + gap;
        }
        return slotH;
    }

    static float DrawRoomCodeRow(string code, float centerX, float y, float scale)
    {
        if (string.IsNullOrEmpty(code)) return 0f;
        float gap = 6f * scale;
        float total = 0f;
        float h = 0f;
        for (int i = 0; i < code.Length; i++)
        {
            string nm = char.IsDigit(code[i]) ? "ui_key_Alpha" + code[i] : "ui_key_" + code[i];
            Texture2D t = PixelUI.Get(nm);
            if (t == null) continue;
            total += t.width * scale;
            h = Mathf.Max(h, t.height * scale);
        }
        total += gap * Mathf.Max(0, code.Length - 1);
        float x = centerX - total * 0.5f;
        for (int i = 0; i < code.Length; i++)
        {
            string nm = char.IsDigit(code[i]) ? "ui_key_Alpha" + code[i] : "ui_key_" + code[i];
            Texture2D t = PixelUI.Get(nm);
            if (t == null) continue;
            GUI.DrawTexture(new Rect(x, y, t.width * scale, t.height * scale), t, ScaleMode.StretchToFill, true);
            x += t.width * scale + gap;
        }
        return h;
    }

    void DrawOnlineLobby()
    {
        float W = Screen.width, H = Screen.height, cx = W * 0.5f;
        int optScale = Mathf.Clamp(Mathf.FloorToInt(W / 400f), 2, 4);
        bool compactJoin = onlineJoining && H < 560f;
        bool tightJoin = onlineJoining && H < 430f;
        int titleScale = compactJoin ? 2 : Mathf.Clamp(optScale + 1, 3, 5);
        int smallScale = Mathf.Max(2, optScale - 1);

        float panelW = Mathf.Min(W * 0.88f, 820f);
        float panelH = H * (onlineJoining ? 0.94f : 0.84f);
        float panelY = (H - panelH) * 0.5f;
        GUI.color = new Color(0.05f, 0.07f, 0.11f, 0.78f);
        GUI.DrawTexture(new Rect(0f, 0f, W, H), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.color = new Color(0.08f, 0.10f, 0.16f, 0.96f);
        GUI.DrawTexture(new Rect(cx - panelW * 0.5f, panelY, panelW, panelH), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float y = compactJoin ? H * 0.035f : (onlineJoining ? H * 0.06f : H * 0.10f);
        Texture2D title = PixelUI.Get("ui_online_title");
        DrawCentered("ui_online_title", cx, y, titleScale);
        y += title != null ? title.height * titleScale : 60f;
        if (onlineJoining)
        {
            // 输入房间号时省略顶部长提示，把纵向空间留给屏幕键盘。
            y += compactJoin ? Mathf.Max(6f, H * 0.012f) : Mathf.Max(10f, H * 0.02f);
        }
        else
        {
            y += Mathf.Max(8f, H * 0.018f);
            Texture2D topTip = PixelUI.Get("ui_online_tip");
            DrawCentered("ui_online_tip", cx, y, 2f);
            y += (topTip != null ? topTip.height * 2f : 26f) + Mathf.Max(24f, H * 0.06f);
        }

        // 已连接：显示房间号 / 状态
        if (online != null && online.IsActive)
        {
            DrawCentered("ui_online_code_label", cx, y, smallScale);
            float labelH = PixelUI.Get("ui_online_code_label") != null ? PixelUI.Get("ui_online_code_label").height * smallScale : 26f;
            y += labelH + Mathf.Max(8f, H * 0.016f);
            float codeH = DrawRoomCodeRow(onlineCode, cx, y, Mathf.Clamp(Mathf.FloorToInt(W / 260f), 3, 6));
            y += codeH + Mathf.Max(20f, H * 0.045f);

            string st;
            if (online.Failed || online.ConnectionLost) st = "ui_online_failed";
            else if (!online.BrokerReady && !online.P2PReady) st = "ui_online_connecting";
            else if (online.Role == OnlineRole.Host) st = online.PeerReady ? "ui_online_ready" : "ui_online_wait";
            else st = "ui_online_wait_host";
            DrawCentered(st, cx, y, smallScale);
            DrawCentered("ui_online_tip", cx, H - 58f, 2f);
            return;
        }

        // 输入房间号
        if (onlineJoining)
        {
            if (!tightJoin)
            {
                DrawCentered("ui_online_join_label", cx, y, smallScale);
                Texture2D jt = PixelUI.Get("ui_online_join_label");
                y += (jt != null ? jt.height * smallScale : 26f) + Mathf.Max(10f, H * 0.02f);
            }

            int slotScale = Mathf.Clamp(Mathf.FloorToInt(H / 150f), 2, Mathf.Clamp(Mathf.FloorToInt(W / 220f), 3, 6));
            float slotH = DrawRoomCodeSlots(onlineCode, cx, y, slotScale);
            y += slotH + Mathf.Max(6f, H * 0.012f);
            DrawCentered("ui_online_input_tip", cx, y, smallScale);
            Texture2D it = PixelUI.Get("ui_online_input_tip");
            y += (it != null ? it.height * smallScale : 26f) + Mathf.Max(8f, H * 0.018f);

            // 屏幕键盘：32 个合法房间号字符，8 列 × 4 行；手机和电脑都可以直接点。
            const int cols = 8;
            string keys = OnlineSession.CodeAlphabet;
            float keyGap = Mathf.Max(3f, W * 0.006f);
            float keypadW = Mathf.Min(panelW - 72f, 720f);
            float keyW = (keypadW - keyGap * (cols - 1)) / cols;
            float bottomLimit = H - Mathf.Max(12f, H * 0.04f);
            float footerReserve = Mathf.Max(36f, H * 0.075f);
            float keypadAreaBottom = bottomLimit - footerReserve;
            float availH = Mathf.Max(40f, keypadAreaBottom - y - 6f);
            float keyH = Mathf.Clamp((availH - keyGap * 3f) / 4f, 22f, 58f);
            float gridX = cx - keypadW * 0.5f;
            for (int i = 0; i < keys.Length && i < onlineKeyRects.Length; i++)
            {
                int row = i / cols, col = i % cols;
                Rect r = new Rect(gridX + col * (keyW + keyGap), y + row * (keyH + keyGap), keyW, keyH);
                onlineKeyRects[i] = r;
                bool full = onlineCode.Length >= 4;
                GUI.color = full ? new Color(0.16f, 0.18f, 0.25f, 0.55f) : new Color(0.10f, 0.15f, 0.24f, 0.98f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = full ? new Color(1f, 0.85f, 0.30f, 0.2f) : new Color(1f, 0.85f, 0.30f, 0.55f);
                GUI.DrawTexture(new Rect(r.x, r.y, r.width, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x, r.y + r.height - 2f, r.width, 2f), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x, r.y, 2f, r.height), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x + r.width - 2f, r.y, 2f, r.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                char ch = keys[i];
                Texture2D glyph = PixelUI.Get(char.IsDigit(ch) ? "ui_key_Alpha" + ch : "ui_key_" + ch);
                if (glyph != null)
                {
                    float gs = Mathf.Min((keyW - 10f) / glyph.width, (keyH - 8f) / glyph.height);
                    float gw = glyph.width * gs, gh = glyph.height * gs;
                    GUI.color = new Color(1f, 1f, 1f, full ? 0.45f : 1f);
                    GUI.DrawTexture(new Rect(r.x + (keyW - gw) * 0.5f, r.y + (keyH - gh) * 0.5f, gw, gh), glyph, ScaleMode.StretchToFill, true);
                    GUI.color = Color.white;
                }
            }
            float afterGrid = y + keyH * 4f + keyGap * 3f + Mathf.Max(6f, H * 0.012f);
            float bs = Mathf.Max(2f, optScale - 1f);
            Texture2D bt = PixelUI.Get("ui_online_backspace");
            Texture2D ct = PixelUI.Get("ui_online_connect");
            Texture2D xt = PixelUI.Get("ui_online_cancel");
            float bw = bt != null ? bt.width * bs : 80f;
            float cw = ct != null ? ct.width * bs : 60f;
            float xw = xt != null ? xt.width * bs : 40f;
            float gap = Mathf.Max(22f, W * 0.022f);
            float totalW = bw + cw + xw + gap * 2f;
            float actionY = Mathf.Min(afterGrid, bottomLimit - 34f);
            float bx = cx - totalW * 0.5f;
            if (bt != null)
                GUI.DrawTexture(new Rect(bx, actionY, bw, bt.height * bs), bt, ScaleMode.StretchToFill, true);
            onlineBackspaceRect = new Rect(bx - 14f, actionY - 8f, bw + 28f, 50f);
            bx += bw + gap;
            GUI.color = new Color(1f, 1f, 1f, onlineCode.Length == 4 ? 1f : 0.35f);
            if (ct != null)
                GUI.DrawTexture(new Rect(bx, actionY, cw, ct.height * bs), ct, ScaleMode.StretchToFill, true);
            GUI.color = Color.white;
            onlineConnectRect = new Rect(bx - 14f, actionY - 8f, cw + 28f, 50f);
            bx += cw + gap;
            if (xt != null)
                GUI.DrawTexture(new Rect(bx, actionY, xw, xt.height * bs), xt, ScaleMode.StretchToFill, true);
            onlineCancelRect = new Rect(bx - 14f, actionY - 8f, xw + 28f, 50f);

            var ev = Event.current;
            if (ev != null && ev.type == EventType.MouseDown && ev.button == 0)
            {
                for (int i = 0; i < keys.Length && i < onlineKeyRects.Length; i++)
                {
                    if (!onlineKeyRects[i].Contains(ev.mousePosition)) continue;
                    if (onlineCode.Length < 4)
                    {
                        string next = OnlineSession.NormalizeRoomCode(onlineCode + keys[i]);
                        if (next.Length > onlineCode.Length) onlineCode = next;
                    }
                    ev.Use();
                    return;
                }
                if (onlineBackspaceRect.Contains(ev.mousePosition))
                {
                    if (onlineCode.Length > 0) onlineCode = onlineCode.Substring(0, onlineCode.Length - 1);
                    ev.Use();
                    return;
                }
                if (onlineConnectRect.Contains(ev.mousePosition) && onlineCode.Length == 4)
                {
                    ev.Use();
                    onlineJoining = false;
                    onlineStarted = false;
                    peerRoomCode = onlineCode;
                    online.JoinRoom(onlineCode);
                    return;
                }
                if (onlineCancelRect.Contains(ev.mousePosition)) { ev.Use(); onlineJoining = false; onlineCode = ""; return; }
            }
            return;
        }

        // 选择：创建 / 加入 / 返回
        string[] names = { "ui_online_host", "ui_online_join", "ui_online_back" };
        for (int i = 0; i < names.Length; i++)
        {
            Texture2D tex = PixelUI.Get(names[i] + (i == onlineIndex ? "_sel" : ""));
            if (tex == null) continue;
            float w = tex.width * optScale, h = tex.height * optScale;
            float x = cx - w * 0.5f;
            GUI.DrawTexture(new Rect(x, y, w, h), tex, ScaleMode.StretchToFill, true);
            onlineRowRects[i] = new Rect(x - 28f, y - 6f, w + 56f, h + 12f);
            y += h + Mathf.Max(14f, H * 0.028f);
        }

        var click = Event.current;
        if (click != null && click.type == EventType.MouseDown && click.button == 0)
        {
            for (int i = 0; i < names.Length; i++)
            {
                if (onlineRowRects[i].Contains(click.mousePosition))
                {
                    onlineIndex = i;
                    click.Use();
                    ActivateOnlineOption();
                    return;
                }
            }
        }
    }
}
