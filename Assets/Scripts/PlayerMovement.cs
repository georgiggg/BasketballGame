using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(10)]
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float walkSpeed = 5f;
    [SerializeField] private float sprintSpeed = 8f;
    [SerializeField] private float jumpHeight = 1f;
    [SerializeField] private float gravity = 20f;
    [SerializeField] private float turnSpeed = 720f;
    [SerializeField] private float acceleration = 32f;
    [SerializeField] private float deceleration = 42f;
    [SerializeField] private float airControl = 0.55f;
    [SerializeField] private float jumpBuffer = 0.1f;
    [SerializeField] private float groundGrace = 0.075f;
    [SerializeField] private float blockReach = 1.45f;
    [SerializeField] private float crossoverDistance = 0.8f;
    [SerializeField] private float crossoverForwardCarry = 0.28f;
    [SerializeField] private float crossoverDuration = 0.18f;
    [SerializeField] private float crossoverLoadDistance = 0.12f;
    [SerializeField] private float crossoverLoadTime = 0.035f;
    [SerializeField] private Animator animator;

    private static readonly int Speed = Animator.StringToHash("Speed");
    private static readonly int HandsUp = Animator.StringToHash("Shoot");

    private CharacterController controller;
    private Transform cameraTransform;
    private Transform jumpTarget;
    private PlayerShooting shooting;
    private BallController ball;
    private Vector3 currentVelocity;
    private float verticalSpeed;
    private float jumpAt = float.NegativeInfinity;
    private float jumpBufferedUntil = float.NegativeInfinity;
    private float groundedUntil = float.NegativeInfinity;
    private float dribbleHandSide = 1f;
    private float crossoverSide;
    private float moveElapsed;
    private float moveDuration;
    private bool moveNeedsBall;
    private bool hasFocus = true;
    private Vector3 moveDirection;
    private Vector3 moveForward;
    private Vector3 moveOffset;

    // set by the court: low gravity in space, slow underwater, slippery on ice
    private float worldGravity = 1f;
    private float worldSpeed = 1f;
    private float worldGrip = 1f;

    public float DribbleHandSide => dribbleHandSide;
    public float CrossoverTargetSide => crossoverSide;
    public bool IsCrossoverActive { get; private set; }
    public float CrossoverProgress { get; private set; }
    public Vector3 PlanarVelocity { get; private set; }

    private bool IsSpecialMoveActive => moveDuration > 0f;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        shooting = GetComponent<PlayerShooting>();
        if (animator == null)
            animator = GetComponentInChildren<Animator>();
    }

    public void SetWorld(float gravityScale, float speedScale, float grip)
    {
        worldGravity = gravityScale;
        worldSpeed = speedScale;
        worldGrip = grip;
    }

    void Start()
    {
        Camera gameplayCamera = Camera.main;
        cameraTransform = gameplayCamera != null ? gameplayCamera.transform : null;
        ball = GameManager.instance.Ball;
    }

    void Update()
    {
        GameManager match = GameManager.instance;
        if (match == null || !match.IsBallLive() || !controller.enabled)
            return;

        bool shotLocked = shooting != null && shooting.IsShotCharging;
        if (shooting != null && shooting.IsDunking)
        {
            CancelSpecialMove();
            currentVelocity = PlanarVelocity = Vector3.zero;
            jumpAt = jumpBufferedUntil = groundedUntil = float.NegativeInfinity;
            jumpTarget = null;
            verticalSpeed = 0f;
            animator.SetFloat(Speed, 0f);
            return;
        }

        if (IsSpecialMoveActive && (moveNeedsBall ? !HasBall() || shotLocked : !shotLocked))
            CancelSpecialMove();

        Keyboard keyboard = hasFocus && !MenuManager.BlocksGameplayInput ? Keyboard.current : null;
        if (!shotLocked && keyboard != null)
        {
            if (keyboard.qKey.wasPressedThisFrame)
                TryCrossover(-1f);
            else if (keyboard.eKey.wasPressedThisFrame)
                TryCrossover(1f);
            else if (keyboard.cKey.wasPressedThisFrame)
                TryStepBack();

            if (keyboard.spaceKey.wasPressedThisFrame)
                jumpBufferedUntil = Time.time + jumpBuffer;
        }
        else
        {
            jumpBufferedUntil = float.NegativeInfinity;
        }

        float dt = Time.deltaTime;
        Vector3 input = shotLocked || IsSpecialMoveActive ? Vector3.zero : ReadDirection(keyboard);
        bool sprinting = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        Vector3 targetVelocity = input * (sprinting ? sprintSpeed : walkSpeed) * worldSpeed;
        float accelerationRate = Vector3.Dot(currentVelocity, targetVelocity) < currentVelocity.sqrMagnitude
            ? deceleration : acceleration;
        accelerationRate *= worldGrip;
        currentVelocity = Vector3.MoveTowards(currentVelocity, targetVelocity,
            accelerationRate * (controller.isGrounded || shotLocked ? 1f : airControl) * dt);

        UpdateJump(!IsSpecialMoveActive && !shotLocked);
        Vector3 facing = !shotLocked && jumpTarget != null && Time.time - jumpAt < 0.46f
            ? Vector3.ProjectOnPlane(jumpTarget.position - transform.position, Vector3.up) : input;
        if (facing.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(facing), turnSpeed * dt);

        Vector3 displacement = IsSpecialMoveActive ? AdvanceSpecialMove(dt) : currentVelocity * dt;
        float nextVerticalSpeed = verticalSpeed - gravity * worldGravity * dt;
        displacement.y = 0.5f * (verticalSpeed + nextVerticalSpeed) * dt;

        Vector3 previousPosition = transform.position;
        CollisionFlags collisions = controller.Move(displacement);
        verticalSpeed = nextVerticalSpeed;
        if ((collisions & CollisionFlags.Below) != 0 && verticalSpeed <= 0f)
        {
            verticalSpeed = -2f;
            groundedUntil = Time.time + groundGrace;
        }
        else if ((collisions & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
        {
            verticalSpeed = 0f;
        }

        PlanarVelocity = dt > 0f ? Vector3.ProjectOnPlane(transform.position - previousPosition, Vector3.up) / dt : Vector3.zero;
        animator.SetFloat(Speed, Mathf.Min(PlanarVelocity.magnitude, sprintSpeed), 0.055f, dt);
    }

    private Vector3 ReadDirection(Keyboard keyboard)
    {
        if (keyboard == null)
            return Vector3.zero;

        float horizontal = (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f);
        float forward = (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f);
        Vector3 cameraRight = cameraTransform != null
            ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized : Vector3.right;
        Vector3 cameraForward = Vector3.Cross(cameraRight, Vector3.up);
        return Vector3.ClampMagnitude(cameraRight * horizontal + cameraForward * forward, 1f);
    }

    private void UpdateJump(bool canJump)
    {
        if (!canJump || Time.time > jumpBufferedUntil || Time.time > groundedUntil)
            return;

        verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
        jumpAt = Time.time;
        jumpBufferedUntil = groundedUntil = float.NegativeInfinity;
        jumpTarget = null;
        Transform holder = ball != null ? ball.GetHolder() : null;
        if (holder == null || holder == transform)
            return;

        Vector3 toHolder = Vector3.ProjectOnPlane(holder.position - transform.position, Vector3.up);
        if (toHolder.sqrMagnitude > (blockReach + 0.35f) * (blockReach + 0.35f))
            return;

        jumpTarget = holder;
        animator.SetTrigger(HandsUp);
    }

    public bool CanBlock(Vector3 shooterPosition)
    {
        float jumpAge = Time.time - jumpAt;
        if (controller.isGrounded || jumpAge < 0.11f || jumpAge > 0.46f)
            return false;

        Vector3 toShooter = Vector3.ProjectOnPlane(shooterPosition - transform.position, Vector3.up);
        Vector3 toRim = Vector3.ProjectOnPlane(GameManager.instance.Rim.position - shooterPosition, Vector3.up);
        return toShooter.sqrMagnitude <= blockReach * blockReach
            && Vector3.Dot(transform.forward, toShooter.normalized) >= 0.35f
            && Vector3.Dot(-toShooter.normalized, toRim.normalized) >= 0.15f;
    }

    public bool TryCrossover(float side)
    {
        if (!CanStartHandle())
            return false;

        crossoverSide = Mathf.Sign(side);
        IsCrossoverActive = true;
        BeginSpecialMove(transform.right * crossoverSide, crossoverDuration, true);
        return true;
    }

    public bool TryStepBack()
    {
        if (!CanStartHandle())
            return false;

        BeginSpecialMove(-transform.forward, 0.2f, true);
        return true;
    }

    public void PlayFadeawayGather(float distance, float duration)
    {
        if (!IsSpecialMoveActive && controller.isGrounded && duration > 0f)
            BeginSpecialMove(-transform.forward * distance, duration, false);
    }

    private void BeginSpecialMove(Vector3 direction, float duration, bool needsBall)
    {
        moveDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
        moveForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        moveDuration = Mathf.Max(0.01f, duration);
        moveElapsed = 0f;
        moveOffset = currentVelocity = Vector3.zero;
        moveNeedsBall = needsBall;
    }

    private Vector3 AdvanceSpecialMove(float dt)
    {
        moveElapsed = Mathf.Min(moveElapsed + dt, moveDuration);
        float t = moveElapsed / moveDuration;
        Vector3 offset = moveDirection * Mathf.SmoothStep(0f, 1f, t);

        if (IsCrossoverActive)
        {
            CrossoverProgress = t;
            float loadEnd = Mathf.Clamp(crossoverLoadTime / moveDuration, 0.01f, 0.9f);
            float attackT = Mathf.InverseLerp(loadEnd, 1f, t);
            float lateral = t < loadEnd
                ? -crossoverLoadDistance * Mathf.SmoothStep(0f, 1f, t / loadEnd)
                : Mathf.SmoothStep(-crossoverLoadDistance, crossoverDistance, attackT);
            offset = moveDirection * lateral + moveForward * Mathf.SmoothStep(0f, crossoverForwardCarry, attackT);
        }

        Vector3 displacement = offset - moveOffset;
        moveOffset = offset;
        if (moveElapsed >= moveDuration)
        {
            if (IsCrossoverActive)
                dribbleHandSide = crossoverSide;
            CancelSpecialMove();
        }

        return displacement;
    }

    private void CancelSpecialMove()
    {
        moveDuration = CrossoverProgress = 0f;
        IsCrossoverActive = moveNeedsBall = false;
    }

    private bool CanStartHandle()
    {
        return HasBall() && !IsSpecialMoveActive && controller.isGrounded
            && GameManager.instance.IsBallLive() && (shooting == null || !shooting.IsShotCharging);
    }

    private bool HasBall() => ball != null && ball.GetHolder() == transform;

    void OnApplicationFocus(bool focus)
    {
        hasFocus = focus;
        if (!focus)
            jumpBufferedUntil = float.NegativeInfinity;
    }

    public void ResetMotion()
    {
        CancelSpecialMove();
        currentVelocity = PlanarVelocity = Vector3.zero;
        verticalSpeed = 0f;
        jumpAt = jumpBufferedUntil = groundedUntil = float.NegativeInfinity;
        jumpTarget = null;
        animator.ResetTrigger(HandsUp);
        animator.SetFloat(Speed, 0f);
    }
}
