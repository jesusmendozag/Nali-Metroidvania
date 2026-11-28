using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Movimiento")]
    [SerializeField] float runSpeed = 15f;
    [SerializeField] float acceleration = 140f;
    [SerializeField] float deceleration = 180f;
    [SerializeField] float airControl = 0.75f;

    [Header("Salto")]
    [SerializeField] float jumpSpeed = 30f;
    [SerializeField] float coyoteTime = 0.1f;
    [SerializeField] float jumpBuffer = 0.12f;
    [SerializeField] float jumpCutMultiplier = 0.5f;
    [SerializeField] float fallGravityMultiplier = 1.6f;
    [SerializeField] float maxFallSpeed = 45f;
    [SerializeField] float stompBounce = 22f;

    [Header("Muerte")]
    [SerializeField] float deathKick = 20f;
    [SerializeField] float loadDelay = 2f;

    [Header("Ataque")]
    [SerializeField] Transform attackPoint;
    [SerializeField] float attackRadius = 0.9f;
    [SerializeField] LayerMask enemyLayer;
    [SerializeField] int attackDamage = 1;
    [SerializeField] float attackHitDelay = 0.12f;
    [SerializeField] float attackDuration = 0.35f;
    [SerializeField] float attackMoveMultiplier = 0.3f;

    [Header("Daño")]
    [SerializeField] float hurtDuration = 0.3f;
    [SerializeField] float invulnerabilityTime = 1f;
    [SerializeField] Vector2 knockback = new Vector2(10f, 14f);

    //Cache
    Rigidbody2D myRB;
    Collider2D myBodyCollider;
    Animator myAnimator;
    SpriteRenderer mySprite;
    InputAction jumpAction;
    int groundMask;

    //Animator parameters
    static readonly int PLAYER_JUMPING = Animator.StringToHash("Jumping");
    static readonly int PLAYER_RUNNING = Animator.StringToHash("Running");
    static readonly int PLAYER_VELY = Animator.StringToHash("VelY");
    static readonly int PLAYER_DYING = Animator.StringToHash("Dying");
    static readonly int PLAYER_ATTACK = Animator.StringToHash("Attack");
    static readonly int PLAYER_HURT = Animator.StringToHash("Hurt");

    //Checkers
    Vector2 moveInput;
    bool isAlive = true;
    bool isAttacking;
    bool isHurt;
    bool isInvulnerable;
    bool isGrounded;
    bool isJumping;
    float lastGroundedTime = -10f;
    float lastJumpPressedTime = -10f;
    float stompGraceUntil;
    float lastAirVelY;
    int facing = 1;
    Vector2 squash = Vector2.one;
    public bool abilityOcelote = false;
    NahualAbilities abilities;

    // API para habilidades y escenas
    public bool IsGrounded => isGrounded;
    public bool CanAct => isAlive && !isHurt && !frozen;
    public int Facing => facing;
    public Transform AttackPoint => attackPoint;
    public void PlayAttack() { myAnimator.SetTrigger(PLAYER_ATTACK); }

    // Quita o devuelve el control (escenas animadas, curación)
    public void SetControl(bool on)
    {
        frozen = !on;
        isInvulnerable = !on;
        if (!on) { moveInput = Vector2.zero; myRB.linearVelocity = new Vector2(0f, myRB.linearVelocityY); }
        var playerInput = GetComponent<PlayerInput>();
        if (playerInput != null) { playerInput.enabled = on; }
    }

    void Start()
    {
        myRB = GetComponent<Rigidbody2D>();
        myBodyCollider = GetComponent<CapsuleCollider2D>();
        if (myBodyCollider == null) { myBodyCollider = GetComponent<Collider2D>(); }
        myAnimator = GetComponent<Animator>();
        mySprite = GetComponent<SpriteRenderer>();
        groundMask = LayerMask.GetMask("Ground");
        if (enemyLayer.value == 0) { enemyLayer = LayerMask.GetMask("Enemy"); }
        var playerInput = GetComponent<PlayerInput>();
        if (playerInput != null) { jumpAction = playerInput.actions["Jump"]; }
        facing = transform.localScale.x < 0 ? -1 : 1;
        abilities = GetComponent<NahualAbilities>();

        // Reaparecer en el último punto de control
        if (Checkpoint.TryGet(out Vector3 spawn))
        {
            transform.position = spawn + Vector3.up * 0.1f;
            foreach (var cam in FindObjectsByType<Unity.Cinemachine.CinemachineCamera>(FindObjectsSortMode.None)) { cam.PreviousStateIsValid = false; }
        }
    }

    bool frozen;

    // Detiene el control (p. ej. al completar el nivel).
    public void Freeze()
    {
        frozen = true;
        moveInput = Vector2.zero;
        isInvulnerable = true;
        var playerInput = GetComponent<PlayerInput>();
        if (playerInput != null) { playerInput.enabled = false; }
    }

    void Update()
    {
        if (!isAlive) { return; }
        if (frozen) { CheckGround(); UpdateSquash(); UpdateAnimator(); return; }

        CheckGround();
        TryConsumeJump();
        VariableJump();
        UpdateFacing();
        UpdateSquash();
        UpdateAnimator();
    }

    void FixedUpdate()
    {
        if (!isAlive) { return; }
        if (!isHurt) { Run(); }

        // Caída más pesada = salto con mejor sensación
        myRB.gravityScale = myRB.linearVelocityY < 0f ? fallGravityMultiplier : 1f;
        if (myRB.linearVelocityY < -maxFallSpeed) { myRB.linearVelocityY = -maxFallSpeed; }
    }

    void OnMove(InputValue value)
    {
        if (!isAlive) { return; }
        moveInput = value.Get<Vector2>();
    }

    void Run()
    {
        float speedFactor = isAttacking ? attackMoveMultiplier : 1f;
        float target = moveInput.x * runSpeed * speedFactor;
        float rate = Mathf.Abs(target) > 0.01f ? acceleration : deceleration;
        if (!isGrounded) { rate *= airControl; }
        float vx = Mathf.MoveTowards(myRB.linearVelocityX, target, rate * Time.fixedDeltaTime);
        myRB.linearVelocity = new Vector2(vx, myRB.linearVelocityY);
    }

    void CheckGround()
    {
        Bounds b = myBodyCollider.bounds;
        bool wasGrounded = isGrounded;
        isGrounded = Physics2D.OverlapBox(new Vector2(b.center.x, b.min.y), new Vector2(b.size.x * 0.8f, 0.12f), 0f, groundMask)
                     && myRB.linearVelocityY < 0.5f;

        if (isGrounded)
        {
            lastGroundedTime = Time.time;
            isJumping = false;
            if (!wasGrounded && lastAirVelY < -15f) { Land(); }
        }
        else
        {
            lastAirVelY = myRB.linearVelocityY;
        }
    }

    void Land()
    {
        squash = new Vector2(1.25f, 0.78f);
        GameFX.Dust(new Vector2(transform.position.x, myBodyCollider.bounds.min.y), 8);
    }

    void OnJump(InputValue value)
    {
        if (!value.isPressed || PauseMenu.IsPaused || frozen || !isAlive || isHurt) { return; }
        bool canGroundJump = Time.time - lastGroundedTime <= coyoteTime;
        // Doble salto del Quetzal: solo en el aire
        if (!canGroundJump && !isGrounded && abilities != null && abilities.TryAirJump())
        {
            myRB.linearVelocity = new Vector2(myRB.linearVelocityX, jumpSpeed * 0.95f);
            isJumping = true;
            squash = new Vector2(0.75f, 1.25f);
            myAnimator.Play("Rise", 0, 0f);
            return;
        }
        lastJumpPressedTime = Time.time;
    }

    void TryConsumeJump()
    {
        if (isHurt || isJumping) { return; }
        bool buffered = Time.time - lastJumpPressedTime <= jumpBuffer;
        bool canJump = Time.time - lastGroundedTime <= coyoteTime;
        if (!buffered || !canJump) { return; }

        lastJumpPressedTime = -10f;
        lastGroundedTime = -10f;
        isJumping = true;
        isGrounded = false;
        myRB.linearVelocity = new Vector2(myRB.linearVelocityX, jumpSpeed);
        squash = new Vector2(0.8f, 1.2f);
        GameFX.Dust(new Vector2(transform.position.x, myBodyCollider.bounds.min.y), 5);
    }

    void VariableJump()
    {
        // Soltar el botón corta el salto: saltos cortos o largos según cuánto se mantenga.
        if (isJumping && myRB.linearVelocityY > 0f && jumpAction != null && !jumpAction.IsPressed())
        {
            myRB.linearVelocityY *= jumpCutMultiplier;
            isJumping = false;
        }
    }

    void OnAttack(InputValue value)
    {
        if (!isAlive || isAttacking || isHurt || frozen || PauseMenu.IsPaused || !NahualAbilities.HasWeapon) { return; }
        if (value.isPressed)
        {
            StartCoroutine(AttackProcess());
        }
    }

    IEnumerator AttackProcess()
    {
        isAttacking = true;
        myAnimator.SetTrigger(PLAYER_ATTACK);

        yield return new WaitForSeconds(attackHitDelay);

        // Si nos golpearon durante el wind-up, se cancela el golpe
        if (!isHurt && isAlive && attackPoint != null)
        {
            bool hitSomething = false;
            var already = new System.Collections.Generic.HashSet<EnemyMovement>();
            foreach (Collider2D hit in Physics2D.OverlapCircleAll(attackPoint.position, attackRadius, enemyLayer))
            {
                var enemy = hit.GetComponentInParent<EnemyMovement>();
                if (enemy == null || enemy.IsDead || !already.Add(enemy)) { continue; }
                enemy.TakeHit(attackDamage, transform.position);
                if (abilities != null) { abilities.OnEnemyHit(); }
                hitSomething = true;
            }
            if (hitSomething) { GameFX.HitStop(0.06f); GameFX.Shake(0.4f); }
        }

        yield return new WaitForSeconds(Mathf.Max(0f, attackDuration - attackHitDelay));
        isAttacking = false;
    }

    public void TakeDamage(int amount, Vector2 sourcePosition)
    {
        if (!isAlive || isInvulnerable) { return; }
        if (abilities != null && abilities.TryParry(sourcePosition)) { return; }   // Armadillo

        FindAnyObjectByType<Gamesession>().RemoveHealth(amount);
        GameFX.Shake(0.8f);
        GameFX.HitStop(0.08f);

        if (!isAlive) { return; }

        StartCoroutine(HurtProcess(sourcePosition));
    }

    IEnumerator HurtProcess(Vector2 sourcePosition)
    {
        isHurt = true;
        isInvulnerable = true;
        isAttacking = false;
        isJumping = false;
        myAnimator.SetTrigger(PLAYER_HURT);

        float direction = Mathf.Sign(transform.position.x - sourcePosition.x);
        myRB.linearVelocity = new Vector2(direction * knockback.x, knockback.y);

        yield return new WaitForSeconds(hurtDuration);
        isHurt = false;

        // Parpadeo durante la invulnerabilidad
        float end = Time.time + Mathf.Max(0f, invulnerabilityTime - hurtDuration);
        while (Time.time < end)
        {
            mySprite.enabled = !mySprite.enabled;
            yield return new WaitForSeconds(0.07f);
        }
        mySprite.enabled = true;
        isInvulnerable = false;
    }

    void UpdateAnimator()
    {
        myAnimator.SetBool(PLAYER_RUNNING, Mathf.Abs(moveInput.x) > 0.1f && Mathf.Abs(myRB.linearVelocityX) > 0.5f);
        myAnimator.SetBool(PLAYER_JUMPING, !isGrounded);
        myAnimator.SetFloat(PLAYER_VELY, myRB.linearVelocityY);
    }

    void UpdateFacing()
    {
        if (isHurt || isAttacking) { return; } // no voltear al ser empujado o durante el golpe
        if (moveInput.x > 0.1f) { facing = 1; }
        else if (moveInput.x < -0.1f) { facing = -1; }
    }

    void UpdateSquash()
    {
        squash = Vector2.MoveTowards(squash, Vector2.one, 3f * Time.deltaTime);
        transform.localScale = new Vector3(facing * squash.x, squash.y, 1f);
    }

    public void Die()
    {
        if (!isAlive) { return; }

        StopAllCoroutines();
        StartCoroutine(DieProcess());
    }

    void OnTriggerEnter2D(Collider2D other) { HandleEnemyContact(other); }
    void OnTriggerStay2D(Collider2D other) { HandleEnemyContact(other); }

    void HandleEnemyContact(Collider2D other)
    {
        if (!isAlive || Time.time < stompGraceUntil) { return; }
        var enemy = other.GetComponentInParent<EnemyMovement>();
        if (enemy == null || enemy.IsDead) { return; }

        bool falling = myRB.linearVelocityY < 0.1f;
        bool above = myBodyCollider.bounds.min.y > other.bounds.center.y;
        if (falling && above)
        {
            // Pisotón: daña al enemigo y rebota (más alto si se mantiene saltar)
            enemy.TakeHit(1, transform.position);
            bool held = jumpAction != null && jumpAction.IsPressed();
            myRB.linearVelocityY = held ? jumpSpeed : stompBounce;
            isJumping = held;
            squash = new Vector2(0.85f, 1.15f);
            stompGraceUntil = Time.time + 0.2f;
            GameFX.HitStop(0.04f);
            GameFX.Shake(0.3f);
        }
        else
        {
            TakeDamage(enemy.SendDamage(), other.bounds.center);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (attackPoint == null) { return; }
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(attackPoint.position, attackRadius);
    }

    IEnumerator DieProcess()
    {
        isAlive = false;
        mySprite.enabled = true;
        myRB.gravityScale = 1f;

        myAnimator.SetBool(PLAYER_JUMPING, false);
        myAnimator.SetBool(PLAYER_RUNNING, false);

        myAnimator.SetTrigger(PLAYER_DYING);
        myRB.linearVelocity = new Vector2(0f, deathKick);
        GameFX.Shake(1.2f);

        // Apagar los colliders para que caiga por el vacío
        foreach (var c in GetComponents<Collider2D>()) { c.enabled = false; }

        yield return new WaitForSeconds(loadDelay);
        int currentSceneIndex = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
        UnityEngine.SceneManagement.SceneManager.LoadScene(currentSceneIndex);
    }
}
