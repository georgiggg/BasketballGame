using UnityEngine;

[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(20)]
public class OpponentAI : MonoBehaviour
{
    [SerializeField] private BallController ball;
    [SerializeField] private Transform player;
    [SerializeField] private Transform rim;
    [SerializeField] private Transform clearSpot;
    [SerializeField] private Animator animator;
    [SerializeField] private float moveSpeed = 4.5f;
    [SerializeField] private float closeShotChance = 0.55f;
    [SerializeField] private float farShotChance = 0.4f;
    [SerializeField] private float stealChance = 0.08f;
    [SerializeField] private float blockChance = 0.3f;
    [SerializeField] private float windupTime = 0.5f;
    [SerializeField] private float flightTime = 1.2f;
    [SerializeField] private float acceleration = 21f;
    [SerializeField] private float turnSpeed = 690f;
    [SerializeField] private float pickupReach = 1.2f;
    [SerializeField] private float guardDistance = 1.25f;
    [SerializeField] private float reactionTime = 0.22f;
    [SerializeField] private float contestReactionTime = 0.085f;
    [SerializeField] private float stealReach = 1.25f;
    [SerializeField] private float courtHalfWidth = 8.1f;
    [SerializeField] private float baselineBehindRim = 2.7f;
    [SerializeField] private float farBoundaryPadding = 5.08f;

    private enum Action { None, Shot, Dunk, Steal, Contest, Recover }

    private static readonly int Speed = Animator.StringToHash("Speed");
    private static readonly int HasBall = Animator.StringToHash("HasBall");
    private static readonly int Shoot = Animator.StringToHash("Shoot");
    private static readonly int ContestPose = Animator.StringToHash("Base Layer.Shoot");
    private static readonly int Dunk = Animator.StringToHash("Dunk");

    private CharacterController controller;
    private PlayerMovement playerMovement;
    private PlayerShooting playerShooting;
    private Transform previousHolder;
    private Vector3 velocity;
    private Vector3 targetVelocity;
    private Vector3 courtForward;
    private Vector3 courtSide;
    private Vector3 attackTarget;
    private float courtLength;
    private float verticalSpeed;
    private float attackRadius;
    private float laneSide;
    private float decisionAt;
    private float attackDeadline;
    private float reactAt;
    private float nextStealAt;
    private float nextContestAt;
    private float contestAt = float.PositiveInfinity;
    private float actionStartedAt;
    private float actionEndsAt;
    private Vector3 dunkStart;
    private Vector3 dunkDrive;
    private bool dunkTravel;
    private bool clearedLastFrame;
    private bool changedLane;
    private bool sawCommit;
    private Action action;
    private float worldGravity = 1f;
    private float worldSpeed = 1f;
    private float worldGrip = 1f;

