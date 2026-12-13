using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Shows and hides the Canvas panels based on GameState and updates all HUD elements
/// (timer, prompts, messages, and the 3-heart health display).
/// Keep on an always-active object. Only ONE UIManager per scene.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance => active;

    [Header("Intro")]
    [SerializeField] private GameObject introPanel;
    [SerializeField] private Button continueButton;

    [Header("HUD")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private Slider survivalSlider;
    [SerializeField] private TMP_Text timerText;

    [Header("Health (Hearts)")]
    [SerializeField] private Survivor survivor;   // auto-found if empty
    [Tooltip("Drag your 3 Heart UI Image objects here in order (Heart1, Heart2, Heart3).")]
    [SerializeField] private Image[] heartImages = new Image[3];

    [Header("Messages")]
    [SerializeField] private PlayerInteractor interactor;      // auto-found if empty
    [SerializeField] private Level3BoatMechanic boatMechanic;  // auto-found if empty
    [SerializeField] private TMP_Text promptText;              // "Press [E] to eat" / Boat prompts
    [SerializeField] private TMP_Text messageText;             // "You found food!"
    [SerializeField] private float messageDisplayTime = 3f;

    [Header("Game Over (shown only when the player loses)")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TMP_Text gameOverText;
    [SerializeField] private Button restartButton;

    [Header("Level Complete (shown only when the player wins)")]
    [Tooltip("Your 'Win Panel' (or 'NextLevel') panel. Its Next Level button is set up in the Button's On Click list.")]
    [SerializeField] private GameObject winPanel;
    [Tooltip("Optional. Leave empty to keep the text you typed. Assign it to show the game's win message instead.")]
    [SerializeField] private TMP_Text winText;

    private static UIManager active;
    private Coroutine messageRoutine;

    private void Awake()
    {
        if (active != null && active != this)
        {
            Debug.LogWarning("UIManager: a second UI Manager was found on '" + name + "' (the first is on '" + active.name +
                             "'). This copy is disabled. Remove the extra UI Manager component.", this);
            enabled = false;
            return;
        }
        active = this;
    }

    private void Start()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null)
        {
            Debug.LogError("UIManager: no GameManager object in the scene.", this);
            enabled = false;
            return;
        }

        int filled = AutoAssignEmptySlots();
        if (filled > 0)
        {
            Debug.Log("UIManager: " + filled + " empty slot(s) were filled automatically by object name. " +
                      "Right-click the UI Manager component > 'Auto-Assign Empty Slots By Name' and press Ctrl+S to keep them.", this);
        }

        CheckSlots();

        if (interactor == null) interactor = FindObjectOfType<PlayerInteractor>();
        if (survivor == null) survivor = FindObjectOfType<Survivor>();
        if (boatMechanic == null) boatMechanic = FindObjectOfType<Level3BoatMechanic>();

        if (continueButton != null) continueButton.onClick.AddListener(gm.BeginPlaying);
        if (restartButton != null) restartButton.onClick.AddListener(gm.Restart);

        gm.StateChanged += OnStateChanged;
        if (gm.Timer != null) gm.Timer.Changed += OnTimerChanged;

        if (interactor != null)
        {
            interactor.TargetChanged += OnTargetChanged;
            interactor.InteractionFinished += OnInteractionFinished;
        }

        if (survivor != null)
        {
            survivor.HealthChanged += UpdateHearts;
            UpdateHearts(survivor.CurrentHealth);
        }

        if (boatMechanic != null)
        {
            boatMechanic.PromptChanged += OnBoatPromptChanged;
        }

        if (gm.Timer != null) OnTimerChanged(gm.Timer.Remaining, gm.Timer.MaxTime);
        OnStateChanged(gm.State);
    }

    private void OnDestroy()
    {
        if (active == this) active = null;

        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            gm.StateChanged -= OnStateChanged;
            if (gm.Timer != null) gm.Timer.Changed -= OnTimerChanged;
        }

        if (interactor != null)
        {
            interactor.TargetChanged -= OnTargetChanged;
            interactor.InteractionFinished -= OnInteractionFinished;
        }

        if (survivor != null)
        {
            survivor.HealthChanged -= UpdateHearts;
        }

        if (boatMechanic != null)
        {
            boatMechanic.PromptChanged -= OnBoatPromptChanged;
        }
    }

    // ---------- Hearts ----------

    /// <summary>Shows or hides the 3 heart icons to match currentHealth.</summary>
    public void UpdateHearts(int currentHealth)
    {
        if (heartImages == null) return;

        for (int i = 0; i < heartImages.Length; i++)
        {
            if (heartImages[i] != null)
                heartImages[i].gameObject.SetActive(i < currentHealth);
        }
    }

    // ---------- Game state ----------

    private void OnStateChanged(GameState state)
    {
        Debug.Log("UIManager: game state is now " + state, this);

        bool lost = state == GameState.GameOver;
        bool won = state == GameState.Win;
        bool separateWinPanel = winPanel != null;

        Show(introPanel, state == GameState.Intro);
        Show(hudPanel, state == GameState.Playing || state == GameState.Dying || lost || won);

        bool showGameOver = lost || (won && !separateWinPanel);
        Show(gameOverPanel, showGameOver);
        Show(winPanel, won);

        if (won && !separateWinPanel)
        {
            Debug.LogWarning("UIManager: the level was WON but the 'Win Panel' slot is empty, so the Game Over panel is shown instead. " +
                             "Drag your Win Panel object into the Win Panel slot.", this);
        }

        string message = GameManager.Instance.GameOverMessage;

        if (showGameOver)
        {
            if (gameOverPanel != null) gameOverPanel.transform.SetAsLastSibling();
            Show(gameOverText, true);
            Show(restartButton, true);
            if (gameOverText != null) gameOverText.text = message;
        }

        if (won && separateWinPanel)
        {
            winPanel.transform.SetAsLastSibling();
            if (winText != null)
            {
                Show(winText, true);
                winText.text = message;
            }
        }

        if (state != GameState.Playing)
        {
            Show(promptText, false);
            HideMessage();
        }
    }

    // ---------- Timer ----------

    private void OnTimerChanged(float remaining, float max)
    {
        if (survivalSlider != null) survivalSlider.value = remaining / max;

        if (timerText != null)
        {
            int total = Mathf.CeilToInt(remaining);
            timerText.text = $"{total / 60}:{total % 60:00}";
        }
    }

    // ---------- Prompt and pickup messages ----------

    private void OnBoatPromptChanged(string message)
    {
        if (string.IsNullOrEmpty(message))
        {
            Show(promptText, false);
            return;
        }

        if (promptText != null) promptText.text = message;
        Show(promptText, true);
    }

    private void OnTargetChanged(ResourceSource source)
    {
        if (source == null)
        {
            Show(promptText, false);
            return;
        }

        if (promptText != null && interactor != null)
        {
            promptText.text = $"Press [{interactor.InteractKey}] to {source.PromptVerb}";
        }
        Show(promptText, true);
    }

    private void OnInteractionFinished(ResourceSource source, bool completed)
    {
        if (completed && source != null) ShowMessage(source.CollectedMessage);
    }

    public void ShowMessage(string message)
    {
        if (messageText == null) return;
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing) return;

        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(message));
    }

    private IEnumerator MessageRoutine(string message)
    {
        messageText.text = message;
        messageText.gameObject.SetActive(true);

        yield return new WaitForSecondsRealtime(messageDisplayTime);

        messageText.gameObject.SetActive(false);
        messageRoutine = null;
    }

    private void HideMessage()
    {
        if (messageRoutine != null)
        {
            StopCoroutine(messageRoutine);
            messageRoutine = null;
        }
        Show(messageText, false);
    }

    // ---------- Auto-assign by name ----------

    private int AutoAssignEmptySlots()
    {
        int count = 0;

        introPanel = FillObject(introPanel, ref count, "IntroPanel");
        hudPanel = FillObject(hudPanel, ref count, "HUDPanel");
        gameOverPanel = FillObject(gameOverPanel, ref count, "GameOverPanel");
        winPanel = FillObject(winPanel, ref count, "NextLevel", "Win Panel", "WinPanel");

        continueButton = Fill(continueButton, ref count, "ContinueButton");
        survivalSlider = Fill(survivalSlider, ref count, "SurvivalSlider");
        timerText = Fill(timerText, ref count, "TimerText");
        promptText = Fill(promptText, ref count, "PromptText");
        messageText = Fill(messageText, ref count, "MessageText");
        gameOverText = Fill(gameOverText, ref count, "GameOverText");

        if (restartButton == null) restartButton = FindRestartButtonUnder(gameOverPanel, ref count);
        return count;
    }

    private GameObject FillObject(GameObject current, ref int count, params string[] names)
    {
        if (current != null) return current;
        foreach (string objectName in names)
        {
            Transform found = FindByName<Transform>(objectName);
            if (found != null) { count++; return found.gameObject; }
        }
        return null;
    }

    private T Fill<T>(T current, ref int count, params string[] names) where T : Component
    {
        if (current != null) return current;
        foreach (string objectName in names)
        {
            T found = FindByName<T>(objectName);
            if (found != null) { count++; return found; }
        }
        return null;
    }

    private Button FindRestartButtonUnder(GameObject root, ref int count)
    {
        if (root == null) return null;
        foreach (Button b in root.GetComponentsInChildren<Button>(true))
        {
            if (b.name.IndexOf("Restart", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                count++;
                return b;
            }
        }
        return null;
    }

    private T FindByName<T>(string objectName) where T : Component
    {
        foreach (T c in Resources.FindObjectsOfTypeAll<T>())
        {
            if (c.name != objectName) continue;
            if (!c.gameObject.scene.IsValid() || c.gameObject.scene != gameObject.scene) continue;
            return c;
        }
        return null;
    }

#if UNITY_EDITOR
    [ContextMenu("Auto-Assign Empty Slots By Name")]
    private void AutoAssignInEditor()
    {
        Undo.RecordObject(this, "Auto-Assign UIManager slots");
        int filled = AutoAssignEmptySlots();
        EditorUtility.SetDirty(this);
        Debug.Log("UIManager: filled " + filled + " empty slot(s) by object name. Press Ctrl+S to save the scene.", this);
    }
#endif

    private static void Show(GameObject go, bool on) { if (go != null) go.SetActive(on); }
    private static void Show(Component c, bool on) { if (c != null) c.gameObject.SetActive(on); }

    private void CheckSlots()
    {
        Check(introPanel, "Intro Panel");
        Check(continueButton, "Continue Button");
        Check(hudPanel, "Hud Panel");
        Check(survivalSlider, "Survival Slider");
        Check(promptText, "Prompt Text");
        Check(messageText, "Message Text");
        Check(gameOverPanel, "Game Over Panel");
        Check(gameOverText, "Game Over Text");
        Check(restartButton, "Restart Button");
        Check(winPanel, "Win Panel");
    }

    private void Check(Object slot, string label)
    {
        if (slot == null) Debug.LogWarning($"UIManager: the '{label}' slot is empty.", this);
    }
}