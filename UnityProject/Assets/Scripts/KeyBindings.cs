using System.Collections.Generic;
using UnityEngine;

// 六个动作键位的读取 / 修改 / 持久化（PlayerPrefs）。
// 顺序：0=P1左 1=P1右 2=P1跳 3=P2左 4=P2右 5=P2跳
public static class KeyBindings
{
    public const int ActionCount = 6;
    public const string RowPrefPrefix = "pr_key_";

    static readonly KeyCode[] Defaults =
    {
        KeyCode.A, KeyCode.D, KeyCode.Space,          // P1：A/D 移动，空格跳
        KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.UpArrow, // P2：方向键
    };

    // 允许绑定的键（与 pixel-ui-generator.py 里的 KEY_LABELS 对应，键名即 ui_key_<KeyCode>）
    public static readonly KeyCode[] AllowedKeys = BuildAllowed();
    static readonly Dictionary<KeyCode, string> Labels = BuildLabels();
    static KeyCode[] current;

    static KeyCode[] BuildAllowed()
    {
        var list = new List<KeyCode>();
        for (int i = (int)KeyCode.A; i <= (int)KeyCode.Z; i++) list.Add((KeyCode)i);
        list.Add(KeyCode.Alpha0); list.Add(KeyCode.Alpha1); list.Add(KeyCode.Alpha2); list.Add(KeyCode.Alpha3); list.Add(KeyCode.Alpha4);
        list.Add(KeyCode.Alpha5); list.Add(KeyCode.Alpha6); list.Add(KeyCode.Alpha7); list.Add(KeyCode.Alpha8); list.Add(KeyCode.Alpha9);
        list.AddRange(new[]
        {
            KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
            KeyCode.Space, KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Tab,
            KeyCode.LeftShift, KeyCode.RightShift, KeyCode.LeftControl, KeyCode.RightControl,
            KeyCode.LeftAlt, KeyCode.RightAlt, KeyCode.Backspace,
            KeyCode.Minus, KeyCode.Equals, KeyCode.LeftBracket, KeyCode.RightBracket,
            KeyCode.Semicolon, KeyCode.Quote, KeyCode.Comma, KeyCode.Period, KeyCode.Slash, KeyCode.BackQuote,
        });
        return list.ToArray();
    }

    static Dictionary<KeyCode, string> BuildLabels()
    {
        var d = new Dictionary<KeyCode, string>();
        for (int i = (int)KeyCode.A; i <= (int)KeyCode.Z; i++) d[(KeyCode)i] = ((KeyCode)i).ToString();
        for (int i = 0; i <= 9; i++) d[(KeyCode)((int)KeyCode.Alpha0 + i)] = i.ToString();
        d[KeyCode.UpArrow] = "上"; d[KeyCode.DownArrow] = "下"; d[KeyCode.LeftArrow] = "左"; d[KeyCode.RightArrow] = "右";
        d[KeyCode.Space] = "空格"; d[KeyCode.Return] = "回车"; d[KeyCode.KeypadEnter] = "回车"; d[KeyCode.Tab] = "Tab";
        d[KeyCode.LeftShift] = "左Shift"; d[KeyCode.RightShift] = "右Shift";
        d[KeyCode.LeftControl] = "左Ctrl"; d[KeyCode.RightControl] = "右Ctrl";
        d[KeyCode.LeftAlt] = "左Alt"; d[KeyCode.RightAlt] = "右Alt"; d[KeyCode.Backspace] = "退格";
        d[KeyCode.Minus] = "-"; d[KeyCode.Equals] = "="; d[KeyCode.LeftBracket] = "["; d[KeyCode.RightBracket] = "]";
        d[KeyCode.Semicolon] = ";"; d[KeyCode.Quote] = "'"; d[KeyCode.Comma] = ","; d[KeyCode.Period] = ".";
        d[KeyCode.Slash] = "/"; d[KeyCode.BackQuote] = "`";
        return d;
    }

    static void EnsureLoaded()
    {
        if (current != null) return;
        current = new KeyCode[ActionCount];
        for (int i = 0; i < ActionCount; i++)
        {
            int stored = PlayerPrefs.GetInt(RowPrefPrefix + i, (int)Defaults[i]);
            KeyCode k = (KeyCode)stored;
            current[i] = Labels.ContainsKey(k) ? k : Defaults[i];
        }
    }

    public static KeyCode Get(int action)
    {
        EnsureLoaded();
        return current[action];
    }

    // 若新键与另一个动作冲突，则与那个动作交换旧键，保证 6 个动作不会重复。
    public static void Set(int action, KeyCode key)
    {
        EnsureLoaded();
        if (!Labels.ContainsKey(key)) return;
        KeyCode old = current[action];
        for (int i = 0; i < ActionCount; i++)
        {
            if (i != action && current[i] == key)
            {
                current[i] = old;
                break;
            }
        }
        current[action] = key;
        Save();
    }

    public static void ResetDefaults()
    {
        current = (KeyCode[])Defaults.Clone();
        Save();
    }

    static void Save()
    {
        for (int i = 0; i < ActionCount; i++) PlayerPrefs.SetInt(RowPrefPrefix + i, (int)current[i]);
        PlayerPrefs.Save();
    }

    public static string TextureName(KeyCode key)
    {
        return "ui_key_" + key.ToString();
    }

    public static string Label(KeyCode key)
    {
        string s;
        return Labels.TryGetValue(key, out s) ? s : key.ToString();
    }
}
