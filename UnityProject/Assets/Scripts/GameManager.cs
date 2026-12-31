using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public int LevelIndex { get; private set; }
    public int Coins { get; private set; }
    public int TotalCoins { get; private set; }
    public float KillY { get { return -5f; } }
    public PlayerController Player { get { return player; } }

    PlayerController player;
    CameraFollow cameraFollow;
    GameObject levelRoot;
    Camera cam;
    SpriteRenderer backgroundRenderer;
    Sprite generatedBg;
    int lastBackgroundLevel = -1;

    enum State { Playing, Dead, Won }
    State state = State.Playing;
    float timer;
    bool gameComplete;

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
        LoadLevel(0);
    }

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
        cam.transform.position = new Vector3(0f, 3.5f, -10f);
        if (camGo.GetComponent<AudioListener>() == null)
            camGo.AddComponent<AudioListener>();
        cameraFollow = camGo.GetComponent<CameraFollow>();
        if (cameraFollow == null) cameraFollow = camGo.AddComponent<CameraFollow>();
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

        // 每关首次进入时随机生成一张天空底图（重试本关保持同一张）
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

        if (theme == 0)
        {
            cam.backgroundColor = new Color(223f / 255f, 246f / 255f, 245f / 255f, 1f);
        }
        else if (theme == 1)
        {
            cam.backgroundColor = new Color(127f / 255f, 240f / 255f, 165f / 255f, 1f);
        }
        else
        {
            cam.backgroundColor = new Color(251f / 255f, 201f / 255f, 123f / 255f, 1f);
        }
    }

    void LoadLevel(int index)
    {
        LevelIndex = index;
        Coins = 0;
        state = State.Playing;
        timer = 0f;
        gameComplete = false;

        if (levelRoot != null) Destroy(levelRoot);
        levelRoot = new GameObject("Level");

        string[] map = LevelData.Levels[index];
        LevelBuilder.Build(map, levelRoot.transform);

        TotalCoins = 0;
        foreach (string row in map)
            foreach (char c in row)
                if (c == LevelData.Coin) TotalCoins++;

        ApplyTheme(index);
        SpawnPlayer();
        cameraFollow.target = player.transform;
        cameraFollow.transform.position = new Vector3(player.transform.position.x, 3.5f, -10f);
    }

    void SpawnPlayer()
    {
        if (player != null) Destroy(player.gameObject);

        var go = new GameObject("Player");
        go.transform.position = new Vector3(2f, 2f, 0f);   // 脚底站在地面顶（y=2）
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.player_idle;
        sr.sortingOrder = 5;
        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.6f, 1.05f);
        col.offset = new Vector2(0f, 0.525f);
        col.sharedMaterial = PhysicsMaterials.NoFriction;
        go.AddComponent<Rigidbody2D>();
        player = go.AddComponent<PlayerController>();
    }

    public void OnPlayerDeath()
    {
        if (state != State.Playing) return;
        player.Kill();
        state = State.Dead;
        timer = 1.0f;
    }

    public void OnCoinCollected(GameObject coin)
    {
        Coins++;
        Destroy(coin);
    }

    public void OnReachGoal()
    {
        if (state != State.Playing) return;
        state = State.Won;
        timer = 1.6f;
        player.StopForWin();
        var door = Object.FindObjectOfType<GoalDoor>();
        if (door != null) door.Open();
        if (LevelIndex + 1 >= LevelData.LevelCount) gameComplete = true;
    }

    void Update()
    {
        if (state == State.Dead)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) LoadLevel(LevelIndex);
        }
        else if (state == State.Won)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f)
            {
                if (gameComplete) return; // 全部通关，停留在胜利画面
                LoadLevel(LevelIndex + 1);
            }
        }
    }

    void OnGUI()
    {
        const float hudScale = 2f;
        DrawHud("ui_hud_level_" + LevelIndex, 16f, 14f, hudScale);
        DrawHud("ui_hud_coins_" + LevelIndex + "_" + Mathf.Min(Coins, TotalCoins), 16f, 48f, hudScale);
        DrawHud(TouchControls.Enabled ? "ui_hud_controls_touch" : "ui_hud_controls", 16f, 82f, hudScale);

        if (state == State.Dead)
            DrawOverlay("ui_overlay_fail");
        else if (state == State.Won)
            DrawOverlay(gameComplete ? "ui_overlay_complete" : "ui_overlay_clear");

        TouchControls.DrawOnGUI();
    }

    void DrawHud(string name, float x, float y, float scale)
    {
        Texture2D tex = PixelUI.Get(name);
        if (tex == null) return;
        GUI.DrawTexture(new Rect(x, y, tex.width * scale, tex.height * scale), tex, ScaleMode.StretchToFill, true);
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
}
