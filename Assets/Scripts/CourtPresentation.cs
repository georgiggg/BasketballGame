using UnityEngine;
using UnityEngine.SceneManagement;

// The other courts share the original's authored gameplay scene, including its bounds and references.
[DisallowMultipleComponent]
public sealed class CourtPresentation : MonoBehaviour
{
    public const string GameplayPath = "Assets/Scenes/Court.unity";

    [SerializeField] private Material courtSurface;
    [SerializeField, Range(0f, 1f)] private float cityAmbienceVolume = 0.14f;
    [SerializeField, Tooltip("Optional: replaces the city sound (waves, wind, space hum...)")] private AudioClip ambienceClip;
    [SerializeField, Tooltip("Optional: follows both players and the ball (bubbles underwater)")] private GameObject trailEffect;
    [SerializeField] private Vector3 scoreboardPosition = new Vector3(-12f, 4.2f, 7f);
    [SerializeField] private bool overrideCameraFraming;
    [SerializeField, Tooltip("X is the camera distance, Y is its elevation, and Z is the scoreboard aim weight.")]
    private Vector3 cameraFraming = new Vector3(19f, 8.5f, 0.2f);

    [Header("World physics (1 = normal)")]
    [SerializeField] private float gravityScale = 1f;
    [SerializeField] private float moveSpeedScale = 1f;
    [SerializeField, Tooltip("Lower = more slippery, like ice")] private float grip = 1f;

    private void Awake()
    {
        Scene gameplay = SceneManager.GetSceneByPath(GameplayPath);
        if (gameplay.isLoaded)
        {
            ApplyPresentation(gameplay);
            return;
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.LoadSceneAsync(GameplayPath, LoadSceneMode.Additive);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        // gravity is global, so put it back for the next court
        Physics.gravity = new Vector3(0f, -9.81f, 0f);
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != GameplayPath)
        {
            return;
        }

        SceneManager.sceneLoaded -= OnSceneLoaded;
        ApplyPresentation(scene);
    }

    public void ApplyPresentation(Scene gameplay)
    {
        // the ball's shot math reads Physics.gravity, so shots still land on target
        // (only while playing, so rendering previews in the editor never changes the project's gravity)
        if (Application.isPlaying)
        {
            Physics.gravity = new Vector3(0f, -9.81f * gravityScale, 0f);
        }

        foreach (GameObject root in gameplay.GetRootGameObjects())
        {
            if (overrideCameraFraming && root.TryGetComponent(out CameraFollow cameraFollow))
            {
                cameraFollow.SetCourtFraming(cameraFraming.x, cameraFraming.y, cameraFraming.z);
            }
            switch (root.name)
            {
                case "Moon Light":
                case "Global Volume":
                case "Streetlights":
                    root.SetActive(false);
                    break;
                case "Environment":
                    foreach (Transform child in root.transform)
                    {
                        // Keep the board and its linked score digits live on every court.
                        if (child.GetComponentInChildren<LedNumber>(true) != null)
                        {
                            child.position = scoreboardPosition;
                        }
                        else
                        {
                            child.gameObject.SetActive(false);
                        }
                    }
                    break;
                case "Court":
                    // The new set supplies the visible terrain; the original collider still serves the match.
                    root.transform.Find("Ground").GetComponent<Renderer>().enabled = false;
                    if (courtSurface != null)
                    {
                        root.transform.Find("CourtSurface").GetComponent<Renderer>().sharedMaterial = courtSurface;
                    }
                    break;
                case "Ambience":
                    AudioSource ambience = root.GetComponent<AudioSource>();
                    ambience.volume = cityAmbienceVolume;
                    if (ambienceClip != null)
                    {
                        ambience.clip = ambienceClip;
                        ambience.Play();
                    }
                    break;
                case "Player":
                    root.GetComponent<PlayerMovement>().SetWorld(gravityScale, moveSpeedScale, grip);
                    AddTrail(root.transform, 1f);
                    break;
                case "Opponent":
                    root.GetComponent<OpponentAI>().SetWorld(gravityScale, moveSpeedScale, grip);
                    AddTrail(root.transform, 1f);
                    break;
                case "Ball":
                    AddTrail(root.transform, 0f);
                    break;
            }
        }
    }

    private void AddTrail(Transform target, float height)
    {
        if (trailEffect != null && Application.isPlaying)
        {
            Instantiate(trailEffect, target.position + Vector3.up * height, Quaternion.identity, target);
        }
    }
}
