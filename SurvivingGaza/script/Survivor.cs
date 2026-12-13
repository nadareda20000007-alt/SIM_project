using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Pure player gameplay logic: 3-heart health, i-frames, medicine healing/win count (2),
/// non-lethal hurt feedback (blink + small bubble burst), and lethal bubble death at 0 hearts.
/// Attach to the player (same object as 'man' and 'PlayerCarry').
/// </summary>
public class Survivor : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 3;
    [Tooltip("Grace period after a hit so one missile cannot drain multiple hearts.")]
    [SerializeField] private float invincibilitySeconds = 1f;

    [Header("Hurt Feedback (Health > 0)")]
    [Tooltip("Small bubble burst prefab spawned on non-lethal hits.")]
    [SerializeField] private GameObject hitBubblePrefab;
    [SerializeField] private AudioClip hitSound;
    [Tooltip("Optional Animator Trigger name for a hurt reaction (ignored if not in Animator).")]
    [SerializeField] private string hurtTrigger = "Hurt";
    [SerializeField] private float blinkInterval = 0.1f;
    [Tooltip("Leave empty to auto-find all Renderers on the player.")]
    [SerializeField] private Renderer[] renderers;

    [Header("Bubble Death (Health <= 0)")]
    [SerializeField] private float chestHeight = 1f;
    [Tooltip("Full bubble burst prefab spawned when all 3 hearts are lost.")]
    [SerializeField] private GameObject bubbleDeathPrefab;
    [SerializeField] private AudioClip deathSound;
    [SerializeField] private float bubbleBeforeGameOverDelay = 1.4f;
    [SerializeField] private string deathMessage = "You were hit by a missile!";

    [Header("Medicine Goal")]
    [SerializeField] private int requiredMedicines = 2;
    [SerializeField] private string winMessage = "You collected all the medicine!";

    [Header("References (auto-found if empty)")]
    [SerializeField] private PlayerCarry carry;

    public int CurrentHealth { get; private set; }
    public int MaxHealth => maxHealth;
    public int MedicinesCollected { get; private set; }
    public bool IsDead => CurrentHealth <= 0;

    /// <summary>Fired whenever CurrentHealth changes; UIManager listens to this.</summary>
    public event Action<int> HealthChanged;

    private Animator animator;
    private Coroutine blinkRoutine;
    private float invincibleUntil;
    private bool deathTriggered;

    private void Awake()
    {
        CurrentHealth = maxHealth;
        animator = GetComponentInChildren<Animator>();

        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<Renderer>(true);
    }

    private void Start()
    {
        if (carry == null) carry = GetComponent<PlayerCarry>();
        if (carry == null) carry = FindObjectOfType<PlayerCarry>();
        if (carry != null) carry.Used += OnMedicinePickedUp;

        HealthChanged?.Invoke(CurrentHealth);
    }

    private void OnDestroy()
    {
        if (carry != null) carry.Used -= OnMedicinePickedUp;
    }

    private void OnDisable()
    {
        SetRenderersVisible(true);
    }

    /// <summary>Removes 1 heart. Plays hurt feedback if alive, or bubble death if 0 hearts.</summary>
    public bool TakeDamage(int amount = 1)
    {
        if (deathTriggered || amount <= 0 || Time.time < invincibleUntil) return false;

        GameManager gm = GameManager.Instance;
        if (gm != null && gm.State != GameState.Playing) return false;

        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        invincibleUntil = Time.time + invincibilitySeconds;

        HealthChanged?.Invoke(CurrentHealth);

        if (CurrentHealth > 0)
        {
            PlayHurtFeedback();
        }
        else
        {
            Die();
        }

        return true;
    }

    /// <summary>Restores 1 heart (capped at maxHealth = 3).</summary>
    public void Heal(int amount = 1)
    {
        if (deathTriggered || amount <= 0 || CurrentHealth >= maxHealth) return;

        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        HealthChanged?.Invoke(CurrentHealth);
    }

    private void OnMedicinePickedUp(HandSide side, Holdable item)
    {
        MedicinesCollected++;
        Heal(1);

        if (MedicinesCollected >= requiredMedicines && GameManager.Instance != null)
        {
            GameManager.Instance.WinGame(winMessage);
        }
    }

    // ───────────────────────── Non-Lethal Hit (Health > 0) ─────────────────────────
    private void PlayHurtFeedback()
    {
        // Spawn a small bubble burst while keeping the player visible and active
        if (hitBubblePrefab != null)
        {
            Vector3 burstPos = transform.position + Vector3.up * chestHeight;
            Destroy(Instantiate(hitBubblePrefab, burstPos, Quaternion.identity), 3f);
        }

        if (hitSound != null)
            AudioSource.PlayClipAtPoint(hitSound, transform.position);

        if (animator != null && HasTrigger(hurtTrigger))
            animator.SetTrigger(hurtTrigger);

        if (blinkRoutine != null) StopCoroutine(blinkRoutine);
        blinkRoutine = StartCoroutine(BlinkDuringInvincibility());
    }

    private IEnumerator BlinkDuringInvincibility()
    {
        float interval = Mathf.Max(0.04f, blinkInterval);
        bool visible = true;

        while (Time.time < invincibleUntil)
        {
            visible = !visible;
            SetRenderersVisible(visible);
            yield return new WaitForSeconds(interval);
        }

        SetRenderersVisible(true);
        blinkRoutine = null;
    }

    // ───────────────────────── Lethal Hit (Health <= 0) ─────────────────────────
    private void Die()
    {
        if (deathTriggered) return;
        deathTriggered = true;

        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
            blinkRoutine = null;
        }

        // Spawn full bubble death effect at chest height
        if (bubbleDeathPrefab != null)
        {
            Vector3 burstPos = transform.position + Vector3.up * chestHeight;
            Destroy(Instantiate(bubbleDeathPrefab, burstPos, Quaternion.identity), 5f);
        }

        if (deathSound != null)
            AudioSource.PlayClipAtPoint(deathSound, transform.position);

        // Hide player mesh and freeze controls/gravity completely
        gameObject.SetActive(false);

        if (GameManager.Instance != null)
            GameManager.Instance.StartCoroutine(ShowGameOverAfterBubbles());
    }

    private IEnumerator ShowGameOverAfterBubbles()
    {
        if (bubbleBeforeGameOverDelay > 0f)
            yield return new WaitForSeconds(bubbleBeforeGameOverDelay);

        if (GameManager.Instance != null)
            GameManager.Instance.GameOver(deathMessage);
    }

    // ───────────────────────── Helpers ─────────────────────────
    private void SetRenderersVisible(bool visible)
    {
        if (renderers == null) return;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null) renderers[i].enabled = visible;
        }
    }

    private bool HasTrigger(string triggerName)
    {
        if (string.IsNullOrEmpty(triggerName) || animator.runtimeAnimatorController == null) return false;
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == triggerName && p.type == AnimatorControllerParameterType.Trigger) return true;
        }
        return false;
    }
}