// 由 apply-asset-pack.py 自动生成。素材：Kenney CC0（New Platformer Pack 1.1 / Pixel Platformer 1.2）
// 资源以 .bytes 形式放在 Resources/Art，运行时用 Texture2D.LoadImage 读取，保证像素清晰（Point 过滤、无压缩）。
using UnityEngine;

public static class PixelArt
{
    static Sprite _player_idle;
    static Sprite _player_walk_a;
    static Sprite _player_walk_b;
    static Sprite _player_jump;
    static Sprite _player_hit;
    static Sprite _coin0;
    static Sprite _coin1;
    static Sprite _spike;
    static Sprite _turret_0;
    static Sprite _turret_1;
    static Sprite _enemy_0;
    static Sprite _enemy_1;
    static Sprite _door;
    static Sprite _door_half;
    static Sprite _door_open;
    static Sprite _tree;
    static Sprite _grass;
    static Sprite _mushroom;
    static Sprite _cactus;
    static Sprite _sword;
    static Sprite _tile_ground;
    static Sprite _tile_platform;
    static Sprite _projectile;
    static Sprite _lava_0;
    static Sprite _lava_1;
    static Sprite _lava_2;
    static Sprite _lava_3;
    static Sprite _checkpoint_off;
    static Sprite _checkpoint_on;
    static Sprite _marker_lock;
    static Sprite _trampoline;
    static Sprite _sky_day_base_0;
    static Sprite _sky_day_base_1;
    static Sprite _sky_day_base_2;
    static Sprite _sky_day_base_3;
    static Sprite _sky_day_deco_0;
    static Sprite _sky_day_deco_1;
    static Sprite _sky_day_deco_2;
    static Sprite _sky_day_deco_3;
    static Sprite _sky_forest_base_0;
    static Sprite _sky_forest_base_1;
    static Sprite _sky_forest_deco_0;
    static Sprite _sky_forest_deco_1;
    static Sprite _sky_sunset_base_0;
    static Sprite _sky_sunset_base_1;
    static Sprite _sky_sunset_deco_0;
    static Sprite _sky_sunset_deco_1;

