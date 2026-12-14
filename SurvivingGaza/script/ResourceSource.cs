using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum ResourceKind { Other, Water, Food }

/// <summary>
/// A food or water source in the world. Needs no collider: the player
/// checks distance against every registered source.
/// Attach to any object (barrel, crate, well, etc.).
/// </summary>
public class ResourceSource : MonoBehaviour
{
    /// <summary>All active sources in the scene.</summary>
    public static readonly List<ResourceSource> All = new List<ResourceSource>();

    // Global one-time lock for Water in the current level (reset on scene load)
    private static bool hasUsedWater = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void InitSceneHook()
    {
        hasUsedWater = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        hasUsedWater = false;
    }

    [Header("Type")]
    [Tooltip("What this counts as for the level goal. 'Other' falls back to Tag or Prompt Verb.")]
    [SerializeField] private ResourceKind kind = ResourceKind.Other;

    [Header("Interaction")]
    [SerializeField] private float interactDistance = 3f;
    [SerializeField] private float interactDuration = 5f;

    [Header("Reward")]
    [Tooltip("Seconds added back to the survival timer.")]
    [SerializeField] private float refillSeconds = 60f;

    [Header("Text")]
    [SerializeField] private string promptVerb = "drink";          // "Press [E] to drink"
    [SerializeField] private string progressLabel = "Drinking...";
    [Tooltip("Leave empty to use 'You found water!' / 'You found food!'.")]
    [SerializeField] private string collectedMessage = "";

    [Header("After Use")]
    [SerializeField] private bool singleUse = true;
    [Tooltip("If true, once any Water source is used, all Water prompts stay permanently hidden for this level.")]
    [SerializeField] private bool lockWaterAfterFirstUse = true;
    [Tooltip("Seconds before it can be used again (ignored if Single Use).")]
    [SerializeField] private float cooldown = 60f;
    [Tooltip("Optional object to hide once a single-use source is consumed.")]
    [SerializeField] private GameObject hideWhenConsumed;

    private float availableAt = 0f;
    private bool hasBeenUsed = false;

    public float InteractDuration => Mathf.Max(0.1f, interactDuration);
    public float RefillSeconds => refillSeconds;
    public string PromptVerb => promptVerb;
    public string ProgressLabel => progressLabel;

    /// <summary>
    /// Returns false if this source was already used, or if Water was already completed.
    /// This stops the interaction prompt from ever showing again.
    /// </summary>
    public bool IsAvailable
    {
        get
        {
            if (hasBeenUsed) return false;
            if (lockWaterAfterFirstUse && Kind == ResourceKind.Water && hasUsedWater) return false;
            return Time.time >= availableAt;
        }
    }

    /// <summary>The resource type. Falls back to Tag, then Prompt Verb if left on 'Other'.</summary>
    public ResourceKind Kind
    {
        get
        {
            if (kind != ResourceKind.Other) return kind;

            string t = gameObject.tag;
            if (t.Equals("Water", StringComparison.OrdinalIgnoreCase)) return ResourceKind.Water;
            if (t.Equals("Food", StringComparison.OrdinalIgnoreCase)) return ResourceKind.Food;

            if (!string.IsNullOrEmpty(promptVerb))
            {
                if (promptVerb.IndexOf("drink", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    promptVerb.IndexOf("water", StringComparison.OrdinalIgnoreCase) >= 0)
                    return ResourceKind.Water;

                if (promptVerb.IndexOf("eat", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    promptVerb.IndexOf("food", StringComparison.OrdinalIgnoreCase) >= 0)
                    return ResourceKind.Food;
            }

            return ResourceKind.Other;
        }
    }

    /// <summary>Message shown when the player finishes collecting this source.</summary>
    public string CollectedMessage
    {
        get
        {
            if (!string.IsNullOrEmpty(collectedMessage)) return collectedMessage;

            switch (Kind)
            {
                case ResourceKind.Water: return "You found water!";
                case ResourceKind.Food: return "You found food!";
                default: return "You found supplies!";
            }
        }
    }

    private void OnEnable()
    {
        if (!All.Contains(this))
            All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    public bool IsInRange(Vector3 position)
    {
        if (!IsAvailable) return false;
        return (position - transform.position).sqrMagnitude <= interactDistance * interactDistance;
    }

    /// <summary>Called by the player when the interaction completes.</summary>
    public void Consume()
    {
        if (!IsAvailable) return;

        // Mark water as permanently used for this level run
        if (Kind == ResourceKind.Water)
        {
            hasUsedWater = true;
        }

        if (singleUse)
        {
            hasBeenUsed = true;
            availableAt = float.PositiveInfinity;
            All.Remove(this);

            // Disable any collider on this object so triggers never fire again
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            // Hide the assigned object, or this object itself if none is assigned
            GameObject toHide = hideWhenConsumed != null ? hideWhenConsumed : gameObject;
            toHide.SetActive(false);

            // Disable this component even if hideWhenConsumed only hid a child mesh
            enabled = false;
        }
        else
        {
            availableAt = Time.time + cooldown;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }
}