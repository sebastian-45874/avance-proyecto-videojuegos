using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[RequireComponent(typeof(Rigidbody2D), typeof(Animator), typeof(SpriteRenderer))]
public sealed class ChasquiMovement : MonoBehaviour
{
    [SerializeField, Min(0)] float speed = 3.5f;
    public float SpeedMultiplier { get; set; } = 1f;
    Rigidbody2D body;
    Animator animator;
    SpriteRenderer sprite;
    Vector2 movement, touchInput;
    bool touchActive;
    bool preferHorizontal;

    string direction = "Down", state;
    ChasquiSpriteSet arenaSprites;
    Vector2 previousPosition;
    internal const float SpearWindup = .12f;
    float walkDistance, attackUntil, attackRelease, attackRecover;
    int facing, attackFacing;
    internal int DisplayedFacing => Time.time < attackUntil ? attackFacing : facing;
    internal bool IsWalking { get; private set; }
    internal float WalkCycle => walkDistance / (.34f * 4f);

    internal void UseArenaSprites(ChasquiSpriteSet sprites)
    {
        if (sprites == null) return;
        arenaSprites = sprites;
        previousPosition = body.position;
        animator.enabled = false;
        sprite.sprite = sprites.Pose(0, 0);
    }

    public void ShowAttack(Vector2 aim)
    {
        if (arenaSprites == null) return;
        attackFacing = ChasquiSpriteSet.Facing(aim);
        attackRelease = attackRecover = Time.time;
        attackUntil = Time.time + .18f;
    }
    internal void ShowWoundUpThrow(Vector2 aim)
    {
        attackFacing = ChasquiSpriteSet.Facing(aim);
        attackRelease = Time.time + SpearWindup;
        attackRecover = attackRelease + .12f;
        attackUntil = attackRecover + .10f;
    }
    void Awake() { body = GetComponent<Rigidbody2D>(); animator = GetComponent<Animator>(); sprite = GetComponent<SpriteRenderer>(); }
    // A future touch joystick can provide input without changing the movement logic.
    public void SetTouchInput(Vector2 value) { touchActive = true; touchInput = Vector2.ClampMagnitude(value, 1); }
    public void ReleaseTouchInput() { touchActive = false; touchInput = Vector2.zero; }
    void Update()
    {
        Vector2 input = touchActive ? touchInput : ReadKeyboard();
        movement = input.sqrMagnitude < .04f ? Vector2.zero :
            (Mathf.Abs(input.x) > Mathf.Abs(input.y) || (preferHorizontal && Mathf.Abs(input.x) == Mathf.Abs(input.y))) ? new Vector2(Mathf.Sign(input.x), 0) : new Vector2(0, Mathf.Sign(input.y));
        if (arenaSprites != null)
        {
            if (movement != Vector2.zero) facing = ChasquiSpriteSet.Facing(movement);
            return;
        }
        if (movement != Vector2.zero)
            direction = movement.x > 0 ? "Right" : movement.x < 0 ? "Left" : movement.y > 0 ? "Up" : "Down";
        string next = direction + (movement == Vector2.zero ? "_Idle" : "_Walk");
        if (next != state) { animator.Play(next, 0, 0); state = next; }
    }
    Vector2 ReadKeyboard()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return Vector2.zero;
        if (k.aKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame ||
            k.leftArrowKey.wasPressedThisFrame || k.rightArrowKey.wasPressedThisFrame)
            preferHorizontal = true;
        if (k.wKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame ||
            k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame)
            preferHorizontal = false;
        return new Vector2((k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0),
            (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0));
#elif ENABLE_LEGACY_INPUT_MANAGER
        return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#else
        return Vector2.zero;
#endif
    }
    void FixedUpdate()
    {
        if (arenaSprites != null)
        {
            float travel = Vector2.Distance(body.position, previousPosition);
            previousPosition = body.position;
            IsWalking = movement != Vector2.zero && travel > .003f && travel < .5f;
            walkDistance = IsWalking ? Mathf.Repeat(walkDistance + travel, .34f * 4f) : 0f;
            sprite.sprite = Time.time < attackUntil ? arenaSprites.Pose(attackFacing,
                Time.time < attackRelease ? 2 : Time.time < attackRecover || attackRecover == attackRelease ? 3 : 0) :
                IsWalking ? arenaSprites.Walking(facing, walkDistance, .34f) : arenaSprites.Pose(facing, 0);
        }
        body.linearVelocity = movement * speed * SpeedMultiplier;
    }
    void LateUpdate() { sprite.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 10); }
    void OnApplicationFocus(bool focused) { if (!focused) Stop(); }
    void OnDisable() { Stop(); }
    public void Stop() { movement = touchInput = Vector2.zero; touchActive = false; IsWalking = false; if (body != null) body.linearVelocity = Vector2.zero; }
}

