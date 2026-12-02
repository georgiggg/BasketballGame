using UnityEngine;

[DefaultExecutionOrder(100)]
public class ShotClock : MonoBehaviour
{
    [SerializeField] private BallController ball;
    [SerializeField] private LedNumber clockBoard;
    [SerializeField] private float shotClockTime = 12f;

    private float timeLeft;
    private int possessionSequence = -1;
    private int shownSeconds = -1;

    void Start()
    {
        timeLeft = shotClockTime;
        Present();
    }

    void FixedUpdate()
    {
        GameManager match = GameManager.instance;
        if (match == null || !match.IsBallLive())
        {
            return;
        }

        if (possessionSequence != ball.PossessionSequence)
        {
            possessionSequence = ball.PossessionSequence;
            timeLeft = shotClockTime;
        }

        Transform holder = ball.GetHolder();
        if (holder != null)
        {
            timeLeft = Mathf.Max(0f, timeLeft - Time.fixedDeltaTime);
            if (timeLeft <= 0.0001f)
            {
                timeLeft = 0f;
                match.ShotClockViolation(holder);
            }
        }
        Present();
    }

    void Present()
    {
        int seconds = Mathf.CeilToInt(timeLeft);
        if (seconds == shownSeconds)
        {
            return;
        }
        shownSeconds = seconds;
        clockBoard?.Show(seconds);
    }
}
