using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
[DefaultExecutionOrder(150)]
public class BallController : MonoBehaviour
{
    [SerializeField] private float dribbleSpeed = 8f;
    [SerializeField] private float dribbleHeight = 0.9f;
    [SerializeField] private Color goodTrailColor = new Color(1f, 0.8f, 0.3f);
    [SerializeField] private Color missTrailColor = new Color(0.8f, 0.85f, 1f);
    [SerializeField] private AudioClip bounceSound;
    [SerializeField] private AudioClip backboardSound;
    [SerializeField] private AudioClip rimSound;
    [SerializeField] private AudioClip dribbleSound;
    [SerializeField] private float pickupDelay = 0.28f;
    [SerializeField] private float shooterPickupDelay = 0.72f;
    [SerializeField] private float maxPickupSpeed = 8.5f;
    [SerializeField] private float handBlendSeconds = 0.12f;
    [SerializeField] private float possessionProtection = 0.25f;

    public bool isCleared { get; private set; } = true;
    public Transform Shooter { get; private set; }
    public Vector3 ShotStart { get; private set; }
    public bool ShotWasCleared { get; private set; }
    public bool ShotHitHoopSurface { get; private set; }
    public bool CanScore { get; private set; }
    public int ShotSequence { get; private set; }
    public int PossessionSequence { get; private set; }
    public bool IsGathering => gathering;
    public Vector3 Velocity => holder == null ? body.linearVelocity : Vector3.zero;
    public Vector3 PhysicsPosition => body.position;
    public float Radius => sphere.radius * transform.lossyScale.x;

