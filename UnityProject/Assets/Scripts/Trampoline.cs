using UnityEngine;

// 蹦床：从上方落到弹垫时，由 PlayerController 触发弹起；贴图与弹簧抖动为本项目自绘。
public class Trampoline : MonoBehaviour
{
    public float bounceForce = 16f;
    float wobble;
    Vector3 baseScale = new Vector3(1f, 1f, 1f);

    void Awake()
    {
        baseScale = transform.localScale;
    }

    public void Bounce(PlayerController player)
    {
        if (player == null || player.Dead) return;
        player.BounceFrom(bounceForce);
        wobble = 0.22f;
    }

    void Update()
    {
        if (wobble <= 0f) return;
        wobble -= Time.deltaTime;
        if (wobble <= 0f)
        {
            wobble = 0f;
            transform.localScale = baseScale;
            return;
        }
        float f = wobble / 0.22f;
        float wave = Mathf.Sin(f * Mathf.PI * 3f);
        transform.localScale = new Vector3(baseScale.x * (1f + 0.10f * f * Mathf.Abs(wave)),
                                           baseScale.y * (1f + 0.16f * f * wave),
                                           baseScale.z);
    }
}
