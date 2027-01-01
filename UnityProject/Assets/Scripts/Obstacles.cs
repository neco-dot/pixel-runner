using UnityEngine;

// 炮台：玩家进入射程后按间隔向左（默认方向）发射子弹。
public class Turret : MonoBehaviour
{
    public float fireInterval = 2.4f;
    public float fireRange = 14f;
    public float bulletSpeed = 4.2f;
    public int direction = -1;   // -1 朝左，+1 朝右

    SpriteRenderer sr;
    float fireTimer = 1.1f;
    float flashTimer;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        sr.flipX = direction < 0;
    }

    void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f) sr.sprite = PixelArt.turret_0;
        }
        if (FindTargetPlayer() < 0) return;

        fireTimer -= Time.deltaTime;
        if (fireTimer <= 0f)
        {
            fireTimer = fireInterval;
            Fire();
        }
    }

    // 返回射程内、位于射击方向上最近的存活玩家编号（-1 表示没有目标）
    public int FindTargetPlayer()
    {
        var gm = GameManager.Instance;
        if (gm == null || gm.Players == null) return -1;
        int best = -1;
        float bestDist = float.MaxValue;
        for (int i = 0; i < gm.Players.Length; i++)
        {
            PlayerController p = gm.Players[i];
            if (p == null || p.Dead || p.IsPuppet) continue;
            float ddx = p.transform.position.x - transform.position.x;
            if (Mathf.Abs(ddx) <= fireRange && ddx * direction >= 0f && Mathf.Abs(ddx) < bestDist)
            {
                bestDist = Mathf.Abs(ddx);
                best = i;
            }
        }
        return best;
    }

    void Fire()
    {
        sr.sprite = PixelArt.turret_1;
        flashTimer = 0.14f;

        var go = new GameObject("TurretBullet");
        go.transform.SetParent(transform.parent, false);
        go.transform.position = transform.position + new Vector3(direction * 0.55f, 0.08f, 0f);

        var bs = go.AddComponent<SpriteRenderer>();
        bs.sprite = PixelArt.projectile;
        bs.sortingOrder = 4;

        var bc = go.AddComponent<CircleCollider2D>();
        bc.isTrigger = true;
        bc.radius = 0.26f;

        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.velocity = new Vector2(direction * bulletSpeed, 0f);

        go.AddComponent<Projectile>();
    }
}

// 炮台子弹：碰到玩家 → 失败；碰到地面/边界墙等实体 → 消失。
public class Projectile : MonoBehaviour
{
    float life = 5f;

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController pc = other.GetComponent<PlayerController>();
        if (pc != null)
        {
            if (pc.IsPuppet) return;
            bool falling = pc.VerticalVelocity < -0.5f;
            // 玩家的 transform 在脚底；与子弹中心比较，玩家脚底高于子弹中心才算从上方落下。
            bool fromAbove = pc.transform.position.y > transform.position.y + 0.02f;
            if (falling && fromAbove)
            {
                pc.TryTimedStomp(gameObject, 12.5f, false);
                Destroy(gameObject);
                return;
            }
            if (pc.OnlineGuestPrediction) pc.KillPredicted();
            else GameManager.Instance.OnPlayerDeath(pc.PlayerIndex);
            Destroy(gameObject);
            return;
        }
        if (!other.isTrigger) Destroy(gameObject);
    }
}

// 巡逻小怪：在出生点左右来回走动，接触玩家即失败（触发器 + Hazard 标记）。
public class PatrolEnemy : MonoBehaviour
{
    public float speed = 1.4f;
    public float range = 1.5f;

    SpriteRenderer sr;
    Vector3 origin;
    float dist;
    float frameTimer;
    int frame;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        origin = transform.position;
    }

    void Update()
    {
        dist += speed * Time.deltaTime;
        float span = range * 2f;
        float p = Mathf.PingPong(dist, span);
        transform.position = new Vector3(origin.x + p - range, origin.y, origin.z);
        sr.flipX = p > range;

        frameTimer += Time.deltaTime;
        if (frameTimer >= 0.18f)
        {
            frameTimer = 0f;
            frame = (frame + 1) & 1;
            sr.sprite = PixelArt.Enemy(frame);
        }
    }
}

// 熔岩瓦片：四帧循环动画；碰撞体是 Hazard 触发器，由 LevelBuilder 创建。
public class LavaTile : MonoBehaviour
{
    SpriteRenderer sr;
    float timer;
    int frame;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        frame = Mathf.Abs(Mathf.FloorToInt(transform.position.x * 3f + transform.position.y * 7f)) & 3;
        sr.sprite = PixelArt.Lava(frame);
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= 0.22f)
        {
            timer = 0f;
            frame = (frame + 1) & 3;
            sr.sprite = PixelArt.Lava(frame);
        }
    }
}
