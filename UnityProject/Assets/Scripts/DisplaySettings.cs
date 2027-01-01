using UnityEngine;

// 桌面端窗口模式 / 分辨率设置（PlayerPrefs 持久化）。WebGL 由页面右上角「全屏」按钮控制。
public static class DisplaySettings
{
    public static readonly int[][] Resolutions =
    {
        new[] { 1920, 1080 }, new[] { 1600, 900 }, new[] { 1280, 720 }, new[] { 960, 540 },
    };
    public static readonly string[] ResolutionLabels = { "1920x1080", "1600x900", "1280x720", "960x540" };

    public static bool Fullscreen { get { return PlayerPrefs.GetInt("pr_fullscreen", 0) == 1; } }
    public static int ResIndex { get { return Mathf.Clamp(PlayerPrefs.GetInt("pr_res_index", 2), 0, Resolutions.Length - 1); } }

    public static void Apply()
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer) return;
        Screen.SetResolution(Resolutions[ResIndex][0], Resolutions[ResIndex][1],
            Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }

    public static void ToggleFullscreen()
    {
        PlayerPrefs.SetInt("pr_fullscreen", Fullscreen ? 0 : 1);
        PlayerPrefs.Save();
        Apply();
    }

    public static void CycleResolution()
    {
        PlayerPrefs.SetInt("pr_res_index", (ResIndex + 1) % Resolutions.Length);
        PlayerPrefs.Save();
        Apply();
    }
}
