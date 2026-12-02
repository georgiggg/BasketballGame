using UnityEngine;

public class Hoop : MonoBehaviour
{
    [SerializeField] private AudioSource basketAudio;
    [SerializeField] private AudioClip cleanSwish;
    [SerializeField] private AudioClip contactBasket;
    [SerializeField] private GameObject basketEffect;
    [SerializeField] private float rimTubeRadius = 0.014f;
    [SerializeField] private float rimRingRadius = 0.235f;
    [SerializeField] private float entryRadius = 0.18f;
    [SerializeField] private float exitDepth = 0.13f;

    private Transform rim;
    private BasketballNet net;
    private float rimScale = 1f;
    private bool enteredFromAbove;
    private int trackedShot = -1;

    void Awake()
    {
        rim = transform.parent.Find("Rim");
        if (rim != null)
        {
            rimScale = rim.lossyScale.x;
            CreateRimContacts();
        }
    }

    void Start()
    {
        GameManager match = GameManager.instance;
        if (rim != null && match != null)
        {
            net = BasketballNet.Create(rim, rimRingRadius * rimScale, match.Ball.Radius);
        }
    }

    void FixedUpdate()
    {
        GameManager match = GameManager.instance;
        if (rim == null || match == null || !match.IsBallLive())
        {
            enteredFromAbove = false;
            return;
        }

        BallController ball = match.Ball;
        if (trackedShot != ball.ShotSequence)
        {
            trackedShot = ball.ShotSequence;
            enteredFromAbove = false;
        }
        if (!ball.SampleShot(out Vector3 previous, out Vector3 current))
        {
            enteredFromAbove = false;
            return;
        }

        Vector3 center = rim.position;
        float opening = entryRadius * rimScale;
        if (previous.y <= center.y && current.y > center.y)
        {
            enteredFromAbove = false;
            if (PassesOpening(previous, current, center, opening))
            {
                ball.InvalidateShot();
            }
        }
        else if (previous.y > center.y && current.y <= center.y)
        {
            enteredFromAbove = PassesOpening(previous, current, center, opening);
        }

        if (!enteredFromAbove || current.y > center.y - exitDepth)
        {
            return;
        }

        enteredFromAbove = false;
        Vector3 exit = center - Vector3.up * exitDepth;
        if (!PassesOpening(previous, current, exit, rimRingRadius * rimScale + 0.06f) || !match.TryResolveBasket(ball))
        {
            return;
        }

        bool clean = !ball.ShotHitHoopSurface;
        net?.ReactToBasket(ball.PhysicsPosition, ball.Velocity, clean);
        if (basketEffect != null)
        {
            Instantiate(basketEffect, rim.position, Quaternion.identity);
        }
        if (basketAudio != null)
        {
            basketAudio.clip = clean ? cleanSwish : contactBasket;
            basketAudio.Play();
        }
    }

    static bool PassesOpening(Vector3 previous, Vector3 current, Vector3 center, float radius)
    {
        float t = (center.y - previous.y) / (current.y - previous.y);
        if (t < 0f || t > 1f || float.IsNaN(t))
        {
            return false;
        }
        Vector3 offset = Vector3.LerpUnclamped(previous, current, t) - center;
        return offset.x * offset.x + offset.z * offset.z <= radius * radius;
    }

    void CreateRimContacts()
    {
        const int segments = 16;
        for (int i = 0; i < segments; i++)
        {
            Vector3 from = RingPoint(i, segments);
            Vector3 to = RingPoint(i + 1, segments);
            GameObject contact = new GameObject("Rim Contact");
            contact.transform.SetParent(rim, false);
            contact.transform.localPosition = (from + to) * 0.5f - Vector3.up * 0.005f;
            contact.transform.localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
            CapsuleCollider collider = contact.AddComponent<CapsuleCollider>();
            collider.radius = rimTubeRadius;
            collider.height = Vector3.Distance(from, to) + 2f * rimTubeRadius;
        }
    }

    Vector3 RingPoint(int index, int count)
    {
        float angle = index * 2f * Mathf.PI / count;
        return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * rimRingRadius;
    }
}
