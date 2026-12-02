using UnityEngine;

[DefaultExecutionOrder(120)]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform player;
    [SerializeField] private Transform hoop;
    [SerializeField] private Transform scoreboard;
    [SerializeField] private float sideDistance = 19f;
    [SerializeField] private float height = 8.5f;
    [SerializeField] private float smoothSpeed = 4f;
    [SerializeField] private float scoreboardLookWeight = 0.2f;
    [SerializeField] private float shakeStrength = 0.15f;
    [SerializeField, Range(0f, 0.6f)] private float ballLookWeight = 0.34f;

    private BallController ball;
    private Vector3 smoothedPosition;
    private Vector3 smoothedFocus;
    private float impactDuration;
    private float impactElapsed;

    public void SetCourtFraming(float distance, float elevation, float boardWeight)
    {
        sideDistance = distance;
        height = elevation;
        scoreboardLookWeight = boardWeight;
    }

    void Start()
    {
        ball = GameManager.instance.Ball;
        smoothedFocus = GetFocus();
        smoothedPosition = GetPosition(smoothedFocus);
        ApplyPose(Vector3.zero);
    }

    void LateUpdate()
    {
        if (Time.timeScale == 0f)
        {
            impactElapsed = impactDuration;
            ApplyPose(Vector3.zero);
            return;
        }

        float dt = Time.unscaledDeltaTime;
        float response = 1f - Mathf.Exp(-smoothSpeed * dt);
        Vector3 focus = GetFocus();
        smoothedFocus = Vector3.Lerp(smoothedFocus, focus, response);
        smoothedPosition = Vector3.Lerp(smoothedPosition, GetPosition(focus), response);
        ApplyPose(GetImpact(dt));
    }

    private Vector3 GetFocus()
    {
        Vector3 playerPoint = player.position + Vector3.up * 1.2f;
        Vector3 focus = (playerPoint + hoop.position) * 0.5f;
        if (scoreboard != null)
            focus = Vector3.Lerp(focus, scoreboard.position + Vector3.up * 1.1f, scoreboardLookWeight);

        if (ball != null)
        {
            Vector3 ballPoint = ball.transform.position;
            Transform holder = ball.GetHolder();
            if (holder != null)
                ballPoint = holder.position + Vector3.up * 1.25f;

            Vector3 influence = ballPoint - focus;
            influence.y = Mathf.Clamp(influence.y, -0.75f, 2.3f);
            focus += Vector3.ClampMagnitude(influence, 5f) * ballLookWeight;
        }

        return focus;
    }

    private Vector3 GetPosition(Vector3 focus) => new Vector3(sideDistance, height, focus.z);

    private void ApplyPose(Vector3 impact)
    {
        Quaternion aim = Quaternion.LookRotation(smoothedFocus - smoothedPosition);
        transform.SetPositionAndRotation(smoothedPosition + impact, aim);
    }

    private Vector3 GetImpact(float dt)
    {
        if (impactElapsed >= impactDuration)
            return Vector3.zero;

        impactElapsed = Mathf.Min(impactDuration, impactElapsed + dt);
        float progress = impactElapsed / impactDuration;
        float envelope = Mathf.Sin(progress * Mathf.PI) * (1f - progress);
        float beat = progress * Mathf.PI * 3f;
        return (Vector3.up * Mathf.Sin(beat) + transform.right * (0.3f * Mathf.Sin(beat * 1.41f)))
            * (shakeStrength * envelope);
    }

    public void Shake(float time)
    {
        impactDuration = Mathf.Max(0f, time);
        impactElapsed = 0f;
    }
}