    private Rigidbody body;
    private SphereCollider sphere;
    private TrailRenderer trail;
    private AudioSource audioSource;
    private Transform holder;
    private Transform rightHand;
    private Transform leftHand;
    private Transform gatherHand;
    private PlayerMovement holderMovement;
    private bool gathering;
    private bool dunkGather;
    private float gatherStart;
    private float dribblePhase;
    private float pickupAt;
    private float shooterPickupAt;
    private float nextImpactSound;
    private float stealAt;
    private Transform pickupCandidate;
    private float bestPickupDistance;
    private Vector3 flightSample;

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        sphere = GetComponent<SphereCollider>();
        trail = GetComponent<TrailRenderer>();
        audioSource = GetComponent<AudioSource>();
        SetTrail(false);
    }

    void LateUpdate()
    {
        GameManager match = GameManager.instance;
        if (pickupCandidate != null && holder == null && match != null && match.IsBallLive())
        {
            bool needsClear = pickupCandidate != Shooter || !ShotWasCleared;
            Attach(pickupCandidate, !needsClear);
            if (needsClear && holder == match.Player)
            {
                match.ShowMessage("CLEAR THE BALL");
            }
        }
        pickupCandidate = null;

        if (holder == null || Time.deltaTime <= 0f)
        {
            return;
        }

        if (!gathering)
        {
            float speed = holderMovement != null && holderMovement.IsCrossoverActive ? 0.8f : 1f;
            dribblePhase += Time.deltaTime * dribbleSpeed * speed;
            if (dribblePhase >= Mathf.PI)
            {
                dribblePhase %= Mathf.PI;
                if (audioSource != null && dribbleSound != null)
                {
                    audioSource.PlayOneShot(dribbleSound, 0.34f);
                }
            }
        }
        SetHeldPosition(GetReleasePosition(holder));
    }

    public Transform GetHolder() => holder;

    public void GiveCheckBall(Transform newHolder)
    {
        Shooter = null;
        Attach(newHolder, true);
    }

    public void MarkCleared()
    {
        isCleared = true;
    }

    public void TryPickUp(Transform candidate, float reach)
    {
        GameManager match = GameManager.instance;
        if (holder != null || candidate == null || match == null || !match.IsBallLive()
            || Time.time < pickupAt || (candidate == Shooter && Time.time < shooterPickupAt)
            || body.linearVelocity.sqrMagnitude > maxPickupSpeed * maxPickupSpeed)
        {
            return;
        }

        float distance = (candidate.position + Vector3.up * 0.85f - body.position).sqrMagnitude;
        if (distance > reach * reach)
        {
            return;
        }

        if (pickupCandidate == null || distance < bestPickupDistance
            || (distance == bestPickupDistance && candidate == match.Player))
        {
            pickupCandidate = candidate;
            bestPickupDistance = distance;
        }
    }

    public bool TrySteal(Transform expectedHolder, Transform newHolder)
    {
        if (holder == null || holder != expectedHolder || newHolder == null || newHolder == holder
            || GameManager.instance == null || !GameManager.instance.IsBallLive() || Time.time < stealAt)
        {
            return false;
        }

        Shooter = null;
        Attach(newHolder, false);
        return true;
    }

    public bool TryBeginGather(Transform owner, bool dunk = false)
    {
        if (!OwnsLiveBall(owner) || gathering)
        {
            return false;
        }

        gathering = true;
        dunkGather = dunk;
        gatherHand = holderMovement != null && holderMovement.DribbleHandSide < 0f && !dunk ? leftHand : rightHand;
        gatherStart = Time.time;
        return true;
    }

    public void CancelGather(Transform owner)
    {
        if (holder == owner)
        {
            ClearGather();
        }
    }

    public Vector3 GetReleasePosition(Transform owner)
    {
        if (holder == null || owner != holder)
        {
            return body.position;
        }

        Vector3 dribble = DribblePosition();
        if (!gathering)
        {
            return dribble;
        }

        Vector3 grip = gatherHand != null
            ? gatherHand.position + owner.forward * (Radius * 0.85f)
            : owner.position + owner.forward * 0.38f + Vector3.up * (dunkGather ? 2.65f : 1.85f);
        grip.y = Mathf.Max(grip.y, owner.position.y + 0.22f);
        float blend = Mathf.SmoothStep(0f, 1f, (Time.time - gatherStart) / Mathf.Max(0.01f, handBlendSeconds));
        return Vector3.Lerp(dribble, grip, blend);
    }

    public bool TryShoot(Transform owner, Vector3 target, float flightTime, bool quality, Transform blocker = null)
    {
        if (!OwnsLiveBall(owner))
        {
            return false;
        }

        GameManager match = GameManager.instance;
        if (match.DistanceToRim(owner.position) > match.ArcDistance)
        {
            MarkCleared();
        }

        Vector3 start = GetReleasePosition(owner);
        ShotStart = owner.position;
        ShotWasCleared = isCleared;
        ShotHitHoopSurface = false;
        Shooter = owner;
        holder = null;
        holderMovement = null;
        ClearGather();
        pickupCandidate = null;
        pickupAt = Time.time + pickupDelay;
        shooterPickupAt = Time.time + shooterPickupDelay;
        CanScore = blocker == null;
        ShotSequence++;
        flightSample = start;

        SetHeldPosition(start);
        body.isKinematic = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        sphere.enabled = true;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        // in low gravity the ball stays in the air longer, so the arc keeps the same height
        float gravityScale = Physics.gravity.magnitude / 9.81f;
        float duration = Mathf.Max(0.08f, flightTime / Mathf.Sqrt(gravityScale));
        Vector3 velocity = (target - start) / duration - 0.5f * Physics.gravity * (duration + Time.fixedDeltaTime);
        if (blocker != null)
        {
            Vector3 deflection = start - blocker.position;
            deflection.y = 0f;
            Vector3 lateral = Vector3.ProjectOnPlane(velocity, Vector3.up).normalized;
            velocity = (deflection.normalized + lateral * 0.38f).normalized * 4.8f + Vector3.up * 0.65f;
            pickupAt = Time.time + 0.17f;
        }
        body.linearVelocity = velocity;
        body.angularVelocity = Vector3.Cross(Vector3.up, velocity.normalized) * (blocker == null ? 8f : -12f);

        if (trail != null)
        {
            trail.Clear();
            trail.startColor = quality && blocker == null ? goodTrailColor : missTrailColor;
            trail.endColor = trail.startColor;
            SetTrail(blocker == null);
        }
        return true;
    }

    public bool SampleShot(out Vector3 previous, out Vector3 current)
    {
        previous = flightSample;
        current = body.position;
        flightSample = current;
        return holder == null && CanScore;
    }

    public void InvalidateShot()
    {
        CanScore = false;
    }

    void Attach(Transform newHolder, bool cleared)
    {
        holder = newHolder;
        PossessionSequence++;
        stealAt = Time.time + possessionProtection;
        holderMovement = holder.GetComponent<PlayerMovement>();
        rightHand = FindHand(holder, "ArmRight");
        leftHand = FindHand(holder, "ArmLeft");
        isCleared = cleared;
        dribblePhase = Mathf.PI * 0.5f;
        InvalidateShot();
        ClearGather();
        pickupCandidate = null;
        if (!body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
        body.collisionDetectionMode = CollisionDetectionMode.Discrete;
        body.isKinematic = true;
        body.interpolation = RigidbodyInterpolation.None;
        sphere.enabled = false;
        SetTrail(false);
        if (trail != null)
        {
            trail.Clear();
        }
        SetHeldPosition(DribblePosition());
    }

    bool OwnsLiveBall(Transform owner)
    {
        return owner != null && owner == holder && GameManager.instance != null && GameManager.instance.IsBallLive();
    }

    Vector3 DribblePosition()
    {
        float handSide = holderMovement != null ? holderMovement.DribbleHandSide : 1f;
        float bounce = Mathf.Sin(dribblePhase);
        if (holderMovement != null && holderMovement.IsCrossoverActive)
        {
            float progress = Mathf.SmoothStep(0f, 1f, holderMovement.CrossoverProgress);
            handSide = Mathf.Lerp(handSide, holderMovement.CrossoverTargetSide, progress);
            bounce = Mathf.Lerp(bounce, 0.28f + Mathf.Sin(progress * Mathf.PI) * 0.38f, 0.70f);
        }

        Transform hand = handSide < 0f ? leftHand : rightHand;
        float floor = holder.position.y + Radius;
        float height = hand != null ? Mathf.Clamp(hand.position.y - floor + 0.1f, dribbleHeight * 0.75f, dribbleHeight * 1.25f) : dribbleHeight;
        Vector3 position = holder.position + holder.forward * 0.46f + holder.right * (handSide * 0.39f);
        position.y = floor + Mathf.Pow(Mathf.Max(0f, bounce), 0.72f) * height;
        return position;
    }

    void SetHeldPosition(Vector3 position)
    {
        body.position = position;
        transform.position = position;
    }

    void ClearGather()
    {
        gathering = false;
        gatherHand = null;
        dunkGather = false;
    }

    static Transform FindHand(Transform root, string arm)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
        {
            if (child.name == "Hand" && child.parent != null && child.parent.name == arm)
            {
                return child;
            }
        }
        return null;
    }

    void SetTrail(bool emitting)
    {
        if (trail != null)
        {
            trail.emitting = emitting;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        SetTrail(false);
        bool hitRim = collision.gameObject.name == "Rim Contact";
        bool hitBackboard = collision.gameObject.name == "Backboard";
        if (CanScore && (hitRim || hitBackboard))
        {
            ShotHitHoopSurface = true;
        }
        if (CanScore && body.position.y < 1f && collision.GetContact(0).normal.y > 0.6f)
        {
            InvalidateShot();
        }
        float speed = collision.relativeVelocity.magnitude;
        if (speed < 0.9f || Time.time < nextImpactSound || audioSource == null)
        {
            return;
        }

        nextImpactSound = Time.time + 0.055f;
        AudioClip clip = hitRim ? rimSound : hitBackboard ? backboardSound : bounceSound;
        if (clip != null)
        {
            audioSource.PlayOneShot(clip, Mathf.Lerp(0.12f, 0.72f, Mathf.InverseLerp(1f, 9f, speed)));
        }
    }
}
