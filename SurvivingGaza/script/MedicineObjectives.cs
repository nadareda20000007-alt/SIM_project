using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Level 2 goal: collect the required medicines before time runs out.
/// - All collected -> triggers Win state, then automatically loads the next level.
/// - Time runs out -> player dies and Game Over shows the medicine failure message.
/// Attach to the GameManager / LevelObjectives object in Level 2 only.
/// </summary>
public class MedicineObjectives : MonoBehaviour
{
    [Header("References (auto-found if empty)")]
    [SerializeField] private PlayerCarry carry;
    [SerializeField] private SurvivalTimer timer;

    [Header("Goal")]
    [SerializeField] private int requiredMedicines = 2;
    [SerializeField] private string winMessage = "You collected all the medicine!";
    [SerializeField] private string failMessage = "You died because you didn't take the required medicine.";

    [Header("Next Level")]
    [Tooltip("Leave empty to load the next scene in Build Settings automatically.")]
    [SerializeField] private string nextSceneName = "";
    [Tooltip("Seconds to show the Win screen before loading the next level.")]
    [SerializeField] private float advanceDelay = 2.5f;

    public int Collected { get; private set; }
    public bool AllComplete => Collected >= requiredMedicines;

    private bool advancing;

    private void Start()
    {
        if (carry == null) carry = FindObjectOfType<PlayerCarry>();
        if (timer == null) timer = GetComponent<SurvivalTimer>();
        if (timer == null) timer = FindObjectOfType<SurvivalTimer>();

        if (carry == null || timer == null)
        {
            Debug.LogWarning("MedicineObjectives: needs a PlayerCarry and a SurvivalTimer in the scene (disabling in this scene).", this);
            enabled = false;
            return;
        }

        carry.Used += OnMedicineCollected;
        timer.Expired += OnTimeExpired;
    }

    private void OnDestroy()
    {
        if (carry != null) carry.Used -= OnMedicineCollected;
        if (timer != null) timer.Expired -= OnTimeExpired;
    }

    private void OnMedicineCollected(HandSide side, Holdable item)
    {
        Collected++;
        Debug.Log($"MedicineObjectives: {Collected} / {requiredMedicines} collected.", this);

        if (AllComplete) CompleteLevel();
    }

    private void OnTimeExpired()
    {
        if (AllComplete)
        {
            CompleteLevel();
        }
        else if (GameManager.Instance != null)
        {
            GameManager.Instance.Die(failMessage);
        }
    }

    private void CompleteLevel()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing || advancing) return;

        advancing = true;
        gm.WinGame(winMessage);
        StartCoroutine(AdvanceAfterDelay());
    }

    private IEnumerator AdvanceAfterDelay()
    {
        if (advanceDelay > 0f)
            yield return new WaitForSecondsRealtime(advanceDelay);

        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(nextSceneName))
        {
            if (Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                SceneManager.LoadScene(nextSceneName);
            }
            else
            {
                Debug.LogError($"MedicineObjectives: scene '{nextSceneName}' is not in Build Settings.", this);
            }
            yield break;
        }

        int nextIndex = SceneManager.GetActiveScene().buildIndex + 1;
        if (nextIndex < SceneManager.sceneCountInBuildSettings)
        {
            SceneManager.LoadScene(nextIndex);
        }
        else
        {
            Debug.LogError("MedicineObjectives: no next scene found in Build Settings. Add your next level in File > Build Settings.", this);
        }
    }
}