using UnityEngine;

// flips through caustic pictures on the sun's cookie, like a flipbook
public class CausticsAnimator : MonoBehaviour
{
    [SerializeField] private Light sunLight;
    [SerializeField] private Texture2D[] frames;
    [SerializeField] private float framesPerSecond = 12f;

    void Update()
    {
        int index = (int)(Time.time * framesPerSecond) % frames.Length;
        sunLight.cookie = frames[index];
    }
}