    static Sprite LoadOnce(ref Sprite cache, string name, float ppu, Vector2 pivot)
    {
        if (cache != null) return cache;
        TextAsset bytes = Resources.Load<TextAsset>("Art/" + name);
        if (bytes == null)
        {
            Debug.LogError("[PixelArt] 找不到素材 Resources/Art/" + name + ".bytes");
            return null;
        }
        Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(bytes.bytes);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.name = name;
        cache = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), pivot, ppu, 0, SpriteMeshType.FullRect);
        cache.name = name;
        return cache;
    }

    public static Sprite player_idle { get { return LoadOnce(ref _player_idle, "player_idle", 80f, new Vector2(0.5f, 0.02f)); } }
    public static Sprite player_walk_a { get { return LoadOnce(ref _player_walk_a, "player_walk_a", 80f, new Vector2(0.5f, 0.02f)); } }
    public static Sprite player_walk_b { get { return LoadOnce(ref _player_walk_b, "player_walk_b", 80f, new Vector2(0.5f, 0.02f)); } }
    public static Sprite player_jump { get { return LoadOnce(ref _player_jump, "player_jump", 80f, new Vector2(0.5f, 0.02f)); } }
    public static Sprite player_hit { get { return LoadOnce(ref _player_hit, "player_hit", 80f, new Vector2(0.5f, 0.02f)); } }
    public static Sprite coin0 { get { return LoadOnce(ref _coin0, "coin0", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite coin1 { get { return LoadOnce(ref _coin1, "coin1", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite spike { get { return LoadOnce(ref _spike, "spike", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite turret_0 { get { return LoadOnce(ref _turret_0, "turret_0", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite turret_1 { get { return LoadOnce(ref _turret_1, "turret_1", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite enemy_0 { get { return LoadOnce(ref _enemy_0, "enemy_0", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite enemy_1 { get { return LoadOnce(ref _enemy_1, "enemy_1", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite door { get { return LoadOnce(ref _door, "door", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite door_half { get { return LoadOnce(ref _door_half, "door_half", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite door_open { get { return LoadOnce(ref _door_open, "door_open", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite tree { get { return LoadOnce(ref _tree, "tree", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite grass { get { return LoadOnce(ref _grass, "grass", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite mushroom { get { return LoadOnce(ref _mushroom, "mushroom", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite cactus { get { return LoadOnce(ref _cactus, "cactus", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sword { get { return LoadOnce(ref _sword, "sword", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite tile_ground { get { return LoadOnce(ref _tile_ground, "tile_ground", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite tile_platform { get { return LoadOnce(ref _tile_platform, "tile_platform", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite projectile { get { return LoadOnce(ref _projectile, "projectile", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite lava_0 { get { return LoadOnce(ref _lava_0, "lava_0", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite lava_1 { get { return LoadOnce(ref _lava_1, "lava_1", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite lava_2 { get { return LoadOnce(ref _lava_2, "lava_2", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite lava_3 { get { return LoadOnce(ref _lava_3, "lava_3", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite checkpoint_off { get { return LoadOnce(ref _checkpoint_off, "checkpoint_off", 18f, new Vector2(0.5f, 0f)); } }
    public static Sprite checkpoint_on { get { return LoadOnce(ref _checkpoint_on, "checkpoint_on", 18f, new Vector2(0.5f, 0f)); } }
    public static Sprite marker_lock { get { return LoadOnce(ref _marker_lock, "marker_lock", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite trampoline { get { return LoadOnce(ref _trampoline, "trampoline", 18f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_day_base_0 { get { return LoadOnce(ref _sky_day_base_0, "sky_day_base_0", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_day_base_1 { get { return LoadOnce(ref _sky_day_base_1, "sky_day_base_1", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_day_base_2 { get { return LoadOnce(ref _sky_day_base_2, "sky_day_base_2", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_day_base_3 { get { return LoadOnce(ref _sky_day_base_3, "sky_day_base_3", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_day_deco_0 { get { return LoadOnce(ref _sky_day_deco_0, "sky_day_deco_0", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_day_deco_1 { get { return LoadOnce(ref _sky_day_deco_1, "sky_day_deco_1", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_day_deco_2 { get { return LoadOnce(ref _sky_day_deco_2, "sky_day_deco_2", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_day_deco_3 { get { return LoadOnce(ref _sky_day_deco_3, "sky_day_deco_3", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_forest_base_0 { get { return LoadOnce(ref _sky_forest_base_0, "sky_forest_base_0", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_forest_base_1 { get { return LoadOnce(ref _sky_forest_base_1, "sky_forest_base_1", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_forest_deco_0 { get { return LoadOnce(ref _sky_forest_deco_0, "sky_forest_deco_0", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_forest_deco_1 { get { return LoadOnce(ref _sky_forest_deco_1, "sky_forest_deco_1", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_sunset_base_0 { get { return LoadOnce(ref _sky_sunset_base_0, "sky_sunset_base_0", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_sunset_base_1 { get { return LoadOnce(ref _sky_sunset_base_1, "sky_sunset_base_1", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_sunset_deco_0 { get { return LoadOnce(ref _sky_sunset_deco_0, "sky_sunset_deco_0", 24f, new Vector2(0.5f, 0.5f)); } }
    public static Sprite sky_sunset_deco_1 { get { return LoadOnce(ref _sky_sunset_deco_1, "sky_sunset_deco_1", 24f, new Vector2(0.5f, 0.5f)); } }

    public static Sprite PlayerRun(bool frame) { return frame ? player_walk_b : player_walk_a; }
    public static Sprite Coin(bool frame) { return frame ? coin1 : coin0; }
    public static Sprite Lava(int frame)
    {
        switch (frame & 3)
        {
            case 0: return lava_0;
            case 1: return lava_1;
            case 2: return lava_2;
            default: return lava_3;
        }
    }
    public static Sprite Enemy(int frame) { return (frame & 1) == 0 ? enemy_0 : enemy_1; }
}
