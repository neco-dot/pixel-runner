using UnityEngine;

// WebGL 触屏控制：屏幕左下角「左 / 右」，右下角「跳」。
// 桌面 WebGL 上也可用鼠标点击这些按钮；Windows / macOS 版不显示这些按钮（Enabled=false）。
public static class TouchControls
{
    public static bool Enabled
    {
        get { return Application.platform == RuntimePlatform.WebGLPlayer; }
    }

    public static float Horizontal { get; private set; }
    public static bool JumpPressed { get; private set; }
    public static bool PointerOnButton { get; private set; }

    static readonly Rect[] rects = new Rect[3];

    static void Layout()
    {
        float shortSide = Mathf.Min(Screen.width, Screen.height);
        float size = Mathf.Clamp(shortSide * 0.17f, 56f, 132f);
        float margin = size * 0.28f;
        float bottom = Screen.height - size - margin;
        rects[0] = new Rect(margin, bottom, size, size);                 // 左
        rects[1] = new Rect(margin + size * 1.25f, bottom, size, size);  // 右
        float js = size * 1.15f;
        rects[2] = new Rect(Screen.width - js - margin, Screen.height - js - margin, js, js); // 跳
    }

    static bool Hit(Vector2 guiPos, out bool isLeft, out bool isRight, out bool isJump)
    {
        isLeft = rects[0].Contains(guiPos);
        isRight = rects[1].Contains(guiPos);
        isJump = rects[2].Contains(guiPos);
        return isLeft || isRight || isJump;
    }

    public static void Refresh()
    {
        Horizontal = 0f;
        JumpPressed = false;
        PointerOnButton = false;
        if (!Enabled) return;

        Layout();
        bool left = false, right = false, jump = false;

        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                Vector2 p = new Vector2(t.position.x, Screen.height - t.position.y);
                bool l, r, j;
                if (!Hit(p, out l, out r, out j)) continue;
                PointerOnButton = true;
                if (l) left = true;
                if (r) right = true;
                if (j && t.phase == TouchPhase.Began) jump = true;
            }
        }
        else if (Input.GetMouseButton(0))
        {
            Vector2 p = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
            bool l, r, j;
            if (Hit(p, out l, out r, out j))
            {
                PointerOnButton = true;
                if (l) left = true;
                if (r) right = true;
                if (j && Input.GetMouseButtonDown(0)) jump = true;
            }
        }

        Horizontal = (right ? 1f : 0f) - (left ? 1f : 0f);
        JumpPressed = jump;
    }

    public static void DrawOnGUI()
    {
        if (!Enabled) return;
        if (GameManager.Instance != null && GameManager.Instance.Mode == GameMode.TwoPlayer &&
            !GameManager.Instance.OnlinePlayActive) return;
        Layout();
        Draw(rects[0], "ui_touch_left");
        Draw(rects[1], "ui_touch_right");
        Draw(rects[2], "ui_touch_jump");
    }

    static void Draw(Rect r, string name)
    {
        Texture2D tex = PixelUI.Get(name);
        if (tex == null) return;
        GUI.DrawTexture(r, tex, ScaleMode.StretchToFill, true);
    }
}
