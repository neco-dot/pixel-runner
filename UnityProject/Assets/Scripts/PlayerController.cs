using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    public float moveSpeed = 5.5f;
    public float jumpForce = 10f;
    public int maxAirJumps = 1;   // 空中可再跳一次（二段跳）

    Rigidbody2D rb;
    SpriteRenderer sr;

    bool isGrounded;
    int airJumps;
    bool jumpRequested;
    float animTimer;
    bool animFrame;
    float lastGroundContactTime = -1f;

    public int PlayerIndex { get; set; }
    public bool Dead { get; private set; }
    public bool Frozen { get; private set; }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        rb.gravityScale = 3.0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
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
        if (Frozen)
        {
            sr.sprite = PixelArt.player_idle;
            return;
        }
        TouchControls.Refresh();

        // 键位来自主菜单的「自定义键位」；WebGL 触屏按钮只控制 P1
        KeyCode kLeft = KeyBindings.Get(PlayerIndex * 3 + 0);
        KeyCode kRight = KeyBindings.Get(PlayerIndex * 3 + 1);
        KeyCode kJump = KeyBindings.Get(PlayerIndex * 3 + 2);
        bool touchHere = PlayerIndex == 0 && GameManager.Instance.Mode == GameMode.Single;
        bool jumpDown = Input.GetKeyDown(kJump) || (touchHere && TouchControls.JumpPressed);
        if (PlayerIndex == 0 && GameManager.Instance.Mode == GameMode.Single &&
            Input.GetMouseButtonDown(0) && !TouchControls.PointerOnButton)
            jumpDown = true;
        if (jumpDown)
        {
            jumpRequested = true;
        }

        bool moving = Input.GetKey(kLeft) || Input.GetKey(kRight) ||
                      (touchHere && Mathf.Abs(TouchControls.Horizontal) > 0.01f);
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

        if (transform.position.y < GameManager.Instance.KillY)
            GameManager.Instance.OnPlayerDeath(PlayerIndex);
    }

    void FixedUpdate()
    {
        if (Dead) return;
        if (Frozen)
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }

        TouchControls.Refresh();
        float h = (PlayerIndex == 0 && GameManager.Instance.Mode == GameMode.Single) ? TouchControls.Horizontal : 0f;
        KeyCode kLeft = KeyBindings.Get(PlayerIndex * 3 + 0);
        KeyCode kRight = KeyBindings.Get(PlayerIndex * 3 + 1);
        if (Input.GetKey(kLeft)) h -= 1f;
        if (Input.GetKey(kRight)) h += 1f;
        h = Mathf.Clamp(h, -1f, 1f);
        if (h < 0f) sr.flipX = true;
        else if (h > 0f) sr.flipX = false;

        rb.velocity = new Vector2(h * moveSpeed, rb.velocity.y);
        isGrounded = CheckGrounded();

        if (jumpRequested)
        {
            jumpRequested = false;
            if (isGrounded)
            {
                rb.velocity = new Vector2(h * moveSpeed, jumpForce);
                airJumps = maxAirJumps;
                isGrounded = false;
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
        Vector2 origin = (Vector2)transform.position + new Vector2(0f, 0.1f);
        int n = Physics2D.Raycast(origin, Vector2.down, filter, hits, 0.7f);
        for (int i = 0; i < n; i++)
        {
            if (hits[i].collider != null && hits[i].collider.attachedRigidbody != rb)
                return true;
        }
        // 射线偶尔会被墙边遮挡/漏判时，用物理接触法线兜底：只有朝上的接触才算着地
        return Time.time - lastGroundContactTime < 0.1f;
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
        Dead = true;
        sr.sprite = PixelArt.player_hit;   // 受击：皱眉吃痛单帧
        rb.velocity = Vector2.zero;
        rb.simulated = false;
    }

    public void StopForWin()
    {
        Frozen = true;
        jumpRequested = false;
        rb.velocity = new Vector2(0f, rb.velocity.y);
    }

    // 2P：倒下 1 秒后回到起点复活
    public void RespawnAt(Vector3 pos)
    {
        Dead = false;
        Frozen = false;
        jumpRequested = false;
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
        if (Dead) return;
        if (other.GetComponent<Hazard>() != null)
        {
            GameManager.Instance.OnPlayerDeath(PlayerIndex);
        }
        else if (other.GetComponent<Collectible>() != null)
        {
            GameManager.Instance.OnCoinCollected(PlayerIndex, other.gameObject);
        }
        else if (other.GetComponent<GoalTrigger>() != null)
        {
            GameManager.Instance.OnReachGoal(PlayerIndex);
        }
    }
}
