using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    [SerializeField] private BallController ball;
    [SerializeField] private Transform player;
    [SerializeField] private Transform opponent;
    [SerializeField] private Transform rim;
    [SerializeField] private Transform checkBallSpot;
    [SerializeField] private Transform defenseSpot;
    [SerializeField] private LedNumber playerScoreBoard;
    [SerializeField] private LedNumber opponentScoreBoard;
    [SerializeField] private Text messageText;
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private MenuManager menu;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip buzzerSound;
    [SerializeField] private AudioClip stealSound;
    [SerializeField] private AudioClip cheerSound;
    [SerializeField] private ScoreCamera scoreCamera;
    [SerializeField] private MultiverseWarp multiverseWarp;
    [SerializeField] private int pointsPerWorld = 2;
    [SerializeField, Range(0.1f, 1f)] private float slowMotionSpeed = 0.3f;
    [SerializeField] private float slowMotionTime = 1.1f;
    [SerializeField] private int pointsToWin = 11;
    [SerializeField] private float arcDistance = 6.75f;
    [SerializeField] private float violationCheckDelay = 0.8f;
    [SerializeField] private Vector2 looseBallMin = new Vector2(-9.1f, -2.1f);
    [SerializeField] private Vector2 looseBallMax = new Vector2(9.1f, 15.6f);

    private enum PlayState { Checking, Live, Finished }

    private PlayState state;
    private int playerScore;
    private int opponentScore;
    private float slowMotionRemaining;
    private float checkRemaining;
    private float messageRemaining;
    private Transform nextHolder;

    public BallController Ball => ball;
    public Transform Player => player;
    public Transform Rim => rim;
    public float ArcDistance => arcDistance;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        Transform firstBall = player;
        if (MenuManager.MultiverseMode)
        {
            // multiverse is twice as long so every world gets played
            pointsToWin *= 2;
            if (MultiverseWarp.arriving)
            {
                MultiverseWarp.arriving = false;
                playerScore = MultiverseWarp.savedPlayerScore;
                opponentScore = MultiverseWarp.savedOpponentScore;
                firstBall = MultiverseWarp.playerGetsBall ? player : opponent;
            }
        }

        UpdateScoreBoard();
        SetMessage("");
        CheckBall(firstBall);
        RefreshTimeScale();
    }

    void Update()
    {
        if (menu != null && menu.IsPaused)
        {
            return;
        }

        float elapsed = Time.unscaledDeltaTime;
        if (slowMotionRemaining > 0f)
        {
            slowMotionRemaining = Mathf.Max(0f, slowMotionRemaining - elapsed);
            if (slowMotionRemaining == 0f)
            {
                RefreshTimeScale();
            }
        }

        if (messageRemaining > 0f)
        {
            messageRemaining = Mathf.Max(0f, messageRemaining - elapsed);
            if (messageRemaining == 0f)
            {
                SetMessage("");
            }
        }

        if (state == PlayState.Checking && nextHolder != null)
        {
            checkRemaining -= elapsed;
            if (checkRemaining <= 0f)
            {
                CheckBall(nextHolder);
            }
            return;
        }

        if (!IsBallLive())
        {
            return;
        }

        Transform holder = ball.GetHolder();
        if (holder != null)
        {
            if (!ball.isCleared && DistanceToRim(holder.position) > arcDistance)
            {
                ball.MarkCleared();
                if (holder == player)
                {
                    ShowMessage("BALL CLEARED", 0.9f);
                }
            }
            return;
        }

        Vector3 position = ball.PhysicsPosition;
        if (position.y < -1f || position.x < looseBallMin.x || position.x > looseBallMax.x
            || position.z < looseBallMin.y || position.z > looseBallMax.y)
        {
            BeginCheck(OtherSide(ball.Shooter), violationCheckDelay);
            ShowMessage("OUT OF BOUNDS");
        }
    }

    public bool IsBallLive()
    {
        return state == PlayState.Live && (menu == null || !menu.IsPaused) && Time.timeScale > 0f;
    }

    public void RefreshTimeScale()
    {
        Time.timeScale = menu != null && menu.IsPaused ? 0f : slowMotionRemaining > 0f ? slowMotionSpeed : 1f;
    }

    public float DistanceToRim(Vector3 position)
    {
        Vector3 offset = position - rim.position;
        offset.y = 0f;
        return offset.magnitude;
    }

    public bool TryResolveBasket(BallController scoringBall)
    {
        if (!IsBallLive() || scoringBall != ball || !ball.CanScore)
        {
            return false;
        }

        ball.InvalidateShot();
        Transform scorer = ball.Shooter;
        if (scorer != player && scorer != opponent)
        {
            return false;
        }
        if (!ball.ShotWasCleared)
        {
            ShowMessage("NO BASKET  ·  CLEAR THE BALL");
            return false;
        }

        int points = DistanceToRim(ball.ShotStart) > arcDistance ? 2 : 1;
        if (scorer == player)
        {
            playerScore += points;
        }
        else
        {
            opponentScore += points;
        }

        UpdateScoreBoard();
        cameraFollow?.Shake(0.12f);
        scorer.GetComponentInChildren<Animator>()?.SetTrigger("Celebrate");
        PlaySound(cheerSound);
        scoreCamera.Play(scorer == player);
        slowMotionRemaining = slowMotionTime;
        RefreshTimeScale();

        if (playerScore >= pointsToWin || opponentScore >= pointsToWin)
        {
            state = PlayState.Finished;
            SetMessage("");
            StartCoroutine(GameOverAfterCloseUp((playerScore >= pointsToWin ? "YOU WIN" : "CPU WINS") + "\n" + playerScore + " - " + opponentScore));
            return true;
        }

        ShowMessage((scorer == player ? "YOU" : "CPU") + "  +" + points);

        // multiverse: every few points (counting both sides) warp to the next world after the close-up
        int total = playerScore + opponentScore;
        if (MenuManager.MultiverseMode && total / pointsPerWorld != (total - points) / pointsPerWorld)
        {
            state = PlayState.Finished;
            ball.InvalidateShot();
            StartCoroutine(WarpAfterCloseUp(total / pointsPerWorld, scorer != player));
            return true;
        }

        // wait until the close-up is over before setting up the check ball
        BeginCheck(OtherSide(scorer), scoreCamera.Length + 0.2f);
        return true;
    }

    IEnumerator GameOverAfterCloseUp(string result)
    {
        while (scoreCamera.IsPlaying)
        {
            yield return null;
        }
        menu?.ShowGameOver(result);
    }

    IEnumerator WarpAfterCloseUp(int world, bool playerGetsBall)
    {
        while (scoreCamera.IsPlaying)
        {
            yield return null;
        }
        multiverseWarp.Warp(world, playerScore, opponentScore, playerGetsBall);
    }

    public void ShotClockViolation(Transform holder)
    {
        if (!IsBallLive() || holder == null || holder != ball.GetHolder())
        {
            return;
        }

        BeginCheck(OtherSide(holder), violationCheckDelay);
        ShowMessage("SHOT CLOCK VIOLATION");
        PlaySound(buzzerSound);
    }

    void BeginCheck(Transform holder, float delay)
    {
        state = PlayState.Checking;
        nextHolder = holder;
        checkRemaining = delay;
        ball.InvalidateShot();
    }

    void CheckBall(Transform holder)
    {
        nextHolder = null;
        slowMotionRemaining = 0f;
        MoveTo(holder, checkBallSpot);
        MoveTo(OtherSide(holder), defenseSpot);
        ball.GiveCheckBall(holder);
        state = PlayState.Live;
        RefreshTimeScale();
    }

    Transform OtherSide(Transform character) => character == player ? opponent : player;

    static void MoveTo(Transform character, Transform spot)
    {
        CharacterController controller = character.GetComponent<CharacterController>();
        controller.enabled = false;
        character.SetPositionAndRotation(spot.position, spot.rotation);
        controller.enabled = true;
        character.GetComponent<PlayerShooting>()?.ResetForCheck();
        character.GetComponent<PlayerMovement>()?.ResetMotion();
        character.GetComponent<OpponentAI>()?.ResetMotion();
    }

    public void PlayStealSound() => PlaySound(stealSound);

    void PlaySound(AudioClip sound)
    {
        if (audioSource != null && sound != null)
        {
            audioSource.PlayOneShot(sound);
        }
    }

    void UpdateScoreBoard()
    {
        playerScoreBoard?.Show(playerScore);
        opponentScoreBoard?.Show(opponentScore);
    }

    public void ShowMessage(string message, float seconds = 1.35f)
    {
        messageRemaining = seconds;
        SetMessage(message);
    }

    void SetMessage(string message)
    {
        if (messageText != null)
        {
            messageText.text = message;
        }
        menu?.SetMessage(message);
    }

    void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            Time.timeScale = 1f;
        }
    }
}
