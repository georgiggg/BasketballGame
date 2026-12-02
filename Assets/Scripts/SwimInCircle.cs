using UnityEngine;

// spins the parent of a fish school, so all the fish swim around in a circle
public class SwimInCircle : MonoBehaviour
{
    [SerializeField] private float degreesPerSecond = 12f;

    void Update()
    {
        transform.Rotate(0f, degreesPerSecond * Time.deltaTime, 0f);
    }
}
