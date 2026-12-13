using System.Collections.Generic;
using UnityEngine;

public enum HandSide { Right, Left }
public enum SecondPressAction { PutDown, Use }

/// <summary>
/// Put this on the medicine (or any item the player can carry).
/// No collider is needed: the player checks distance. If the item has colliders or
/// a Rigidbody, they are switched off while it is in a hand and restored when put down.
/// </summary>
public class Holdable : MonoBehaviour
{
    /// <summary>All active holdable items in the scene.</summary>
    public static readonly List<Holdable> All = new List<Holdable>();

    [Header("Pickup")]
    [SerializeField] private string displayName = "Medicine";
    [SerializeField] private float interactDistance = 2.5f;
    [Tooltip("ON = the item vanishes the moment it is picked up (collected, not carried).")]
    [SerializeField] private bool collectOnPickup = true;

    [Header("In the Right Hand (relative to the Right Hand Socket)")]
    [SerializeField] private Vector3 rightPositionOffset = Vector3.zero;
    [SerializeField] private Vector3 rightEulerOffset = Vector3.zero;

    [Header("In the Left Hand (relative to the Left Hand Socket)")]
    [SerializeField] private Vector3 leftPositionOffset = Vector3.zero;
    [SerializeField] private Vector3 leftEulerOffset = Vector3.zero;

    [Header("When the Key Is Pressed Again")]
    [Tooltip("PutDown = the item is placed on the ground. Use = the item is consumed and disappears.")]
    [SerializeField] private SecondPressAction secondPress = SecondPressAction.PutDown;
    [Tooltip("When put down, the item rests this far above the ground (about half its height if its pivot is in the middle).")]
    [SerializeField] private float groundOffset = 0.05f;

    public string DisplayName => displayName;
    public bool CollectOnPickup => collectOnPickup;
    public SecondPressAction SecondPress => secondPress;
    public float GroundOffset => groundOffset;
    public bool IsHeld { get; private set; }

    private Collider[] colliders;
    private Rigidbody body;
    private bool bodyWasKinematic;

    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider>(true);
        body = GetComponent<Rigidbody>();
        bodyWasKinematic = body != null && body.isKinematic;
    }

    private void OnEnable() => All.Add(this);
    private void OnDisable() => All.Remove(this);

    public bool IsInRange(Vector3 position)
    {
        return (position - transform.position).sqrMagnitude <= interactDistance * interactDistance;
    }

    /// <summary>Puts the item in the given hand.</summary>
    public void AttachTo(Transform socket, HandSide side)
    {
        IsHeld = true;
        SetPhysics(false);

        Vector3 position = side == HandSide.Right ? rightPositionOffset : leftPositionOffset;
        Vector3 euler = side == HandSide.Right ? rightEulerOffset : leftEulerOffset;

        transform.SetParent(socket, true);
        transform.localPosition = position;
        transform.localRotation = Quaternion.Euler(euler);
    }

    /// <summary>Takes the item out of the hand and places it in the world.</summary>
    public void Release(Vector3 position, Quaternion rotation)
    {
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(position, rotation);

        IsHeld = false;
        SetPhysics(true);
    }

    /// <summary>The item is used up or collected: it is removed from the scene's pickups.</summary>
    public void Use()
    {
        IsHeld = false;
        gameObject.SetActive(false);
    }

    private void SetPhysics(bool on)
    {
        foreach (Collider c in colliders)
        {
            if (c != null) c.enabled = on;
        }

        if (body == null) return;

        if (on)
        {
            body.isKinematic = bodyWasKinematic;
            if (!bodyWasKinematic)
            {
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }
        else
        {
            body.isKinematic = true;
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, interactDistance);
    }
}