    public void SetWorld(float gravityScale, float speedScale, float grip)
    {
        worldGravity = gravityScale;
        worldSpeed = speedScale;
        worldGrip = grip;
    }

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerMovement = player.GetComponent<PlayerMovement>();
        playerShooting = player.GetComponent<PlayerShooting>();
        Vector3 toCheckSpot = Flat(clearSpot.position - rim.position);
        courtForward = toCheckSpot.normalized;
        courtSide = Vector3.Cross(Vector3.up, courtForward);
        courtLength = toCheckSpot.magnitude + farBoundaryPadding;
    }

    void Update()
    {
        GameManager match = GameManager.instance;
        Transform holder = ball.GetHolder();
        animator.SetBool(HasBall, holder == transform);
        if (match == null || !match.IsBallLive() || !controller.enabled)
            return;

        targetVelocity = Vector3.zero;
        if (holder != previousHolder)
            OnPossessionChanged(holder);

        if (action != Action.None)
            UpdateAction(holder);

        if (action == Action.None && Time.time >= reactAt)
        {
            if (holder == transform)
                Attack(match);
            else if (holder == player)
                Defend(match);
            else
                ChaseBall();
        }

        Move();
    }

    private void OnPossessionChanged(Transform holder)
    {
        if (action != Action.Recover || (holder != null && holder != transform))
        {
            action = Action.None;
            dunkTravel = false;
        }

        previousHolder = holder;
        reactAt = Time.time + reactionTime * Random.Range(0.8f, 1.25f);
        contestAt = float.PositiveInfinity;
        sawCommit = false;
        clearedLastFrame = false;
        if (holder == transform)
        {
            ChooseOpenLane();
            attackDeadline = Time.time + 6f;
        }
        else if (holder == player)
        {
            nextStealAt = Mathf.Max(nextStealAt, Time.time + Random.Range(0.6f, 1.1f));
        }
        else
        {
            ChooseOpenLane();
        }
    }

    private void ChaseBall()
    {
        Vector3 ballPosition = ball.transform.position;
        Vector3 offset = ballPosition - transform.position;
        float lead = Mathf.Clamp(Flat(offset).magnitude / (moveSpeed + 2f), 0f, 0.42f);
        Vector3 projectedPosition = ballPosition + Flat(ball.Velocity) * lead;
        MoveTowards(AvoidDefender(projectedPosition), moveSpeed * 1.12f, 0.2f);
        ball.TryPickUp(transform, pickupReach);
    }

    private void Attack(GameManager match)
    {
        if (!ball.isCleared)
        {
            Vector3 clearTarget = rim.position + LaneDirection(laneSide * 0.42f) * (match.ArcDistance + 0.7f);
            MoveTowards(AvoidDefender(clearTarget), moveSpeed, 0.17f);
            return;
        }

        if (!clearedLastFrame)
        {
            clearedLastFrame = true;
            ChooseAttack(match.ArcDistance);
        }

        float distance = match.DistanceToRim(transform.position);
        float defenderDistance = Flat(player.position - transform.position).magnitude;
        if (distance < 0.55f)
        {
            decisionAt = 0f;
            MoveTowards(AvoidDefender(attackTarget), moveSpeed, 0.32f);
            return;
        }

        bool settled = Flat(attackTarget - transform.position).sqrMagnitude < 0.62f * 0.62f;
        bool openNearRim = distance > 0.65f && distance < 1.48f && defenderDistance > 1.5f;
        if (settled || openNearRim || Time.time >= attackDeadline)
        {
            Vector3 towardRim = Flat(rim.position - transform.position);
            Face(towardRim);
            if (decisionAt <= 0f)
                decisionAt = Time.time + windupTime * Random.Range(0.65f, 1.1f);

            if (Time.time < decisionAt || !controller.isGrounded || towardRim.sqrMagnitude < 0.05f
                || Vector3.Dot(transform.forward, towardRim.normalized) < 0.9f)
                return;

            if (defenderDistance < 1.35f && !changedLane && Time.time + 1f < attackDeadline)
            {
                laneSide = -laneSide;
                attackRadius = Mathf.Max(attackRadius, 3.25f);
                attackTarget = rim.position + LaneDirection(laneSide * 0.52f) * attackRadius;
                decisionAt = 0f;
                changedLane = true;
                return;
            }

            bool dunk = openNearRim && Vector3.Dot(towardRim.normalized, -courtForward) > 0.4f;
            if (ball.TryBeginGather(transform, dunk))
                BeginShot(dunk, towardRim);
            return;
        }

        decisionAt = 0f;
        MoveTowards(AvoidDefender(attackTarget), moveSpeed, 0.32f);
    }

    private void ChooseAttack(float arcDistance)
    {
        ChooseOpenLane();
        float look = Random.value;
        if (look < 0.35f)
            attackRadius = Random.Range(1.05f, 1.32f);
        else if (look < 0.82f)
            attackRadius = Random.Range(3.2f, Mathf.Max(3.3f, arcDistance - 1.2f));
        else
            attackRadius = arcDistance + 0.7f;

        attackTarget = rim.position + LaneDirection(laneSide * Random.Range(0.24f, 0.54f)) * attackRadius;
        decisionAt = 0f;
        changedLane = false;
        attackDeadline = Time.time + 5.6f;
    }

    private void ChooseOpenLane()
    {
        float defenderSide = Vector3.Dot(player.position - transform.position, courtSide);
        laneSide = Mathf.Abs(defenderSide) > 0.25f ? -Mathf.Sign(defenderSide) : (Random.value < 0.5f ? -1f : 1f);
    }

    private Vector3 LaneDirection(float side) => (courtForward + courtSide * side).normalized;

    private Vector3 AvoidDefender(Vector3 target)
    {
        Vector3 toTarget = Flat(target - transform.position);
        Vector3 toPlayer = Flat(player.position - transform.position);
        if (toPlayer.sqrMagnitude < 1.65f * 1.65f && Vector3.Dot(toTarget.normalized, toPlayer.normalized) > 0.75f)
        {
            Vector3 lateral = Vector3.Cross(Vector3.up, toTarget.normalized);
            float side = Vector3.Dot(toPlayer, lateral);
            float evadeSide = Mathf.Abs(side) > 0.18f ? -Mathf.Sign(side) : laneSide;
            return transform.position + lateral * evadeSide * 1.5f + toTarget.normalized * 0.55f;
        }
        return target;
    }

    private void BeginShot(bool dunk, Vector3 towardRim)
    {
        action = dunk ? Action.Dunk : Action.Shot;
        actionStartedAt = Time.time;
        animator.SetTrigger(dunk ? Dunk : Shoot);
        if (dunk)
        {
            velocity = Vector3.zero;
            dunkStart = transform.position;
            dunkDrive = towardRim.normalized * Mathf.Max(0f, towardRim.magnitude - 0.52f);
            dunkTravel = true;
        }
    }

    void LateUpdate()
    {
        if ((action != Action.Shot && action != Action.Dunk) || !GameManager.instance.IsBallLive())
            return;

        bool dunk = action == Action.Dunk;
        int state = dunk ? Dunk : Shoot;
        float releaseFrame = dunk ? 0.37f : 0.30f;
        float fallbackTime = dunk ? 0.38f : 0.23f;
        AnimatorStateInfo pose = animator.GetCurrentAnimatorStateInfo(0);
        if (animator.IsInTransition(0) && pose.shortNameHash != state)
            pose = animator.GetNextAnimatorStateInfo(0);

        if ((pose.shortNameHash == state && pose.normalizedTime >= releaseFrame)
            || Time.time - actionStartedAt >= fallbackTime)
            ReleaseShot(dunk);
    }

    private void ReleaseShot(bool dunk)
    {
        if (ball.GetHolder() != transform)
            return;

        GameManager match = GameManager.instance;
        float distance = match.DistanceToRim(transform.position);
        float pressure = Mathf.InverseLerp(2.15f, 0.85f, Flat(player.position - transform.position).magnitude);
        float range = Mathf.InverseLerp(2f, match.ArcDistance + 1f, distance);
        float chance = Mathf.Lerp(closeShotChance, farShotChance, range) * Mathf.Lerp(1f, 0.55f, pressure);
        bool goodRelease = dunk || Random.value < chance;
        Vector3 target = rim.position;
        float duration = Mathf.Lerp(flightTime * 0.63f, flightTime, range);
        if (dunk)
        {
            // Send the ball through the plane with downward velocity from the animated hand.
            target.y -= 0.23f;
            duration = 0.18f;
        }
        else if (!goodRelease)
        {
            Vector3 direction = Flat(rim.position - transform.position).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, direction) * (Random.value < 0.5f ? -1f : 1f);
            target += side * Random.Range(0.15f, 0.5f) + direction * Random.Range(-0.66f, 0.66f);
        }

        Transform blocker = playerMovement.CanBlock(transform.position) ? player : null;
        bool released = ball.TryShoot(transform, target, duration, goodRelease, blocker);
        if (released && blocker != null)
        {
            match.ShowMessage("BLOCKED");
            match.PlayStealSound();
        }
        else if (!released)
        {
            ball.CancelGather(transform);
        }

        action = Action.Recover;
        actionEndsAt = actionStartedAt + (dunk ? 0.75f : 0.42f);
    }

    private void Defend(GameManager match)
    {
        Vector3 toPlayer = Flat(player.position - transform.position);
        Vector3 toRim = Flat(rim.position - player.position).normalized;
        Vector3 predicted = Flat(playerMovement.PlanarVelocity) * 0.12f;
        Vector3 guardSpot = player.position + Vector3.ClampMagnitude(predicted, 0.5f) + toRim * guardDistance;
        MoveTowards(guardSpot, moveSpeed, 0.15f, false);
        Face(toPlayer);

        bool committed = playerShooting.IsShotCommitted;
        if (committed && !sawCommit && Time.time >= nextContestAt && CanContest(player.position, 1.75f))
        {
            nextContestAt = Time.time + 1.1f;
            if (Random.value < blockChance)
                contestAt = Time.time + contestReactionTime;
        }

        sawCommit = committed;
        if (committed && Time.time >= contestAt && controller.isGrounded && CanContest(player.position, 1.72f))
        {
            contestAt = float.PositiveInfinity;
            animator.CrossFadeInFixedTime(ContestPose, 0.04f, 0, 0.075f);
            verticalSpeed = 3.9f;
            targetVelocity = Vector3.zero;
            action = Action.Contest;
            actionStartedAt = Time.time;
            actionEndsAt = Time.time + 0.42f;
            return;
        }

        if (!committed)
            contestAt = float.PositiveInfinity;

        if (!committed && Time.time >= nextStealAt && toPlayer.sqrMagnitude < stealReach * stealReach
            && match.DistanceToRim(player.position) < match.ArcDistance && IsFacing(toPlayer, 0.7f))
        {
            nextStealAt = Time.time + Random.Range(1.7f, 2.6f);
            if (Random.value < stealChance)
            {
                action = Action.Steal;
                actionStartedAt = Time.time;
                actionEndsAt = Time.time + 0.22f;
                targetVelocity = Vector3.zero;
            }
        }
    }

    private void UpdateAction(Transform holder)
    {
        if (action == Action.Steal)
        {
            Vector3 toPlayer = Flat(player.position - transform.position);
            Face(toPlayer);
            if (Time.time >= actionStartedAt + 0.09f && holder == player)
                targetVelocity = toPlayer.normalized * 2.2f;

            if (Time.time >= actionEndsAt)
            {
                if (holder == player && toPlayer.sqrMagnitude < stealReach * stealReach && IsFacing(toPlayer, 0.7f)
                    && ball.TrySteal(player, transform))
                {
                    GameManager.instance.ShowMessage("STOLEN");
                    GameManager.instance.PlayStealSound();
                }
                action = Action.Recover;
                actionEndsAt = Time.time + 0.24f;
                targetVelocity = Vector3.zero;
            }
        }
        else if ((action == Action.Contest || action == Action.Recover) && Time.time >= actionEndsAt)
        {
            action = Action.None;
        }
    }

    public bool TryBlock(Vector3 shooterPosition)
    {
        float jumpAge = Time.time - actionStartedAt;
        return action == Action.Contest && jumpAge >= 0.025f && jumpAge <= 0.26f
            && !controller.isGrounded && CanContest(shooterPosition, 1.56f);
    }

    private bool CanContest(Vector3 shooterPosition, float reach)
    {
        Vector3 toShooter = Flat(shooterPosition - transform.position);
        Vector3 shotDirection = Flat(rim.position - shooterPosition).normalized;
        return toShooter.sqrMagnitude <= reach * reach
            && Vector3.Dot(-toShooter.normalized, shotDirection) > 0.2f && IsFacing(toShooter, 0.55f);
    }

    private void MoveTowards(Vector3 destination, float speed, float stoppingDistance, bool faceTravel = true)
    {
        Vector3 offset = Flat(destination - rim.position);
        float side = Mathf.Clamp(Vector3.Dot(offset, courtSide), -courtHalfWidth, courtHalfWidth);
        float forward = Mathf.Clamp(Vector3.Dot(offset, courtForward), -baselineBehindRim, courtLength);
        Vector3 direction = Flat(rim.position + courtSide * side + courtForward * forward - transform.position);
        float distance = direction.magnitude;
        if (distance <= stoppingDistance)
            return;

        float topSpeed = speed * worldSpeed;
        float grip = acceleration * worldGrip;
        targetVelocity = direction.normalized * Mathf.Min(topSpeed, Mathf.Sqrt(2f * grip * (distance - stoppingDistance)));
        if (faceTravel)
            Face(direction);
    }

    private void Move()
    {
        float dt = Time.deltaTime;
        Vector3 previousPosition = transform.position;
        if (dunkTravel)
        {
            float elapsed = Time.time - actionStartedAt;
            float height = elapsed < 0.30f
                ? Mathf.SmoothStep(0f, 0.76f, elapsed / 0.30f)
                : Mathf.SmoothStep(0.76f, 0f, (elapsed - 0.30f) / 0.40f);
            Vector3 pose = dunkStart + dunkDrive * Mathf.SmoothStep(0f, 1f, elapsed / 0.30f) + Vector3.up * height;
            controller.Move(pose - transform.position);
            dunkTravel = elapsed < 0.7f;
        }
        else
        {
            velocity = Vector3.MoveTowards(velocity, targetVelocity, acceleration * worldGrip * dt);
            float newVerticalSpeed = verticalSpeed - 20f * worldGravity * dt;
            Vector3 displacement = velocity * dt + Vector3.up * (0.5f * (verticalSpeed + newVerticalSpeed) * dt);
            CollisionFlags collisions = controller.Move(displacement);
            verticalSpeed = newVerticalSpeed;
            if ((collisions & CollisionFlags.Below) != 0 && verticalSpeed <= 0f)
                verticalSpeed = -2f;
            else if ((collisions & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
                verticalSpeed = 0f;
        }

        float actualSpeed = dt > 0f ? Flat(transform.position - previousPosition).magnitude / dt : 0f;
        animator.SetFloat(Speed, actualSpeed, 0.07f, dt);
    }

    private void Face(Vector3 direction)
    {
        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), turnSpeed * Time.deltaTime);
    }

    private bool IsFacing(Vector3 direction, float threshold) => Vector3.Dot(transform.forward, direction.normalized) >= threshold;

    private static Vector3 Flat(Vector3 vector) => Vector3.ProjectOnPlane(vector, Vector3.up);

    public void ResetMotion()
    {
        action = Action.None;
        previousHolder = null;
        dunkTravel = sawCommit = clearedLastFrame = false;
        verticalSpeed = 0f;
        velocity = targetVelocity = Vector3.zero;
        contestAt = float.PositiveInfinity;
        nextStealAt = nextContestAt = 0f;
        animator.SetFloat(Speed, 0f);
        animator.ResetTrigger(Shoot);
        animator.ResetTrigger(Dunk);
    }
}
