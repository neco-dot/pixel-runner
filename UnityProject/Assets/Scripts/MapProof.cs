using System.Runtime.InteropServices;

// 地图集通关凭据：WebGL 端通关全部地图后，把凭据写入浏览器 localStorage，
// 供地图编辑器读取并解锁「发布到云端」。
public static class MapProof
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void PRMapProof_MarkCleared(string token, string hash);
#endif

    public static void MarkCleared(string token, string hash)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (string.IsNullOrEmpty(token)) return;
        try { PRMapProof_MarkCleared(token, hash ?? ""); }
        catch (System.Exception) { }
#endif
    }
}
