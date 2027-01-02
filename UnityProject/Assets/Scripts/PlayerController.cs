using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5.5f;
    public float jumpForce = 10f;
    public int maxAirJumps = 1;   // 空中可再跳一次（二段跳）

    Rigidbody2D rb;
    SpriteRenderer sr;
    SpriteRenderer lockMarker;

    bool isGrounded;
    int airJumps;
    bool jumpRequested;
    float animTimer;
    bool animFrame;
    float lastGroundContactTime = -1f;
    float remoteHorizontal;
    bool remoteJump;
    bool predictedDeath;
    float predictedDeathTime;
    bool visualsVisible = true;
    float lastJumpPressTime = -99f;
    float pendingHazardDeadline = -1f;
    GameObject pendingHazardObject;
    bool pendingHazardKillEnemy;
    float pendingHazardForce = 12.5f;
    Vector3 ghostTarget;
    bool ghostHasTarget;

    public int PlayerIndex { get; set; }
    public bool Dead { get; private set; }
    public bool Frozen { get; private set; }
    public bool UseRemoteInput { get; set; }
    public bool OnlineGuestPrediction { get; private set; }
    public bool IsPuppet { get; private set; }
    public float VerticalVelocity { get { return rb != null ? rb.velocity.y : 0f; } }
    public float HorizontalVelocity { get { return rb != null ? rb.velocity.x : 0f; } }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        rb.gravityScale = 3.0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;

        var mgo = new GameObject("LockMarker");
        mgo.transform.SetParent(transform, false);
        mgo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
        lockMarker = mgo.AddComponent<SpriteRenderer>();
        lockMarker.sprite = PixelArt.marker_lock;
        lockMarker.sortingOrder = 12;
        lockMarker.enabled = false;
    }

    void Start()
    {
        airJumps = maxAirJumps;
        isGrounded = true;
        sr.sprite = PixelArt.player_idle;
    }

    void Update()
    {
        if (Dead) return;
        if (IsPuppet) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
        if (Frozen)
        {
            sr.sprite = PixelArt.player_idle;
            return;
        }
        TouchControls.Refresh();

        // 键位来自主菜单的「自定义键位」；单人/冒险/自定义触屏控制 P1，联机时触屏控制本机玩家。
        KeyCode kLeft = KeyBindings.Get(PlayerIndex * 3 + 0);
        KeyCode kRight = KeyBindings.Get(PlayerIndex * 3 + 1);
        KeyCode kJump = KeyBindings.Get(PlayerIndex * 3 + 2);
        bool online = GameManager.Instance.OnlinePlayActive;
        bool touchHere = online ? PlayerIndex == GameManager.Instance.OnlineLocalIndex
                                : (PlayerIndex == 0 && GameManager.Instance.Mode != GameMode.TwoPlayer);
        bool jumpDown;
        bool moving;
        if (UseRemoteInput)
        {
            jumpDown = remoteJump;
            remoteJump = false;
            moving = Mathf.Abs(remoteHorizontal) > 0.01f;
        }
        else
        {
            jumpDown = Input.GetKeyDown(kJump) || (touchHere && TouchControls.JumpPressed);
            if (PlayerIndex == 0 && GameManager.Instance.Mode != GameMode.TwoPlayer &&
                Input.GetMouseButtonDown(0) && !TouchControls.PointerOnButton)
                jumpDown = true;
            moving = Input.GetKey(kLeft) || Input.GetKey(kRight) ||
                     (touchHere && Mathf.Abs(TouchControls.Horizontal) > 0.01f);
        }
        if (jumpDown)
        {
            lastJumpPressTime = Time.time;
            if (pendingHazardDeadline > 0f && Time.time <= pendingHazardDeadline)
            {
                GameObject pendingObject = pendingHazardObject;
                bool killEnemy = pendingHazardKillEnemy;
                float force = pendingHazardForce;
                ClearPendingHazard();
                BounceFrom(force);
                if (killEnemy && Cheats.KillEnemiesOnStomp && pendingObject != null) Destroy(pendingObject);
            }
            else
            {
                jumpRequested = true;
            }
        }

        if (!isGrounded)
        {
            sr.sprite = PixelArt.player_jump;
        }
        else if (moving)
        {
            animTimer += Time.deltaTime;
            if (animTimer > 0.12f)
            {
                animTimer = 0f;
                animFrame = !animFrame;
                sr.sprite = PixelArt.PlayerRun(animFrame);
            }
        }
        else
        {
            animTimer = 0f;
            sr.sprite = PixelArt.player_idle;
        }

        if (pendingHazardDeadline > 0f && Time.time > pendingHazardDeadline)
        {
            ClearPendingHazard();
            if (OnlineGuestPrediction) KillPredicted();
            else GameManager.Instance.OnPlayerDeath(PlayerIndex);
            return;
        }
        if (transform.position.y < GameManager.Instance.KillY)
        {
            if (OnlineGuestPrediction) KillPredicted();
            else GameManager.Instance.OnPlayerDeath(PlayerIndex);
        }
    }

    void FixedUpdate()
    {
        if (Dead) return;
        if (IsPuppet) return;
        if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
        if (Frozen)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }

        TouchControls.Refresh();
        float h = 0f;
        if (UseRemoteInput)
        {
            h = remoteHorizontal;
        }
        else
        {
            bool touchHere = GameManager.Instance.OnlinePlayActive
                ? PlayerIndex == GameManager.Instance.OnlineLocalIndex
                : (PlayerIndex == 0 && GameManager.Instance.Mode != GameMode.TwoPlayer);
            if (touchHere)
                h = TouchControls.Horizontal;
            KeyCode kLeft = KeyBindings.Get(PlayerIndex * 3 + 0);
            KeyCode kRight = KeyBindings.Get(PlayerIndex * 3 + 1);
            if (Input.GetKey(kLeft)) h -= 1f;
            if (Input.GetKey(kRight)) h += 1f;
        }
        h = Mathf.Clamp(h, -1f, 1f);
        if (h < 0f) sr.flipX = true;
        else if (h > 0f) sr.flipX = false;

        rb.velocity = new Vector2(h * moveSpeed, rb.velocity.y);
        isGrounded = CheckGrounded();
        if (Cheats.InfiniteAirJumps) airJumps = maxAirJumps;

        if (jumpRequested)
        {
            jumpRequested = false;
            if (isGrounded)
            {
                rb.velocity = new Vector2(h * moveSpeed, jumpForce);
                airJumps = maxAirJumps;
                isGrounded = false;
                lastGroundContactTime = -999f;
            }
            else if (airJumps > 0)
            {
                rb.velocity = new Vector2(h * moveSpeed, jumpForce);
                airJumps--;
                isGrounded = false;
            }
        }
    }

    bool CheckGrounded()
    {
        ContactFilter2D filter = new ContactFilter2D();
        filter.useTriggers = false;          // 忽略尖刺/金币等触发器，只检测地面与平台
        RaycastHit2D[] hits = new RaycastHit2D[8];
        Vector2 origin = (Vector2)transform.position + new Vector2(0f, 0.06f);
        int n = Physics2D.Raycast(origin, Vector2.down, filter, hits, 0.14f);
        for (int i = 0; i < n; i++)
        {
            if (hits[i].collider != null && hits[i].collider.attachedRigidbody != rb)
                return true;
        }
        // 射线偶尔会被墙边遮挡/漏判时，用物理接触法线兜底：只有朝上的接触才算着地
        return Time.time - lastGroundContactTime < 0.08f;
    }

    void OnCollisionStay2D(Collision2D col)
    {
        for (int i = 0; i < col.contactCount; i++)
        {
            if (col.GetContact(i).normal.y > 0.5f)
            {
                lastGroundContactTime = Time.time;
                return;
            }
        }
    }

    public void Kill()
    {
        if (Dead) return;
        ClearPendingHazard();
        Dead = true;
        sr.sprite = PixelArt.player_hit;   // 受击：皱眉吃痛单帧
        rb.velocity = Vector2.zero;
        rb.simulated = false;
    }

    // 联机客人本地预测死亡：先本地停下，等房主快照确认；若房主端并未死亡，则稍后自动恢复到房主位置。
    public void KillPredicted()
    {
        if (Dead) return;
        Kill();
        predictedDeath = true;
        predictedDeathTime = Time.time;
    }

    public void StopForWin()
    {
        Frozen = true;
        jumpRequested = false;
        rb.velocity = new Vector2(0f, rb.velocity.y);
    }

    // 踩头 / 踩怪 / 踩碰撞箱弹起：向上弹并刷新空中跳次数
    public void BounceFrom(float force)
    {
        if (Dead || Frozen) return;
        ClearPendingHazard();
        rb.velocity = new Vector2(rb.velocity.x, force);
        airJumps = maxAirJumps;
        isGrounded = false;
        jumpRequested = false;
        lastGroundContactTime = -999f;
    }

    void ClearPendingHazard()
    {
        pendingHazardDeadline = -1f;
        pendingHazardObject = null;
        pendingHazardKillEnemy = false;
    }

    float StompGraceSeconds()
    {
        // 房主端模拟客人时，跳跃输入要经过网络；给更长的确认窗口避免客人已按跳但房主先判死。
        if (GameManager.Instance != null && GameManager.Instance.OnlinePlayActive && UseRemoteInput) return 0.55f;
        return 0.16f;
    }

    // 精准踩踏：必须正在下落且脚在目标上方；提前 0.3 秒内按过跳，或接触后 0.16 秒（联机客人角色 0.55 秒）内按跳。
    public void TryTimedStomp(GameObject hazard, float force, bool killEnemy)
    {
        if (Dead || Frozen) return;
        if (Time.time - lastJumpPressTime <= 0.30f)
        {
            BounceFrom(force);
            if (killEnemy && Cheats.KillEnemiesOnStomp && hazard != null) Destroy(hazard);
            return;
        }
        if (pendingHazardDeadline <= 0f)
        {
            pendingHazardDeadline = Time.time + StompGraceSeconds();
            pendingHazardObject = hazard;
            pendingHazardKillEnemy = killEnemy;
            pendingHazardForce = force;
        }
    }

    public void SetLocked(bool locked)
    {
        if (lockMarker != null) lockMarker.enabled = locked && visualsVisible;
    }

    // 联机手机端隐藏对手等场景：只隐藏外观和锁定标记，物理与判定保持不变。
    public void SetVisualVisible(bool visible)
    {
        visualsVisible = visible;
        if (sr != null) sr.enabled = visible;
        if (lockMarker != null) lockMarker.enabled = false;
    }

    // 联机：房主为远端客人角色注入输入；客人端只接收位置快照。
    public void SetRemoteInput(float horizontal, bool jumpDown)
    {
        remoteHorizontal = Mathf.Clamp(horizontal, -1f, 1f);
        if (jumpDown) remoteJump = true;
    }

    public void SetPuppet(bool puppet)
    {
        IsPuppet = puppet;
        if (rb == null) return;
        if (puppet)
        {
            ClearPendingHazard();
            ghostHasTarget = false;
            jumpRequested = false;
            remoteJump = false;
            rb.velocity = Vector2.zero;
            rb.simulated = false;
            Dead = false;
            Frozen = false;
            sr.sprite = PixelArt.player_idle;
        }
        else
        {
            rb.simulated = true;
        }
    }

    // 联机客人：自己的 P2 在本地做预测模拟，输入即时响应；房主仍然是最终权威。
    public void SetOnlineGuestPrediction(bool enabled)
    {
        OnlineGuestPrediction = enabled;
        if (!enabled) return;
        ClearPendingHazard();
        IsPuppet = false;
        UseRemoteInput = false;
        Dead = false;
        Frozen = false;
        jumpRequested = false;
        remoteJump = false;
        isGrounded = true;
        airJumps = maxAirJumps;
        lastGroundContactTime = Time.time;
        if (rb != null)
        {
            rb.velocity = Vector2.zero;
            rb.simulated = true;
        }
        sr.sprite = PixelArt.player_idle;
    }

    // 客人端对本地预测角色的房主快照：只处理死亡/冻结/大偏差，正常移动不打断本地手感。
    public void ApplyOnlinePredictionSnapshot(float x, float y, float vx, float vy, bool hostDead, bool hostFrozen)
    {
        if (!OnlineGuestPrediction) return;
        if (hostDead)
        {
            predictedDeath = false;
            if (!Dead) Kill();
            return;
        }
        if (Dead)
        {
            // 本地预测死亡要等房主确认；如果房主一直说活着，0.6 秒后恢复到房主位置。
            if (predictedDeath && Time.time - predictedDeathTime < 0.6f) return;
            RespawnAt(new Vector3(x, y, 0f));
            return;
        }
        if (hostFrozen)
        {
            if (!Frozen)
            {
                StopForWin();
                transform.position = new Vector3(x, y, 0f);
            }
            return;
        }
        if (Frozen) return;
        Vector2 error = (Vector2)transform.position - new Vector2(x, y);
        // 不再在奔跑中把预测位置硬拉回房主快照（会造成“走一半退回来”）。
        // 只有在几乎停住且偏差非常大时才作为异常兜底校正。
        if (error.magnitude > 8f && Mathf.Abs(rb.velocity.x) < 0.3f)
        {
            transform.position = new Vector3(x, y, 0f);
            if (rb != null) rb.velocity = new Vector2(vx, vy);
        }
    }

    public void ApplyNetState(float x, float y, float vx, float vy, bool dead, bool frozen)
    {
        if (!IsPuppet) return;
        ghostTarget = new Vector3(x, y, 0f);
        if (!ghostHasTarget || (ghostTarget - transform.position).sqrMagnitude > 36f)
            transform.position = ghostTarget;
        ghostHasTarget = true;
        Dead = dead;
        Frozen = frozen;
        if (Mathf.Abs(vx) > 0.3f) sr.flipX = vx < 0f;
        if (dead) sr.sprite = PixelArt.player_hit;
        else if (frozen) sr.sprite = PixelArt.player_idle;
        else if (Mathf.Abs(vy) > 0.6f) sr.sprite = PixelArt.player_jump;
        else if (Mathf.Abs(vx) > 0.3f) sr.sprite = PixelArt.PlayerRun(((int)(Time.unscaledTime * 10f) & 1) == 0);
        else sr.sprite = PixelArt.player_idle;
    }

    void LateUpdate()
    {
        if (IsPuppet && ghostHasTarget)
        {
            float t = 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, ghostTarget, t);
        }
        if (lockMarker == null) return;
        if (lockMarker.enabled)
        {
            float s = 1f + 0.12f * Mathf.Sin(Time.unscaledTime * 10f);
            lockMarker.transform.localScale = new Vector3(s, s, 1f);
        }
        else lockMarker.transform.localScale = Vector3.one;
    }

    // 2P：倒下 1 秒后回到起点复活
    public void RespawnAt(Vector3 pos)
    {
        ClearPendingHazard();
        lastJumpPressTime = -99f;
        Dead = false;
        Frozen = false;
        predictedDeath = false;
        jumpRequested = false;
        remoteJump = false;
        isGrounded = true;
        airJumps = maxAirJumps;
        animTimer = 0f;
        animFrame = false;
        lastGroundContactTime = Time.time;
        transform.position = pos;
        rb.velocity = Vector2.zero;
        rb.simulated = true;
        sr.flipX = false;
        sr.sprite = PixelArt.player_idle;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (Dead || IsPuppet) return;
        bool falling = rb.velocity.y < -0.5f;
        bool fromAbove = transform.position.y > other.bounds.center.y + 0.02f;
        // 蹦床：客人端的本地预测角色也立刻弹起；金币/敌人/尖刺等仍由房主权威同步。
        Trampoline trampoline = other.GetComponent<Trampoline>();
        if (trampoline != null)
        {
            if (falling && fromAbove) trampoline.Bounce(this);
            return;
        }
        if (OnlineGuestPrediction)
        {
            // 客人端的本地预测角色：金币/小怪弹起、尖刺/熔岩致命；金币计数与最终生死以房主为准。
            if (other.GetComponent<Collectible>() != null)
            {
                if (falling && fromAbove) BounceFrom(11.5f);
                // 客人本地即时计金币（房主快照只做兜底），否则本地预测角色会“吃不到金币”。
                GameManager.Instance.OnCoinCollected(PlayerIndex, other.gameObject);
                return;
            }
            if (other.GetComponent<LavaTile>() != null)
            {
                if (falling && fromAbove)
                {
                    TryTimedStomp(other.gameObject, 12.5f, false);
                    return;
                }
                KillPredicted();
                return;
            }
            if (other.GetComponent<Hazard>() != null)
            {
                PatrolEnemy enemy = other.GetComponent<PatrolEnemy>();
                if (falling && fromAbove)
                {
                    TryTimedStomp(other.gameObject, 12.5f, enemy != null);
                    return;
                }
                KillPredicted();
                return;
            }
            return;
        }
        Checkpoint checkpoint = other.GetComponent<Checkpoint>();
        if (checkpoint != null)
        {
            GameManager.Instance.OnCheckpoint(PlayerIndex, checkpoint);
            return;
        }
        if (other.GetComponent<GoalTrigger>() != null)
        {
            GameManager.Instance.OnReachGoal(PlayerIndex);
            return;
        }
        if (other.GetComponent<LavaTile>() != null)
        {
            // 必须正在下落并从上方接触，且在接触前后按跳；否则失败。熔岩保留。
            if (falling && fromAbove)
            {
                TryTimedStomp(other.gameObject, 12.5f, false);
                return;
            }
            GameManager.Instance.OnPlayerDeath(PlayerIndex);
            return;
        }
        if (other.GetComponent<Collectible>() != null)
        {
            // 金币可以踩：下落踩到会弹起，然后正常收集。
            if (falling && fromAbove) BounceFrom(11.5f);
            GameManager.Instance.OnCoinCollected(PlayerIndex, other.gameObject);
            return;
        }
        if (other.GetComponent<Hazard>() != null)
        {
            // 必须正在下落并从上方接触，且在接触前后按跳；小怪满足条件才弹起（按作弊选项消灭），尖刺保留。
            PatrolEnemy enemy = other.GetComponent<PatrolEnemy>();
            if (falling && fromAbove)
            {
                TryTimedStomp(other.gameObject, 12.5f, enemy != null);
                return;
            }
            GameManager.Instance.OnPlayerDeath(PlayerIndex);
        }
    }
}
