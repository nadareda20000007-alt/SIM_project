using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Single-key item pickup / use:
///   Press M near an item -> plays the pickup animation, then collects the item
///   (if Collect On Pickup is ticked on it) or attaches it to the hand.
///   Press M again while holding -> plays the put-down animation and places/uses the item.
/// Only works while the game is in the Playing state. Attach to the Survivor (same object as 'man').
/// </summary>
public class PlayerCarry : MonoBehaviour
{
    [Header("Controls")]
    [SerializeField] private KeyCode takeKey = KeyCode.M;

    [Header("Hand Socket & Animator")]
    [Tooltip("Empty object placed in the hand. If empty, the Humanoid Right Hand bone is used.")]
    [SerializeField] private Transform handSocket;
    [SerializeField] private string pickUpTrigger = "PickUpRight";
    [SerializeField] private string dropTrigger = "DropRight";
    [SerializeField] private string holdingBool = "HoldingRight";

    [Header("Timing")]
    [Tooltip("Seconds into the pickup animation when the item is collected / snaps into the hand.")]
    [SerializeField] private float attachDelay = 0.5f;
    [Tooltip("Seconds into the put-down animation when the item leaves the hand.")]
    [SerializeField] private float releaseDelay = 0.3f;
    [Tooltip("Ignores the key for this long after a press, so the animation can finish.")]
    [SerializeField] private float actionLockSeconds = 1f;

    [Header("Put Down")]
    [SerializeField] private float dropForward = 0.8f;
    [SerializeField] private float dropSideOffset = 0.3f;
    [SerializeField] private LayerMask groundMask = ~0;

    [Header("Prompt (optional)")]
    [Tooltip("A TMP text for '[M] take Medicine'. Use a separate text from PromptText.")]
    [SerializeField] private TMP_Text promptText;

    public bool IsHolding => held != null;
    public Holdable HeldItem => held;

    public event Action<HandSide, Holdable> PickedUp;
    public event Action<HandSide, Holdable> PutDown;
    /// <summary>Fired when an item is used up OR collected (it disappears).</summary>
    public event Action<HandSide, Holdable> Used;

    private Animator animator;
    private readonly Dictionary<string, AnimatorControllerParameterType> animParams =
        new Dictionary<string, AnimatorControllerParameterType>();

    private Holdable held;
    private Holdable pending;
    private float busyUntil;

    private void OnValidate()
    {
        actionLockSeconds = Mathf.Max(0.1f, actionLockSeconds);
        attachDelay = Mathf.Clamp(attachDelay, 0f, actionLockSeconds);
        releaseDelay = Mathf.Clamp(releaseDelay, 0f, actionLockSeconds);
    }

