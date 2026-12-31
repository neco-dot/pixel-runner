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

        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.UpArrow) ||
            (Input.GetMouseButtonDown(0) && !TouchControls.PointerOnButton) ||
            TouchControls.JumpPressed)
        {
            jumpRequested = true;
        }

        bool moving = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D) ||
                      Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow) ||
                      Mathf.Abs(TouchControls.Horizontal) > 0.01f;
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
            GameManager.Instance.OnPlayerDeath();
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
        float h = TouchControls.Horizontal;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) h -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) h += 1f;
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

    void OnTriggerEnter2D(Collider2D other)
    {
        if (Dead) return;
        if (other.GetComponent<Hazard>() != null)
        {
            GameManager.Instance.OnPlayerDeath();
        }
        else if (other.GetComponent<Collectible>() != null)
        {
            GameManager.Instance.OnCoinCollected(other.gameObject);
        }
        else if (other.GetComponent<GoalTrigger>() != null)
        {
            GameManager.Instance.OnReachGoal();
        }
    }
}
