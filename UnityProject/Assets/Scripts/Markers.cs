using UnityEngine;

// 标记组件：用于 OnTriggerEnter2D 里识别对象类型，避免依赖自定义 Tag/Layer。
public class Hazard : MonoBehaviour { }
public class Collectible : MonoBehaviour
{
    SpriteRenderer sr;
    float t;
    bool flip;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        t += Time.deltaTime;
        if (t > 0.15f)
        {
            t = 0f;
            flip = !flip;
            sr.sprite = PixelArt.Coin(flip);
        }
    }
}
public class GoalTrigger : MonoBehaviour { }

// 终点木门：被触发后按 关 → 半开 → 全开 顺序播放开门动画。
public class GoalDoor : MonoBehaviour
{
    SpriteRenderer sr;
    float timer;
    int stage;          // 0=关, 1=半开, 2=全开
    bool opening;
    const float FrameTime = 0.12f;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    public void Open()
    {
        if (opening || stage > 0) return;
        opening = true;
        timer = 0f;
        sr.sprite = PixelArt.door;
    }

    void Update()
    {
        if (!opening) return;
        timer += Time.deltaTime;
        if (stage == 0 && timer >= FrameTime)
        {
            stage = 1;
            timer = 0f;
            sr.sprite = PixelArt.door_half;
        }
        else if (stage == 1 && timer >= FrameTime)
        {
            stage = 2;
            timer = 0f;
            sr.sprite = PixelArt.door_open;
            opening = false;
        }
    }
}
