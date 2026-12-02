using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public class MenuManager : MonoBehaviour
{
    internal const string MenuScene = "DemoMenu";
    // "Multiverse" is not a scene: it starts on Midnight Blacktop and warps between worlds
    internal static readonly string[] CourtScenes = { "Court", "RooftopSunset", "BeachSunset",
        "SpaceTower", "Underwater", "FrozenLake", "Multiverse" };

    public static bool MultiverseMode { get; private set; }

    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private AudioSource clickSound;

    private static MenuManager activeMenu;
    private static int selectedCourt;
    private static bool openCourtSelection;

    private BasketballMenuView view;
    private BasketballMenuView.Panel panel;
    private BasketballMenuView.Panel controlsReturnPanel;
    private Button controlsReturnButton;
    private int blockInputThroughFrame = -1;
    private bool loading;

    public bool IsPaused => loading || panel == BasketballMenuView.Panel.Pause
        || panel == BasketballMenuView.Panel.Result
        || (panel == BasketballMenuView.Panel.Controls && controlsReturnPanel == BasketballMenuView.Panel.Pause);

    public static bool BlocksGameplayInput => activeMenu != null
        && (activeMenu.loading || activeMenu.panel != BasketballMenuView.Panel.Match
            || Time.frameCount <= activeMenu.blockInputThroughFrame);

    void Awake()
    {
        activeMenu = this;
        bool inMainMenu = gameObject.scene.name == MenuScene;
        Time.timeScale = 1f;

        if (startPanel != null) startPanel.SetActive(false);
        if (pausePanel != null) pausePanel.SetActive(false);
        if (controlsPanel != null) controlsPanel.SetActive(false);
        if (gameOverPanel != null) gameOverPanel.SetActive(false);

        EnsureEventSystem();
        view = new BasketballMenuView(this, EnsureCanvas(), inMainMenu);
        if (inMainMenu)
        {
            view.SetCourt(selectedCourt);
            Show(openCourtSelection ? BasketballMenuView.Panel.Courts : BasketballMenuView.Panel.Home);
            openCourtSelection = false;
            return;
        }

        int courtIndex = System.Array.IndexOf(CourtScenes, SceneManager.GetActiveScene().name);
        if (courtIndex >= 0 && !MultiverseMode) selectedCourt = courtIndex;
        Show(BasketballMenuView.Panel.Match);
    }

    void Start() => view.EnsureFocus(panel);

    void OnDestroy()
    {
        if (activeMenu == this) activeMenu = null;
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (loading || keyboard == null) return;

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            switch (panel)
            {
                case BasketballMenuView.Panel.Match: Pause(); break;
                case BasketballMenuView.Panel.Pause: Resume(); break;
                case BasketballMenuView.Panel.Controls: ToggleControls(); break;
                case BasketballMenuView.Panel.Courts: BackToHome(); break;
                case BasketballMenuView.Panel.Result: ChangeCourt(); break;
            }
            return;
        }

        if (keyboard.tabKey.wasPressedThisFrame)
        {
            view.StepFocus(panel, keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        }
    }

    public void Play()
    {
        PlayClick();
        Show(BasketballMenuView.Panel.Courts);
    }

    public void Pause()
    {
        PlayClick();
        Show(BasketballMenuView.Panel.Pause);
    }

    public void Resume()
    {
        PlayClick();
        Show(BasketballMenuView.Panel.Match);
    }

    public void ToggleControls()
    {
        PlayClick();
        if (panel == BasketballMenuView.Panel.Controls)
        {
            Show(controlsReturnPanel, controlsReturnButton);
            return;
        }

        controlsReturnPanel = panel;
        GameObject focused = EventSystem.current?.currentSelectedGameObject;
        controlsReturnButton = focused != null ? focused.GetComponent<Button>() : null;
        Show(BasketballMenuView.Panel.Controls);
    }

    public void Restart()
    {
        // a multiverse match always starts again from Midnight Blacktop
        LoadScene(MultiverseMode ? "Court" : SceneManager.GetActiveScene().name);
    }

    public void Quit()
    {
        PlayClick();
        Application.Quit();
    }

    public void ShowGameOver(string message)
    {
        view.SetResult(message);
        Show(BasketballMenuView.Panel.Result);
    }

    public void SetMessage(string message) => view?.SetMessage(message);

    internal void SelectCourt(int index)
    {
        PlayClick();
        selectedCourt = index;
        view.SetCourt(index);
    }

    internal void StartMatch()
    {
        MultiverseMode = CourtScenes[selectedCourt] == "Multiverse";
        LoadScene(MultiverseMode ? "Court" : CourtScenes[selectedCourt]);
    }

    internal void BackToHome()
    {
        PlayClick();
        Show(BasketballMenuView.Panel.Home);
    }

    internal void ReturnToMainMenu() => LoadScene(MenuScene);

    internal void ChangeCourt() => LoadScene(MenuScene, chooseCourt: true);

    private void LoadScene(string sceneName, bool chooseCourt = false)
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError($"The active Build Profile needs the {sceneName} scene.", this);
            return;
        }

        PlayClick();
        loading = true;
        openCourtSelection = chooseCourt;
        SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
    }

    private void Show(BasketballMenuView.Panel next, Button focus = null)
    {
        panel = next;
        blockInputThroughFrame = Time.frameCount;
        view.Show(next, focus);
        GameManager manager = GameManager.instance;
        if (manager != null && manager.gameObject.scene == gameObject.scene)
            manager.RefreshTimeScale();
    }

    private void PlayClick()
    {
        if (clickSound != null) clickSound.Play();
    }

    private RectTransform EnsureCanvas()
    {
        Canvas canvas = GetComponent<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObject = new GameObject("Menu Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvas = canvasObject.GetComponent<Canvas>();
        }

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return (RectTransform)canvas.transform;
    }

    private static void EnsureEventSystem()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null)
            eventSystem = FindFirstObjectByType<EventSystem>();
        if (eventSystem == null)
            eventSystem = new GameObject("EventSystem", typeof(EventSystem)).GetComponent<EventSystem>();

        InputSystemUIInputModule inputModule = eventSystem.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
            inputModule = eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
        inputModule.deselectOnBackgroundClick = false;
    }
}
