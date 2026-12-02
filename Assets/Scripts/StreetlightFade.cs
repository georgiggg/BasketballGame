using UnityEngine;

public class StreetlightFade : MonoBehaviour
{
    [SerializeField] private float fadeSpeed = 3f;
    [SerializeField] private float screenEdge = 0.2f;

    private Renderer[] parts;
    private Camera cam;
    private float fade = 1f;

    void Start()
    {
        parts = GetComponentsInChildren<Renderer>();
        cam = Camera.main;
    }

    void Update()
    {
        // where the pole is on the screen: 0 = left edge, 1 = right edge.
        // if it is in the middle of the screen it would block the game, so hide it
        Vector3 screenPoint = cam.WorldToViewportPoint(transform.position);
        float targetFade = 1f;
        if (screenPoint.x > screenEdge && screenPoint.x < 1f - screenEdge)
        {
            targetFade = 0f;
        }

        fade = Mathf.MoveTowards(fade, targetFade, fadeSpeed * Time.deltaTime);
        foreach (Renderer part in parts)
        {
            part.material.SetFloat("_Fade", fade);
        }
    }
}
