using UnityEngine;

public enum GameMode { Single, TwoPlayer }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public GameMode Mode { get { return mode; } }
    public int LevelIndex { get; private set; }
    public int TotalCoins { get; private set; }
    public float KillY { get { return -5f; } }
    public PlayerController[] Players { get; private set; } = new PlayerController[2];
    public PlayerController Player { get { return players[0]; } }

    PlayerController[] players = new PlayerController[2];
    CameraFollow cameraFollow;
    CameraFollow cameraFollowP2;
    Camera cam;
    Camera camP2;
    GameObject levelRoot;
    SpriteRenderer backgroundRenderer;
    Sprite generatedBg;
    int lastBackgroundLevel = -1;

    enum State { Menu, KeyMenu, Playing, Dead, RoundWon, Complete }
    State state = State.Menu;
    GameMode mode = GameMode.Single;

    int[] coins = new int[2];
    int[] roundWins = new int[2];
    float[] respawnTimers = new float[2];
    int roundWinner = -1;
    float timer;
    float completeCooldown;

    int menuIndex = 0;
    int keyMenuIndex = 0;
    bool capturingKey = false;

    readonly Rect[] menuRects = new Rect[3];
    readonly Rect[] keyRects = new Rect[6];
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
        SetupCamera();
        SetupBackground();
        EnterMenu();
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
        if (levelRoot != null) Destroy(levelRoot);
        levelRoot = null;
        DestroyPlayers();
        mode = GameMode.Single;
        state = State.Menu;
        menuIndex = 0;
        capturingKey = false;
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
        coins[0] = coins[1] = 0;
        roundWinner = -1;
        respawnTimers[0] = respawnTimers[1] = 0f;
        capturingKey = false;
        state = State.Playing;

        if (levelRoot != null) Destroy(levelRoot);
        levelRoot = new GameObject("Level");
        string[] map = LevelData.Levels[index];
        LevelBuilder.Build(map, levelRoot.transform);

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
        ApplyTheme(index);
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
        p.Kill();
        if (mode == GameMode.Single)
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

    public void OnReachGoal(int index)
    {
        if (state != State.Playing || index < 0 || index > 1) return;
        roundWinner = index;
        var door = Object.FindObjectOfType<GoalDoor>();
        if (door != null) door.Open();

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
        if (state == State.Menu) { HandleMenuInput(); return; }
        if (state == State.KeyMenu) { HandleKeyMenuInput(); return; }

        if (state == State.Playing)
        {
            if (mode == GameMode.TwoPlayer)
            {
                for (int i = 0; i < 2; i++)
                {
                    if (players[i] != null && players[i].Dead)
                    {
                        respawnTimers[i] -= Time.deltaTime;
                        if (respawnTimers[i] <= 0f)
                        {
                            players[i].RespawnAt(new Vector3(i == 0 ? 2f : 2.6f, 2f, 0f));
                            respawnTimers[i] = 0f;
                        }
                    }
                }
            }
        }
        else if (state == State.Dead)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) LoadLevel(LevelIndex);
        }
        else if (state == State.RoundWon)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) LoadLevel(LevelIndex + 1);
        }
        else if (state == State.Complete)
        {
            if (completeCooldown > 0f) completeCooldown -= Time.deltaTime;
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                     Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))
                EnterMenu();
        }
    }

    void HandleMenuInput()
    {
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
            menuIndex = (menuIndex + 2) % 3;
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
            menuIndex = (menuIndex + 1) % 3;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            ActivateMenuOption();
    }

    void ActivateMenuOption()
    {
        if (menuIndex == 0) StartGame(GameMode.Single);
        else if (menuIndex == 1) StartGame(GameMode.TwoPlayer);
        else { state = State.KeyMenu; keyMenuIndex = 0; capturingKey = false; }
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

        if (mode == GameMode.TwoPlayer) DrawTwoPlayerHud();
        else DrawSingleHud();

        if (state == State.Dead)
            DrawOverlay("ui_overlay_fail");
        else if (state == State.RoundWon)
            DrawOverlay(mode == GameMode.TwoPlayer ? (roundWinner == 0 ? "ui_overlay_p1_win" : "ui_overlay_p2_win") : "ui_overlay_clear");
        else if (state == State.Complete)
        {
            if (mode == GameMode.TwoPlayer)
            {
                string nm = roundWins[0] > roundWins[1] ? "ui_overlay_champion_p1" :
                            roundWins[1] > roundWins[0] ? "ui_overlay_champion_p2" : "ui_overlay_draw";
                DrawOverlay(nm);
            }
            else DrawOverlay("ui_overlay_complete");
            DrawCentered("ui_overlay_return_tip", Screen.width * 0.5f, Screen.height * 0.64f, 2f);
        }
        TouchControls.DrawOnGUI();
    }

    void DrawSingleHud()
    {
        DrawTex("ui_hud_level_" + LevelIndex, 16f, 14f, 2f);
        DrawTex("ui_hud_coins_" + LevelIndex + "_" + Mathf.Min(coins[0], TotalCoins), 16f, 48f, 2f);
        if (TouchControls.Enabled) DrawTex("ui_hud_controls_touch", 16f, 82f, 2f);
        else DrawControlsHint(16f, 82f, 0);
    }

    void DrawTwoPlayerHud()
    {
        // 关卡标题放顶部正中，两边的玩家金币/键位提示各自靠本半屏左上角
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
        int titleScale = Mathf.Clamp(optScale + 1, 3, 5);

        float panelW = Mathf.Min(W * 0.84f, 760f);
        float panelH = H * 0.78f;
        float panelY = (H - panelH) * 0.5f;

        GUI.color = new Color(0.05f, 0.07f, 0.11f, 0.58f);
        GUI.DrawTexture(new Rect(cx - panelW * 0.5f, panelY, panelW, panelH), Texture2D.whiteTexture);
        GUI.color = Color.white;

        float y = H * 0.12f;
        Texture2D tt = PixelUI.Get("ui_menu_title");
        DrawCentered("ui_menu_title", cx, y, titleScale);
        y += (tt != null ? tt.height * titleScale : 52f) + 12f;
        Texture2D st = PixelUI.Get("ui_menu_sub");
        DrawCentered("ui_menu_sub", cx, y, optScale);
        y += (st != null ? st.height * optScale : 26f) + Mathf.Max(22f, H * 0.045f);

        string[] baseNames = { "ui_menu_1p", "ui_menu_2p", "ui_menu_keys" };
        for (int i = 0; i < 3; i++)
        {
            string nm = baseNames[i] + (i == menuIndex ? "_sel" : "");
            Texture2D tex = PixelUI.Get(nm);
            if (tex == null) continue;
            float w = tex.width * optScale, h = tex.height * optScale;
            float x = cx - w * 0.5f;
            GUI.DrawTexture(new Rect(x, y, w, h), tex, ScaleMode.StretchToFill, true);
            menuRects[i] = new Rect(x - 24f, y - 6f, w + 48f, h + 12f);
            y += h + 12f;
        }
        DrawCentered("ui_menu_tip", cx, panelY + panelH - 42f, Mathf.Max(2, optScale - 1));

        var ev = Event.current;
        if (ev != null && ev.type == EventType.MouseDown && ev.button == 0)
        {
            for (int i = 0; i < 3; i++)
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
}
