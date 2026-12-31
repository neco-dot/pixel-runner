using System.Collections.Generic;
using UnityEngine;

// 像素风文字贴图加载器（由 pixel-ui-generator.py 烘焙到 Resources/Art/ui_*.bytes）
public static class PixelUI
{
    static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

    public static Texture2D Get(string name)
    {
        Texture2D tex;
        if (cache.TryGetValue(name, out tex)) return tex;

        TextAsset bytes = Resources.Load<TextAsset>("Art/" + name);
        if (bytes == null)
        {
            cache[name] = null;
            return null;
        }
        tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(bytes.bytes);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.name = name;
        cache[name] = tex;
        return tex;
    }
}
