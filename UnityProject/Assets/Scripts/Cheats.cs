using UnityEngine;

// 作弊 / 辅助选项（PlayerPrefs 持久化）。
public static class Cheats
{
    public static bool KillEnemiesOnStomp
    {
        get { return PlayerPrefs.GetInt("pr_cheat_kill_enemies", 1) != 0; }
        set { PlayerPrefs.SetInt("pr_cheat_kill_enemies", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static bool InfiniteAirJumps
    {
        get { return PlayerPrefs.GetInt("pr_cheat_infinite_jumps", 0) != 0; }
        set { PlayerPrefs.SetInt("pr_cheat_infinite_jumps", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // 手机浏览器默认隐藏联机对手；桌面端默认显示。用户可在「作弊选项」里修改。
    public static bool HideOnlineOpponent
    {
        get
        {
            int def = (Application.platform == RuntimePlatform.WebGLPlayer && NetTransport.IsMobile) ? 1 : 0;
            return PlayerPrefs.GetInt("pr_cheat_hide_opponent", def) != 0;
        }
        set { PlayerPrefs.SetInt("pr_cheat_hide_opponent", value ? 1 : 0); PlayerPrefs.Save(); }
    }
}