    private void Start()
    {
        animator = GetComponentInChildren<Animator>();

        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
                animParams[p.name] = p.type;

            if (animator.isHuman && handSocket == null)
                handSocket = animator.GetBoneTransform(HumanBodyBones.RightHand);

            CheckParameters();
        }
        else
        {
            Debug.LogWarning("PlayerCarry: no Animator found, so no animations will play.", this);
        }
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.State != GameState.Playing)
        {
            SetPrompt(null);
            return;
        }

        Holdable candidate = FindNearest();
        UpdatePrompt(candidate);

        if (Time.time < busyUntil || !Input.GetKeyDown(takeKey)) return;

        if (held != null)
        {
            BeginPutDown();
        }
        else if (candidate != null)
        {
            if (!candidate.CollectOnPickup && handSocket == null)
            {
                Debug.LogError("PlayerCarry: no Hand Socket assigned, so non-collectible items cannot be held.", this);
                return;
            }
            BeginPickup(candidate);
        }
    }

    // ---------- Pick up / take ----------

    private void BeginPickup(Holdable item)
    {
        pending = item;
        busyUntil = Time.time + actionLockSeconds;

        ResetTrigger(dropTrigger);
        SetTrigger(pickUpTrigger);

        StartCoroutine(AttachAfterDelay());
    }

    private IEnumerator AttachAfterDelay()
    {
        yield return new WaitForSeconds(attachDelay);
        AttachPending();
    }

    public void AnimationEvent_Grab() => AttachPending();
    public void AnimationEvent_GrabRight() => AttachPending();

    private void AttachPending()
    {
        if (pending == null) return;

        Holdable item = pending;
        pending = null;

        // Collected: the item disappears and is never held
        if (item.CollectOnPickup)
        {
            item.Use();
            Used?.Invoke(HandSide.Right, item);
            return;
        }

        held = item;
        held.AttachTo(handSocket, HandSide.Right);
        SetBool(holdingBool, true);
        PickedUp?.Invoke(HandSide.Right, held);
    }

    // ---------- Put down / use ----------

    private void BeginPutDown()
    {
        Holdable item = held;
        held = null;
        busyUntil = Time.time + actionLockSeconds;

        SetBool(holdingBool, false);
        ResetTrigger(pickUpTrigger);
        SetTrigger(dropTrigger);

        StartCoroutine(ReleaseAfterDelay(item));
    }

    private IEnumerator ReleaseAfterDelay(Holdable item)
    {
        yield return new WaitForSeconds(releaseDelay);

        if (item.SecondPress == SecondPressAction.Use)
        {
            item.Use();
            Used?.Invoke(HandSide.Right, item);
        }
        else
        {
            item.Release(GroundPoint(item), Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
            PutDown?.Invoke(HandSide.Right, item);
        }
    }

    private Vector3 GroundPoint(Holdable item)
    {
        Vector3 spot = transform.position + transform.forward * dropForward + transform.right * dropSideOffset;

        if (Physics.Raycast(spot + Vector3.up * 1.5f, Vector3.down, out RaycastHit hit, 5f, groundMask, QueryTriggerInteraction.Ignore))
        {
            return hit.point + Vector3.up * item.GroundOffset;
        }
        return spot + Vector3.up * item.GroundOffset;
    }

    // ---------- Finding items ----------

    private Holdable FindNearest()
    {
        Holdable best = null;
        float bestSqr = float.MaxValue;

        foreach (Holdable h in Holdable.All)
        {
            if (h.IsHeld || h == pending) continue;
            if (!h.IsInRange(transform.position)) continue;

            float d = (h.transform.position - transform.position).sqrMagnitude;
            if (d < bestSqr)
            {
                bestSqr = d;
                best = h;
            }
        }
        return best;
    }

    // ---------- Prompt ----------

    private void UpdatePrompt(Holdable candidate)
    {
        if (Time.time < busyUntil)
        {
            SetPrompt(null);
            return;
        }

        if (held != null)
        {
            string verb = held.SecondPress == SecondPressAction.Use ? "use" : "put down";
            SetPrompt($"[{takeKey}] {verb} {held.DisplayName}");
        }
        else if (candidate != null)
        {
            string verb = candidate.CollectOnPickup ? "take" : "pick up";
            SetPrompt($"[{takeKey}] {verb} {candidate.DisplayName}");
        }
        else
        {
            SetPrompt(null);
        }
    }

    private void SetPrompt(string text)
    {
        if (promptText == null) return;

        if (string.IsNullOrEmpty(text))
        {
            if (promptText.gameObject.activeSelf) promptText.gameObject.SetActive(false);
            return;
        }

        promptText.text = text;
        if (!promptText.gameObject.activeSelf) promptText.gameObject.SetActive(true);
    }

    // ---------- Animator helpers ----------

    private void CheckParameters()
    {
        if (!Has(pickUpTrigger, AnimatorControllerParameterType.Trigger))
            Debug.LogWarning($"PlayerCarry: the Animator has no Trigger named '{pickUpTrigger}'. The item will still be taken, but no animation plays.", this);
        if (!Has(dropTrigger, AnimatorControllerParameterType.Trigger))
            Debug.LogWarning($"PlayerCarry: the Animator has no Trigger named '{dropTrigger}'.", this);
        if (!Has(holdingBool, AnimatorControllerParameterType.Bool))
            Debug.LogWarning($"PlayerCarry: the Animator has no Bool named '{holdingBool}'.", this);
    }

    private bool Has(string name, AnimatorControllerParameterType type)
    {
        return !string.IsNullOrEmpty(name)
            && animParams.TryGetValue(name, out AnimatorControllerParameterType found)
            && found == type;
    }

    private void SetTrigger(string name)
    {
        if (animator != null && Has(name, AnimatorControllerParameterType.Trigger)) animator.SetTrigger(name);
    }

    private void ResetTrigger(string name)
    {
        if (animator != null && Has(name, AnimatorControllerParameterType.Trigger)) animator.ResetTrigger(name);
    }

    private void SetBool(string name, bool value)
    {
        if (animator != null && Has(name, AnimatorControllerParameterType.Bool)) animator.SetBool(name, value);
    }
}