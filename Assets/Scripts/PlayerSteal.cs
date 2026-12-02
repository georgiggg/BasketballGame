using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerSteal : MonoBehaviour
{
    [SerializeField] private BallController ball;
    [SerializeField] private Transform opponent;
    [SerializeField] private float stealDistance = 1.6f;
    [SerializeField] private float stealChance = 0.35f;
    [SerializeField] private float stealCooldown = 1f;
    [SerializeField, Range(-1f, 1f)] private float facingReach = 0.15f;

    private float nextStealTime;

    void Update()
    {
        GameManager match = GameManager.instance;
        if (Keyboard.current?.rKey.wasPressedThisFrame != true || match == null
            || !match.IsBallLive() || MenuManager.BlocksGameplayInput)
        {
            return;
        }

        if (ball.GetHolder() != opponent || Time.time < nextStealTime)
        {
            return;
        }
        Vector3 offset = opponent.position - transform.position;
        Vector3 reach = Vector3.ProjectOnPlane(offset, Vector3.up);
        if (Mathf.Abs(offset.y) > 0.8f || reach.sqrMagnitude > stealDistance * stealDistance
            || Vector3.Dot(transform.forward, reach.normalized) < facingReach)
        {
            return;
        }

        nextStealTime = Time.time + stealCooldown;
        if (Random.value < stealChance && ball.TrySteal(opponent, transform))
        {
            match.ShowMessage("STEAL  ·  CLEAR THE BALL");
            match.PlayStealSound();
        }
        else
        {
            match.ShowMessage("REACH MISSED", 0.55f);
        }
    }
}
