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

}
