using System.Collections;
using UnityEngine;

public class EnemyMovement : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] float moveSpeed = 5f;
    [SerializeField] float flipCooldown = 0.25f;

    [Header("Combate")]
    [SerializeField] private int damage = 10;
    [SerializeField] int maxHealth = 1;
    [SerializeField] int scoreOnDeath = 10;
    [SerializeField] float hurtStun = 0.35f;
    [SerializeField] Vector2 hurtKnockback = new Vector2(5f, 8f);
    [SerializeField] float hurtboxScale = 0.85f;
    [SerializeField] Color hitColor = new Color(1f, 0.35f, 0.35f);

    Rigidbody2D myRB;
    Animator myAnimator;
    CapsuleCollider2D body;
    SpriteRenderer sprite;
    Collider2D hurtbox;
    int health;
    int groundMask;
    float stunUntil;
    float nextFlipTime;
    bool dead;

    public bool IsDead => dead;

    void Awake()
    {
        myRB = GetComponent<Rigidbody2D>();
        myAnimator = GetComponent<Animator>();
        body = GetComponent<CapsuleCollider2D>();
        sprite = GetComponent<SpriteRenderer>();
        health = maxHealth;
        groundMask = LayerMask.GetMask("Ground");

        // El antiguo sensor de bordes (trigger) se sustituye por raycasts.
        var edgeSensor = GetComponent<BoxCollider2D>();
        if (edgeSensor != null) { edgeSensor.enabled = false; }
        CreateHurtbox();
    }

    void Start()
    {
        // El jugador atraviesa físicamente al enemigo; el daño lo decide la hurtbox.
        var player = FindAnyObjectByType<PlayerMovement>();
        if (player != null)
        {
            foreach (var c in player.GetComponents<Collider2D>()) { Physics2D.IgnoreCollision(body, c); }
        }
        ApplyFacing();
    }

    void CreateHurtbox()
    {
        var go = new GameObject("Hurtbox");
        go.layer = gameObject.layer;
        go.tag = gameObject.tag;
        go.transform.SetParent(transform, false);
        var cap = go.AddComponent<CapsuleCollider2D>();
        cap.isTrigger = true;
        cap.direction = body.direction;
        cap.size = body.size * hurtboxScale;
        cap.offset = body.offset;
        hurtbox = cap;
    }

    void FixedUpdate()
    {
        if (dead || Time.time < stunUntil) { return; }

        if (Time.time >= nextFlipTime && (WallAhead() || !GroundAhead()))
        {
            moveSpeed = -moveSpeed;
            nextFlipTime = Time.time + flipCooldown;
            ApplyFacing();
        }
        myRB.linearVelocity = new Vector2(moveSpeed, myRB.linearVelocityY);
    }

    float Dir => Mathf.Sign(moveSpeed);

    bool GroundAhead()
    {
        Bounds b = body.bounds;
        Vector2 origin = new Vector2(b.center.x + Dir * (b.extents.x + 0.1f), b.min.y + 0.2f);
        return Physics2D.Raycast(origin, Vector2.down, 0.8f, groundMask);
    }

    bool WallAhead()
    {
        Bounds b = body.bounds;
        return Physics2D.Raycast(b.center, new Vector2(Dir, 0f), b.extents.x + 0.15f, groundMask);
    }

    void ApplyFacing()
    {
        Vector3 s = transform.localScale;
        transform.localScale = new Vector3(Mathf.Abs(s.x) * Dir, s.y, s.z);
    }

    public int SendDamage()
    {
        return damage;
    }

    public void TakeHit(int amount, Vector2 sourcePosition)
    {
        if (dead) { return; }
        health -= amount;
        StartCoroutine(Flash());

        float away = Mathf.Sign(transform.position.x - sourcePosition.x);
        GameFX.Sparks(hurtbox.bounds.center, new Color(1f, 0.9f, 0.5f));

        if (health <= 0) { Die(away); return; }

        stunUntil = Time.time + hurtStun;
        myAnimator.SetTrigger("Hurt");
        myRB.linearVelocity = new Vector2(away * hurtKnockback.x, hurtKnockback.y);
    }

    void Die(float away)
    {
        dead = true;
        hurtbox.enabled = false;
        myAnimator.SetTrigger("Die");
        myRB.linearVelocity = new Vector2(away * hurtKnockback.x * 0.5f, hurtKnockback.y);
        var session = FindAnyObjectByType<Gamesession>();
        if (session != null) { session.AddToScore(scoreOnDeath); }
        GameFX.Dust(body.bounds.center, 14);
        Destroy(gameObject, 0.9f);
    }

    IEnumerator Flash()
    {
        sprite.color = hitColor;
        yield return new WaitForSeconds(0.1f);
        sprite.color = Color.white;
    }

    void OnDrawGizmosSelected()
    {
        if (body == null) { body = GetComponent<CapsuleCollider2D>(); }
        if (body == null) { return; }
        Bounds b = body.bounds;
        float d = Mathf.Sign(moveSpeed);
        Gizmos.color = Color.yellow;
        Vector3 o = new Vector3(b.center.x + d * (b.extents.x + 0.1f), b.min.y + 0.2f);
        Gizmos.DrawLine(o, o + Vector3.down * 0.8f);
        Gizmos.DrawLine(b.center, b.center + new Vector3(d * (b.extents.x + 0.15f), 0f));
    }
}
