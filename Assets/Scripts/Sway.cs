using UnityEngine;

// rocks an object back and forth, used for kelp and pine trees
public class Sway : MonoBehaviour
{
    [SerializeField] private float angle = 8f;
    [SerializeField] private float speed = 1f;

    private Quaternion startRotation;
    private float offset;

    void Start()
    {
        startRotation = transform.localRotation;
        offset = Random.Range(0f, 10f);
    }

    void Update()
    {
        float tilt = Mathf.Sin(Time.time * speed + offset) * angle;
        transform.localRotation = startRotation * Quaternion.Euler(tilt, 0f, tilt * 0.5f);
    }
}
