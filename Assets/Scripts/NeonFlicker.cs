using System.Collections;
using UnityEngine;

public class NeonFlicker : MonoBehaviour
{
    [SerializeField] private Material offMaterial;
    [SerializeField] private float minWait = 1f;
    [SerializeField] private float maxWait = 5f;

    private Renderer[] tubes;
    private Material onMaterial;
    private float nextFlicker;

    void Start()
    {
        tubes = GetComponentsInChildren<Renderer>();
        onMaterial = tubes[0].sharedMaterial;
        nextFlicker = Time.time + Random.Range(minWait, maxWait);
    }

    void Update()
    {
        if (Time.time > nextFlicker)
        {
            StartCoroutine(Flicker());
            nextFlicker = Time.time + Random.Range(minWait, maxWait);
        }
    }

    IEnumerator Flicker()
    {
        // a few quick off-on blinks, like a bad neon tube
        for (int i = 0; i < 3; i++)
        {
            SetTubes(offMaterial);
            yield return new WaitForSeconds(Random.Range(0.03f, 0.12f));
            SetTubes(onMaterial);
            yield return new WaitForSeconds(Random.Range(0.03f, 0.1f));
        }
    }

    void SetTubes(Material material)
    {
        foreach (Renderer tube in tubes)
        {
            tube.sharedMaterial = material;
        }
    }
}
