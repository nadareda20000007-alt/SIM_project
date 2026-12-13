using System;
using UnityEngine;

/// <summary>
/// The global survival countdown. Counts down only while Playing.
/// When time is up it announces Expired (once). LevelObjectives / MedicineObjectives
/// then decides whether the player advances or dies.
/// Attach to the same object as GameManager.
/// </summary>
public class SurvivalTimer : MonoBehaviour
{
    [SerializeField] private float maxTime = 180f;
    [SerializeField] private string gameOverMessage = "You ran out of time.\nYou did not complete the objectives.";

    [Tooltip("OFF = one continuous countdown. ON = food/water add their Refill Seconds back.")]
    [SerializeField] private bool allowRefill = false;

    public float Remaining { get; private set; }
    public float MaxTime => maxTime;
    public string FailMessage => gameOverMessage;

    /// <summary>Arguments: remaining seconds, max seconds.</summary>
    public event Action<float, float> Changed;

    /// <summary>Fired once when time is up and the level is still undecided.</summary>
    public event Action Expired;

    private bool expiryPending;

    private void Awake()
    {
        Remaining = maxTime;
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;

        if (Remaining > 0f)
        {
            Remaining = Mathf.Max(0f, Remaining - Time.deltaTime);
            Changed?.Invoke(Remaining, maxTime);
        }

        if (Remaining <= 0f) expiryPending = true;
    }

    private void LateUpdate()
    {
        // LateUpdate runs after every Update, so a pickup finished in the final
        // frame has already been counted by now.
        if (!expiryPending) return;
        expiryPending = false;

        GameManager gm = GameManager.Instance;
        if (gm == null || gm.State != GameState.Playing) return;   // already won or ended this frame

        if (Expired != null) Expired.Invoke();
        else gm.Die(gameOverMessage);                              // no objectives script in the scene
    }

    /// <summary>Adds seconds back to the timer. Does nothing unless Allow Refill is on.</summary>
    public void Replenish(float seconds)
    {
        if (!allowRefill || seconds <= 0f) return;

        Remaining = Mathf.Min(maxTime, Remaining + seconds);
        if (Remaining > 0f) expiryPending = false;
        Changed?.Invoke(Remaining, maxTime);
    }
}