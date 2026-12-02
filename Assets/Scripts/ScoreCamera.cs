using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// after a basket: a slow motion close-up of the net, then a close-up of the scorer's face
public class ScoreCamera : MonoBehaviour
{
    [SerializeField] private CameraFollow follow;
    [SerializeField] private Transform rim;
    [SerializeField] private Renderer playerFace;
    [SerializeField] private Renderer opponentFace;
    [SerializeField] private Texture2D[] facePhotos;
    [SerializeField] private GameObject movieBars;
    [SerializeField] private Text nameText;
    [SerializeField] private AudioSource whooshSound;
    [SerializeField] private float netTime = 1.1f;
    [SerializeField] private float faceTime = 1.4f;

    private Camera cam;
    private float normalFov;
    // static so it is remembered when multiverse mode loads a new world
    private static int lastPhoto = -1;

    public float Length => netTime + faceTime;
    public bool IsPlaying { get; private set; }

    void Start()
    {
        cam = GetComponent<Camera>();
        normalFov = cam.fieldOfView;
        HideAll();
    }

    public void Play(bool playerScored)
    {
        StopAllCoroutines();
        StartCoroutine(CloseUps(playerScored ? playerFace : opponentFace));
    }

    IEnumerator CloseUps(Renderer face)
    {
        IsPlaying = true;
        follow.enabled = false;
        movieBars.SetActive(true);
        whooshSound.Play();

        // 1. the net, from in front of the rim on the camera's side of the court, slowly pushing in
        float time = 0f;
        while (time < netTime)
        {
            float push = time / netTime;
            transform.position = rim.position + new Vector3(Mathf.Lerp(2.4f, 1.6f, push), 0.6f, Mathf.Lerp(2.4f, 1.7f, push));
            transform.LookAt(rim.position + Vector3.down * 0.3f);
            cam.fieldOfView = Mathf.Lerp(45f, 32f, push);
            time += RealDeltaTime();
            yield return null;
        }

        // 2. the scorer's face with a random teammate photo (never the same one twice in a row)
        int pick = Random.Range(0, facePhotos.Length);
        if (pick == lastPhoto)
        {
            pick = (pick + 1) % facePhotos.Length;
        }
        lastPhoto = pick;
        Texture2D photo = facePhotos[pick];
        face.material.mainTexture = photo;
        face.transform.localScale = new Vector3(0.4f, 0.4f * photo.height / photo.width, 1f);
        face.enabled = true;
        nameText.text = photo.name.ToUpper();
        whooshSound.Play();

        Transform character = face.transform.root;
        time = 0f;
        while (time < faceTime)
        {
            float push = time / faceTime;
            Vector3 facePoint = face.transform.position;
            Vector3 front = character.forward * Mathf.Lerp(2.2f, 1.4f, push);
            transform.position = facePoint + front + character.right * 0.25f + Vector3.up * 0.1f;
            transform.LookAt(facePoint);
            cam.fieldOfView = 35f;
            time += RealDeltaTime();
            yield return null;
        }

        HideAll();
        follow.enabled = true;
        IsPlaying = false;
    }

    // real time (so slow motion doesn't stretch the shot), but stop counting while the game is paused
    float RealDeltaTime()
    {
        return Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f;
    }

    void HideAll()
    {
        playerFace.enabled = false;
        opponentFace.enabled = false;
        movieBars.SetActive(false);
        nameText.text = "";
        cam.fieldOfView = normalFov;
    }
}
