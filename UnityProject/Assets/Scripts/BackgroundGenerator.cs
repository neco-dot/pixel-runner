using System.Collections.Generic;
using UnityEngine;

// 随机天空底图：从素材包的 24×24 天空瓦片中按随机种子拼出 140×12 格宽幅背景。
// 每关首次进入时随机生成一次（重试本关保持同一张，避免频繁重生成造成跳变/内存增长）。
public static class BackgroundGenerator
{
    const int Tile = 24;
    const int Cols = 140;
    const int Rows = 12;

    static readonly Dictionary<string, Color32[]> tileCache = new Dictionary<string, Color32[]>();

    static Color32[] GetTile(string name)
    {
        Color32[] px;
        if (tileCache.TryGetValue(name, out px)) return px;

        Texture2D tex = PixelUI.Get(name);
        if (tex == null)
        {
            Debug.LogError("[BackgroundGenerator] 缺少天空瓦片: " + name);
            px = new Color32[Tile * Tile];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(223, 246, 245, 255);
        }
        else
        {
            px = tex.GetPixels32();
        }
        tileCache[name] = px;
        return px;
    }

    public static Sprite Generate(int theme, int seed)
    {
        string[] bases;
        string[] decos;
        if (theme == 1)
        {
            bases = new[] { "sky_forest_base_0", "sky_forest_base_1" };
            decos = new[] { "sky_forest_deco_0", "sky_forest_deco_1" };
        }
        else if (theme == 2)
        {
            bases = new[] { "sky_sunset_base_0", "sky_sunset_base_1" };
            decos = new[] { "sky_sunset_deco_0", "sky_sunset_deco_1" };
        }
        else
        {
            bases = new[] { "sky_day_base_0", "sky_day_base_1", "sky_day_base_2", "sky_day_base_3" };
            decos = new[] { "sky_day_deco_0", "sky_day_deco_1", "sky_day_deco_2", "sky_day_deco_3" };
        }

        int w = Cols * Tile;
        int h = Rows * Tile;
        Color32[] pixels = new Color32[w * h];
        System.Random rng = new System.Random(seed);

        Color32[] placeholder = GetTile(bases[0]);
        for (int i = 0; i < pixels.Length; i++) pixels[i] = placeholder[i % placeholder.Length];

        for (int gy = 0; gy < Rows; gy++)
        {
            for (int gx = 0; gx < Cols; gx++)
            {
                // 顶部约 7 行（屏幕可见的上半部分）随机放云/山/树剪影，其余用纯色天空
                bool useDeco = gy < 7 && rng.NextDouble() < 0.30;
                string name = useDeco ? decos[rng.Next(decos.Length)] : bases[rng.Next(bases.Length)];
                Color32[] tile = GetTile(name);
                int dx = gx * Tile;
                int topY = (Rows - 1 - gy) * Tile;   // gy=0 为最顶行
                for (int ty = 0; ty < Tile; ty++)
                {
                    int dst = (topY + ty) * w + dx;
                    int src = ty * Tile;
                    for (int tx = 0; tx < Tile; tx++) pixels[dst + tx] = tile[src + tx];
                }
            }
        }

        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();

        Sprite sp = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 24f, 0, SpriteMeshType.FullRect);
        sp.name = "RandomBackground";
        return sp;
    }
}
