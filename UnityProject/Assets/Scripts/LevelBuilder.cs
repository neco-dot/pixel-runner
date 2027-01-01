using UnityEngine;

public static class LevelBuilder
{
    // 地图是自上而下存储的（rows[0] 为最高 y），这里统一用世界坐标 (x, y)，y=0 在最底。
    static char GetChar(string[] map, int x, int y)
    {
        int row = map.Length - 1 - y;
        if (row < 0 || row >= map.Length) return LevelData.Empty;
        string line = map[row];
        if (x < 0 || x >= line.Length) return LevelData.Empty;
        return line[x];
    }

    public static void Build(string[] map, Transform parent)
    {
        int height = map.Length;
        int width = 0;
        foreach (string r in map) if (r.Length > width) width = r.Length;

        // 1) 地面与平台：按行合并连续段（用 Tiled 精灵 + 单个碰撞体，避免接缝卡脚）
        for (int y = 0; y < height; y++)
        {
            int x = 0;
            while (x < width)
            {
                char c = GetChar(map, x, y);
                if (c == LevelData.Ground || c == LevelData.Platform)
                {
                    int x0 = x;
                    while (x < width && GetChar(map, x, y) == c) x++;
                    BuildRun(c, x0, y, x - x0, parent);
                }
                else x++;
            }
        }

        // 2) 尖刺 / 金币 / 终点旗（单个对象）
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                char c = GetChar(map, x, y);
                if (c == LevelData.Spike) BuildSpike(x, y, parent);
                else if (c == LevelData.Coin) BuildCoin(x, y, parent);
                else if (c == LevelData.Flag) BuildGoal(x, y, parent);
                else if (c == LevelData.Turret) BuildTurret(x, y, parent);
                else if (c == LevelData.Lava) BuildLava(x, y, parent);
                else if (c == LevelData.Enemy) BuildEnemy(x, y, parent);
                else if (c == LevelData.Checkpoint) BuildCheckpoint(x, y, parent);
                else if (c == LevelData.Trampoline) BuildTrampoline(x, y, parent);
            }
        }

        // 3) 纯装饰（无碰撞）：松树 / 草丛 / 蘑菇 / 仙人掌
        BuildDecorations(map, width, parent);

        // 4) 地图左右边界墙（可见墙柱 + 实体碰撞，防止走出地图）
        BuildBoundaries(width, parent);
    }

    static void BuildRun(char c, int x0, int y, int run, Transform parent)
    {
        bool platform = (c == LevelData.Platform);
        var go = new GameObject(platform ? "Platform" : "Ground");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x0 + run * 0.5f, y + 0.5f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = platform ? PixelArt.tile_platform : PixelArt.tile_ground;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(run, 1f);
        sr.sortingOrder = 0;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(run, 1f);
        col.offset = Vector2.zero;
        col.sharedMaterial = PhysicsMaterials.NoFriction;

        if (platform)
        {
            var eff = go.AddComponent<PlatformEffector2D>();
            eff.useOneWay = true;
        }
    }

    static void BuildSpike(int x, int y, Transform parent)
    {
        var go = new GameObject("Spike");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.spike;
        sr.sortingOrder = 1;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        // 尖刺图形只占格子下半部分，碰撞框也收紧到尖刺下部（略小于图形，擦边可过）
        col.size = new Vector2(0.72f, 0.58f);
        col.offset = new Vector2(0f, -0.20f);

        go.AddComponent<Hazard>();
    }

    static void BuildCoin(int x, int y, Transform parent)
    {
        var go = new GameObject("Coin");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.coin0;
        sr.sortingOrder = 1;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.9f, 0.9f);

        go.AddComponent<Collectible>();
    }

    static void BuildTurret(int x, int y, Transform parent)
    {
        var go = new GameObject("Turret");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.turret_0;
        sr.sortingOrder = 2;

        // 按要求：炮台本体不参与碰撞/伤害，只有子弹有威胁；锁定标记由 GameManager 统一显示
        go.AddComponent<Turret>();
    }

    static void BuildCheckpoint(int x, int y, Transform parent)
    {
        var go = new GameObject("Checkpoint");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x + 0.5f, y, 0f);   // sprite pivot 在底部，站在地面顶

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.checkpoint_off;
        sr.sortingOrder = 1;

        var cp = go.AddComponent<Checkpoint>();
        cp.Column = x;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.75f, 1.2f);
        col.offset = new Vector2(0f, 0.6f);
    }

    static void BuildTrampoline(int x, int y, Transform parent)
    {
        var go = new GameObject("Trampoline");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.trampoline;
        sr.sortingOrder = 1;

        // 只有弹垫上部是触发区；从上方落下时由 PlayerController 触发弹起。
        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.0f, 0.45f);
        col.offset = new Vector2(0f, 0.23f);

        go.AddComponent<Trampoline>();
    }

    static void BuildLava(int x, int y, Transform parent)
    {
        var go = new GameObject("Lava");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.lava_0;
        sr.sortingOrder = 1;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.95f, 0.75f);
        col.offset = new Vector2(0f, -0.08f);

        go.AddComponent<Hazard>();
        go.AddComponent<LavaTile>();
    }

    static void BuildEnemy(int x, int y, Transform parent)
    {
        var go = new GameObject("PatrolEnemy");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.enemy_0;
        sr.sortingOrder = 2;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.72f, 0.80f);
        col.offset = new Vector2(0f, -0.06f);

        go.AddComponent<Hazard>();
        go.AddComponent<PatrolEnemy>();
    }

    static void BuildDecorations(string[] map, int width, Transform parent)
    {
        int kind = 0;
        for (int x = 7; x < width - 1; x += 6)
        {
            if (GetChar(map, x, 2) != LevelData.Empty) continue;
            if (GetChar(map, x, 3) != LevelData.Empty) continue;
            if (GetChar(map, x, 1) != LevelData.Ground) continue;
            if (GetChar(map, x - 1, 2) == LevelData.Spike || GetChar(map, x + 1, 2) == LevelData.Spike) continue;

            Sprite spr;
            float scale;
            int k = kind++ % 4;
            if (k == 0) { spr = PixelArt.tree; scale = 1.0f; }
            else if (k == 1) { spr = PixelArt.grass; scale = 0.9f; }
            else if (k == 2) { spr = PixelArt.mushroom; scale = 0.9f; }
            else { spr = PixelArt.cactus; scale = 0.9f; }
            if (spr == null) continue;

            var go = new GameObject("Decor");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x + 0.5f, 2f + 0.5f * scale, 0f);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.sortingOrder = -5;
            sr.flipX = (x % 2 == 0);
        }
    }

    static void BuildBoundaries(int width, Transform parent)
    {
        const float wallHeight = 11f;   // 从 y=-1 到 y=10，高过屏幕顶部
        const float wallCenterY = 4.5f;
        CreateBoundary("BoundaryLeft", new Vector3(-0.5f, wallCenterY, 0f), wallHeight, parent);
        CreateBoundary("BoundaryRight", new Vector3(width + 0.5f, wallCenterY, 0f), wallHeight, parent);
    }

    static void CreateBoundary(string name, Vector3 position, float wallHeight, Transform parent)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = position;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.tile_ground;
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(1f, wallHeight);
        sr.sortingOrder = 0;

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1f, wallHeight);
        col.offset = Vector2.zero;
        col.sharedMaterial = PhysicsMaterials.NoFriction;
    }

    static void BuildGoal(int x, int y, Transform parent)
    {
        var go = new GameObject("Goal");
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x + 0.5f, y + 0.5f, 0f);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = PixelArt.door;   // 18x18 木门，pivot 居中
        sr.sortingOrder = 1;

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.8f, 0.95f);
        col.offset = Vector2.zero;

        go.AddComponent<GoalTrigger>();
        go.AddComponent<GoalDoor>();
    }
}
