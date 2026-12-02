using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Multiverse mode: every few points the match jumps to the next world through a warp tunnel.
// The score is kept in static fields, because they survive loading a new scene.
public class MultiverseWarp : MonoBehaviour
{
    // normal and weird worlds take turns
    public static readonly string[] Worlds = { "Court", "SpaceTower", "RooftopSunset", "Underwater", "BeachSunset", "FrozenLake" };
    public static readonly string[] WorldNames = { "MIDNIGHT BLACKTOP", "SPACE TOWER", "ROOFTOP SUNSET", "UNDERWATER", "SUNSET BEACH", "FROZEN LAKE" };

    public static bool arriving;
    public static int savedPlayerScore;
    public static int savedOpponentScore;
    public static bool playerGetsBall;

    [SerializeField] private RawImage tunnel;
    [SerializeField] private Text worldText;
    [SerializeField] private AudioSource warpSound;
    [SerializeField] private float warpTime = 1.3f;

    private Material tunnelMaterial;

    void Start()
    {
        // own copy of the material so we don't change the asset while playing
        tunnelMaterial = new Material(tunnel.material);
        tunnel.material = tunnelMaterial;
        SetAmount(0f);
    }

    public void Warp(int world, int playerScore, int opponentScore, bool playerBall)
    {
        savedPlayerScore = playerScore;
        savedOpponentScore = opponentScore;
        playerGetsBall = playerBall;
        StartCoroutine(WarpRoutine(world % Worlds.Length));
    }

    IEnumerator WarpRoutine(int world)
    {
        // keep this object (and its canvas) alive while the next world loads
        DontDestroyOnLoad(gameObject);
        worldText.text = "WARPING TO\n" + WorldNames[world];
        warpSound.Play();

        // tunnel fades in and the camera zooms out like jumping to light speed
        Camera cam = Camera.main;
        float startFov = cam.fieldOfView;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / warpTime)
        {
            SetAmount(t);
            cam.fieldOfView = Mathf.Lerp(startFov, 120f, t * t);
            yield return null;
        }
        SetAmount(1f);

        arriving = true;
        SceneManager.LoadScene(Worlds[world]);
        yield return null;

        // the dressing scenes load the court in the background, so wait for the new GameManager
        while (GameManager.instance == null)
        {
            yield return null;
        }
        yield return new WaitForSecondsRealtime(0.3f);

        for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / (warpTime * 0.7f))
        {
            SetAmount(t);
            yield return null;
        }
        Destroy(gameObject);
    }

    void SetAmount(float amount)
    {
        tunnelMaterial.SetFloat("_Amount", amount);
        tunnel.enabled = amount > 0f;
        worldText.enabled = amount > 0.3f;
    }
}
