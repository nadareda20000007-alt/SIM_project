using UnityEngine;

/// <summary>
/// Level goal: finish BOTH a water and a food interaction.
/// - All tasks done  -> the level is won (win panel + Next button).
/// - Time runs out first -> the player dies and Game Over is shown.
/// Attach to the GameManager object (next to SurvivalTimer).
/// </summary>
public class LevelObjectives : MonoBehaviour
{
    [SerializeField] private PlayerInteractor interactor;   // auto-found if empty
    [SerializeField] private SurvivalTimer timer;           // auto-found if empty
    [SerializeField] private string winMessage = "You have successfully survived level 1!";

    public bool GotWater { get; private set; }
    public bool GotFood { get; private set; }

    /// <summary>True once every required task is done.</summary>
    public bool AllComplete => GotWater && GotFood;

    private void Start()
    {
        if (interactor == null) interactor = FindObjectOfType<PlayerInteractor>();
        if (timer == null) timer = GetComponent<SurvivalTimer>();
        if (timer == null) timer = FindObjectOfType<SurvivalTimer>();

        if (interactor == null || timer == null)
        {
            Debug.LogError("LevelObjectives: needs a PlayerInteractor and a SurvivalTimer in the scene.", this);
            enabled = false;
            return;
        }

        interactor.InteractionFinished += OnInteractionFinished;
        timer.Expired += OnTimeExpired;
    }

    private void OnDestroy()
    {
        if (interactor != null) interactor.InteractionFinished -= OnInteractionFinished;
        if (timer != null) timer.Expired -= OnTimeExpired;
    }

    private void OnInteractionFinished(ResourceSource source, bool completed)
    {
        if (!completed || source == null) return;

        if (source.Kind == ResourceKind.Water) GotWater = true;
        else if (source.Kind == ResourceKind.Food) GotFood = true;
        else
        {
            Debug.LogWarning("LevelObjectives: '" + source.name + "' was collected but its Kind is 'Other', " +
                             "so it does not count. Set Kind to Water or Food on its Resource Source.", source);
        }

        Debug.Log("LevelObjectives: water=" + GotWater + ", food=" + GotFood, this);

        if (AllComplete) CompleteLevel();
    }

    /// <summary>Time is up: advance if everything is done, otherwise the player dies.</summary>
    private void OnTimeExpired()
    {
        if (AllComplete)
        {
            CompleteLevel();   // safety net: tasks finished, so never Game Over
        }
        else if (GameManager.Instance != null)
        {
            Debug.Log("LevelObjectives: time is up and the tasks are not complete (water=" + GotWater + ", food=" + GotFood + ").", this);
            GameManager.Instance.Die(timer.FailMessage);
        }
    }

    private void CompleteLevel()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (gm.State != GameState.Playing)
        {
            Debug.Log("LevelObjectives: all tasks are complete, but the game is already in state " + gm.State + ", so no win.", this);
            return;
        }

        Debug.Log("LevelObjectives: all tasks complete -> Win.", this);
        gm.WinGame(winMessage);   // freezes the game and shows the win panel
    }
}