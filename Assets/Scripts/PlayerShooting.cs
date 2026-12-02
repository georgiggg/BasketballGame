using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public class PlayerShooting : MonoBehaviour
{
    [SerializeField] private BallController ball;
    [SerializeField] private Transform rim;
    [SerializeField] private OpponentAI opponent;
    [SerializeField] private Animator animator;
    [SerializeField] private Slider shotMeter;
    [SerializeField] private RectTransform greenZone;
    [SerializeField] private float pickupDistance = 1.2f;
    [SerializeField] private float dunkDistance = 2f;
    [SerializeField] private float meterStartSpeed = 1f;
    [SerializeField] private float meterSpeedUp = 1.3f;
    [SerializeField] private float maxSpeedMultiplier = 2.5f;
    [SerializeField] private float maxChargeTime = 10f;
    [SerializeField] private float greenStart = 0.7f;
    [SerializeField] private float greenEnd = 0.85f;
    [SerializeField] private float closeShotDistance = 2f;
    [SerializeField] private float farShotDistance = 10f;
    [SerializeField] private float farGreenWidth = 0.105f;
    [SerializeField] private float farMeterSpeedMultiplier = 1.48f;
    [SerializeField] private float facingTolerance = 45f;
    [SerializeField] private float autoFaceTurnSpeed = 240f;
    [SerializeField] private float autoFaceReleaseTolerance = 4f;
    [SerializeField] private float flightTime = 1.2f;
    [SerializeField] private float layupDistance = 4f;
    [SerializeField] private float layupFlightTime = 0.8f;
    [SerializeField] private float fadeawayGreenMultiplier = 0.78f;
    [SerializeField] private float fadeawayGatherDistance = 0.19f;
    [SerializeField] private float fadeawayGatherDuration = 0.16f;
    [SerializeField] private float dunkLift = 0.65f;
    [SerializeField] private float dunkFootOffset = 0.57f;
    [SerializeField] private float recoveryTime = 0.24f;

    private enum ShotState { Idle, Charging, Turning, Shooting, Dunking, Recovering }
    private enum ReleaseGrade { Early, Perfect, Late }

    private static readonly int ShootState = Animator.StringToHash("Shoot");
    private static readonly int DunkState = Animator.StringToHash("Dunk");
    private static readonly int ShootAnimation = Animator.StringToHash("Base Layer.Shoot");
    private static readonly int DunkAnimation = Animator.StringToHash("Base Layer.Dunk");

    private ShotState state;
    private ReleaseGrade grade;
    private ButtonControl chargeButton;
    private PlayerMovement movement;
    private CharacterController controller;
    private bool inputArmed = true;
    private bool hasFocus = true;
    private bool fadeaway;
    private bool dunkReleased;
    private float chargeStarted;
    private float stateStarted;
    private float meterScale;
    private float windowStart;
    private float windowEnd;
    private float releaseValue;
    private Vector3 dunkStart;
    private Vector3 dunkDestination;

    public bool IsShotCharging => state != ShotState.Idle;
    public bool IsShotCommitted => state == ShotState.Shooting || (state == ShotState.Dunking && !dunkReleased);
    public bool IsDunking => state == ShotState.Dunking;

    void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        controller = GetComponent<CharacterController>();
        ShowMeter(false);
    }

    void Update()
    {
        GameManager match = GameManager.instance;
        bool ownsBall = ball.GetHolder() == transform;
        animator.SetBool("HasBall", ownsBall);
        if (match == null || !match.IsBallLive() || MenuManager.BlocksGameplayInput || !hasFocus)
        {
            CancelShot();
            inputArmed = false;
            return;
        }

        if (!ownsBall)
        {
            if (state == ShotState.Charging || state == ShotState.Turning || state == ShotState.Shooting
                || (state == ShotState.Dunking && !dunkReleased))
            {
                CancelShot();
                inputArmed = false;
            }
            ball.TryPickUp(transform, pickupDistance);
        }

        Keyboard keyboard = Keyboard.current;
        ButtonControl key = keyboard?.jKey;
        ButtonControl mouse = Mouse.current?.leftButton;
        if (!inputArmed && key?.isPressed != true && mouse?.isPressed != true)
        {
            inputArmed = true;
            return;
        }

        switch (state)
        {
            case ShotState.Idle when ownsBall && inputArmed:
                if (key?.wasPressedThisFrame == true)
                {
                    BeginCharge(key);
                }
                else if (mouse?.wasPressedThisFrame == true && EventSystem.current?.IsPointerOverGameObject() != true)
                {
                    BeginCharge(mouse);
                }
                break;
            case ShotState.Charging:
                UpdateCharge();
                break;
            case ShotState.Turning:
                FaceRim();
                if (IsAlignedWithRim() || Time.time - stateStarted > 0.29f)
                {
                    CommitShot();
                }
                break;
            case ShotState.Recovering:
                if (Time.time - stateStarted >= recoveryTime)
                {
                    state = ShotState.Idle;
                }
                break;
        }
    }

    void LateUpdate()
    {
        if (!IsShotCommitted && !IsDunking)
        {
            return;
        }
        if (!hasFocus || !GameManager.instance.IsBallLive() || MenuManager.BlocksGameplayInput)
        {
            CancelShot();
            return;
        }
        if (state == ShotState.Shooting && TryReadAnimation(ShootState, out float shotProgress) && shotProgress >= 0.32f)
        {
            ReleaseShot(false);
            state = ShotState.Recovering;
            stateStarted = Time.time;
        }
        else if (state == ShotState.Dunking && TryReadAnimation(DunkState, out float dunkProgress))
        {
            UpdateDunk(dunkProgress);
        }
        else if (Time.time - stateStarted > 0.9f)
        {
            CancelShot();
        }
    }

    void BeginCharge(ButtonControl button)
    {
        Vector3 toRim = ToRim();
        float distance = toRim.magnitude;
        bool sprinting = Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);
        if (sprinting && controller.isGrounded && distance >= 0.72f && distance <= dunkDistance
            && Vector3.Dot(-toRim.normalized, rim.forward) > 0.22f && ball.TryBeginGather(transform, true))
        {
            dunkStart = transform.position;
            dunkDestination = rim.position - toRim.normalized * dunkFootOffset;
            dunkDestination.y = dunkStart.y;
            dunkReleased = false;
            transform.rotation = Quaternion.LookRotation(toRim);
            animator.ResetTrigger(DunkState);
            animator.CrossFadeInFixedTime(DunkAnimation, 0.05f, 0, 0f);
            state = ShotState.Dunking;
            stateStarted = Time.time;
            return;
        }

        chargeButton = button;
        chargeStarted = Time.time;
        state = ShotState.Charging;
        fadeaway = toRim.sqrMagnitude > 0.001f && Vector3.Angle(transform.forward, toRim) > facingTolerance;
        float range = Mathf.InverseLerp(closeShotDistance, farShotDistance, distance);
        float width = Mathf.Lerp(greenEnd - greenStart, farGreenWidth, range);
        if (fadeaway)
        {
            width *= fadeawayGreenMultiplier;
        }
        float center = (greenStart + greenEnd) * 0.5f;
        windowStart = Mathf.Clamp01(center - width * 0.5f);
        windowEnd = Mathf.Clamp01(center + width * 0.5f);
        meterScale = Mathf.Lerp(1f, farMeterSpeedMultiplier, range);
        if (greenZone != null)
        {
            greenZone.anchorMin = new Vector2(windowStart, 0f);
            greenZone.anchorMax = new Vector2(windowEnd, 1f);
        }
        SetMeter(0f);
        ShowMeter(true);
        if (button.wasReleasedThisFrame)
        {
            UpdateCharge();
        }
    }

    void UpdateCharge()
    {
        FaceRim();
        float elapsed = Time.time - chargeStarted;
        float value = MeterAt(elapsed);
        SetMeter(value);
        if (chargeButton.wasReleasedThisFrame)
        {
            releaseValue = value;
            grade = value < windowStart ? ReleaseGrade.Early : value > windowEnd ? ReleaseGrade.Late : ReleaseGrade.Perfect;
            chargeButton = null;
            if (IsAlignedWithRim())
            {
                CommitShot();
            }
            else
            {
                state = ShotState.Turning;
                stateStarted = Time.time;
            }
        }
        else if (!chargeButton.isPressed || elapsed >= maxChargeTime)
        {
            CancelShot();
            inputArmed = false;
        }
    }

    float MeterAt(float elapsed)
    {
        float speed = Mathf.Max(0.05f, meterStartSpeed);
        float cap = speed * Mathf.Max(1f, maxSpeedMultiplier);
        float span = 1f / (speed * Mathf.Max(0.05f, meterScale));
        bool rising = true;
        while (elapsed >= span && speed < cap && meterSpeedUp > 1.001f)
        {
            elapsed -= span;
            rising = !rising;
            speed = Mathf.Min(cap, speed * meterSpeedUp);
            span = 1f / (speed * Mathf.Max(0.05f, meterScale));
        }

        float phase = Mathf.Repeat(elapsed / span + (rising ? 0f : 1f), 2f);
        return 1f - Mathf.Abs(phase - 1f);
    }

    void CommitShot()
    {
        if (!ball.TryBeginGather(transform))
        {
            CancelShot();
            return;
        }
        animator.ResetTrigger(ShootState);
        animator.CrossFadeInFixedTime(ShootAnimation, 0.05f, 0, 0f);
        state = ShotState.Shooting;
        stateStarted = Time.time;
        if (fadeaway)
        {
            movement?.PlayFadeawayGather(fadeawayGatherDistance, fadeawayGatherDuration);
        }
    }

    void UpdateDunk(float progress)
    {
        float drive = Mathf.SmoothStep(0f, 1f, progress / 0.38f);
        float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.10f, 0.36f, progress));
        float fall = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.43f, 0.93f, progress));
        Vector3 target = Vector3.Lerp(dunkStart, dunkDestination, drive);
        target.y += (rise - fall) * dunkLift;
        controller.Move(target - transform.position);
        if (!dunkReleased && progress >= 0.37f)
        {
            dunkReleased = true;
            ReleaseShot(true);
        }
        if (progress >= 0.96f)
        {
            state = ShotState.Recovering;
            stateStarted = Time.time - recoveryTime * 0.6f;
        }
    }

    void ReleaseShot(bool dunk)
    {
        ShowMeter(false);
        float distance = ToRim().magnitude;
        Vector3 start = ball.GetReleasePosition(transform);
        Vector3 target = rim.position;
        float duration = Mathf.Lerp(layupFlightTime, flightTime, Mathf.InverseLerp(layupDistance * 0.65f, farShotDistance, distance));
        if (dunk)
        {
            duration = start.y >= rim.position.y + 0.18f ? 0.14f : 0.57f;
        }
        else if (grade != ReleaseGrade.Perfect)
        {
            float error = grade == ReleaseGrade.Early
                ? Mathf.InverseLerp(windowStart, 0f, releaseValue)
                : Mathf.InverseLerp(windowEnd, 1f, releaseValue);
            Vector3 direction = Vector3.ProjectOnPlane(rim.position - start, Vector3.up).normalized;
            float spread = Mathf.Lerp(0.19f, Mathf.Lerp(0.65f, 1.05f, distance / farShotDistance), error);
            target += direction * (grade == ReleaseGrade.Early ? -spread : spread);
        }

        bool blocked = opponent != null && opponent.TryBlock(transform.position);
        bool perfect = dunk || grade == ReleaseGrade.Perfect;
        if (ball.TryShoot(transform, target, duration, perfect, blocked ? opponent.transform : null))
        {
            GameManager match = GameManager.instance;
            if (blocked)
            {
                match.ShowMessage("BLOCKED");
                match.PlayStealSound();
            }
            else
            {
                match.ShowMessage(dunk ? "DUNK" : grade.ToString().ToUpperInvariant());
            }
        }
    }

    bool TryReadAnimation(int stateHash, out float progress)
    {
        if (animator.IsInTransition(0))
        {
            AnimatorStateInfo next = animator.GetNextAnimatorStateInfo(0);
            if (next.shortNameHash == stateHash)
            {
                progress = next.normalizedTime;
                return true;
            }
        }
        AnimatorStateInfo active = animator.GetCurrentAnimatorStateInfo(0);
        progress = active.normalizedTime;
        return active.shortNameHash == stateHash;
    }

    Vector3 ToRim() => Vector3.ProjectOnPlane(rim.position - transform.position, Vector3.up);

    bool IsAlignedWithRim()
    {
        Vector3 toRim = ToRim();
        return toRim.sqrMagnitude < 0.001f || Vector3.Angle(transform.forward, toRim) <= autoFaceReleaseTolerance;
    }

    void FaceRim()
    {
        Vector3 toRim = ToRim();
        if (toRim.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toRim), autoFaceTurnSpeed * Time.deltaTime);
        }
    }

    public void ResetForCheck()
    {
        CancelShot();
        inputArmed = false;
    }

    void CancelShot()
    {
        if (state == ShotState.Idle)
        {
            return;
        }
        if (ball != null)
        {
            ball.CancelGather(transform);
        }
        animator.ResetTrigger(ShootState);
        animator.ResetTrigger(DunkState);
        state = ShotState.Idle;
        chargeButton = null;
        ShowMeter(false);
    }

    void OnApplicationFocus(bool focus)
    {
        hasFocus = focus;
        if (!focus)
        {
            ResetForCheck();
        }
    }

    void OnDisable() => CancelShot();

    void SetMeter(float value)
    {
        if (shotMeter != null)
        {
            shotMeter.SetValueWithoutNotify(value);
        }
    }

    void ShowMeter(bool show)
    {
        if (shotMeter != null)
        {
            shotMeter.gameObject.SetActive(show);
        }
    }
}
