using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Level 3 boat progression with clean re-boarding:
///   - B: Craft boat from woods.
///   - M (when near boat): Board / re-enter boat (snaps to sittingPosition, attaches oar, disables walking).
///   - D (hold): Drive boat smoothly across both Plane/land and Lake/water.
///   - F (press): Exit boat.
///       * Mid-lake -> resets isOnBoat = false, restores walking, and allows re-entering with M.
///       * At lake end -> lands player safely on final plane, clears missiles, plays victory music, shows Final Panel.
/// </summary>
public class Level3BoatMechanic : MonoBehaviour
{
    public enum BoatPhase { FindingWoods, Crafting, ReadyToBoard, OnBoat, Completed }

    [Header("Scene References")]
    [SerializeField] private GameObject woodsAsset;
    [SerializeField] private GameObject boatAsset;
    [Tooltip("Child Transform inside the boat where the player sits when pressing M.")]
    [SerializeField] private Transform sittingPosition;
    [SerializeField] private GameObject oarAsset;
    [Tooltip("Target point on the far side of the lake. If empty, D drives straight forward.")]
    [SerializeField] private Transform destination;

    [Header("Boarding & Input Guard")]
    [Tooltip("How close (in meters) the player must be to the boat to press M and board/re-enter.")]
    [SerializeField] private float boardDistance = 4.5f;
    [Tooltip("Brief cooldown so M and F cannot fire on the same frame.")]
    [SerializeField] private float inputCooldown = 0.2f;

    [Header("End of Lake & Safe Landing")]
    [SerializeField] private Transform lakeEndZone;
    [SerializeField] private float lakeEndRadius = 2.5f;
    [SerializeField] private bool stopDrivingAtLakeEnd = true;
    [SerializeField] private Transform safeLandingPoint;
    [SerializeField] private float landingHeightOffset = 0.1f;

    [Header("Final UI Panel & HUD Hiding (Non-Freezing)")]
    [SerializeField] private GameObject finalWinPanel;
    [SerializeField] private TMP_Text finalWinText;
    [SerializeField] private string survivalMessage = "You survived the game safely!";
    [SerializeField] private GameObject timerHudObject;
    [SerializeField] private GameObject timerTextObject;
    [SerializeField] private GameObject heartHudObject;

    [Header("Missiles & Victory Music")]
    [SerializeField] private MissileSystem missileSystem;
    [SerializeField] private AudioSource victoryAudioSource;
    [SerializeField] private AudioClip victoryMusicClip;
    [SerializeField] private AudioSource backgroundAudioToStop;

    [Header("Mid-Lake Exit")]
    [SerializeField] private float midLakeExitSideOffset = 1.8f;

    [Header("Oar Attachment (optional)")]
    [SerializeField] private Transform oarHandSocket;
    [SerializeField] private bool attachOarToRightHand = false;

    [Header("Sitting Animation (optional)")]
    [SerializeField] private string sittingAnimBool = "IsSitting";

    [Header("Smooth Boat Movement & Buoyancy")]
    [SerializeField] private float moveSpeed = 12f;
    [SerializeField] private float turnSpeed = 2.5f;
    [SerializeField] private bool enableWaterBob = true;
    [SerializeField] private float bobHeight = 0.08f;
    [SerializeField] private float bobSpeed = 1.6f;
    [SerializeField] private float rockAngle = 1.5f;

    [Header("UI Prompt (optional if UIManager handles it)")]
    [SerializeField] private TMP_Text promptText;
    [SerializeField] private string craftPrompt = "Press [B] to make a boat";
    [SerializeField] private string boardPrompt = "Press [M] to board";
    [SerializeField] private string drivePrompt = "Hold [D] to drive | Press [F] to exit";
    [SerializeField] private string exitAtEndPrompt = "Press [F] to get out safely";

    public BoatPhase CurrentPhase { get; private set; } = BoatPhase.FindingWoods;
    public bool IsOnBoat => isOnBoat;
    public bool IsAtLakeEnd => isAtLakeEnd;
    public bool HasWon => hasWon;

    public event Action<string> PromptChanged;

    private Transform playerTransform;
    private CharacterController playerController;
    private man playerMovement;
    private Animator playerAnimator;

    private bool playerInZone;
    private bool isOnBoat;
    private bool isAtLakeEnd;
    private bool hasWon;
    private float nextInputTime;

    private Vector3 logicalPos;
    private Quaternion logicalRot;
    private Vector3 oarStartLocalPos;
    private Quaternion oarStartLocalRot;
    private float bobTimer;

    private void Start()
    {
        if (boatAsset != null)
        {
            PrepareBoatPhysics();
            logicalPos = boatAsset.transform.position;
            logicalRot = boatAsset.transform.rotation;
            boatAsset.SetActive(false);
        }

        if (oarAsset != null)
        {
            oarStartLocalPos = oarAsset.transform.localPosition;
            oarStartLocalRot = oarAsset.transform.localRotation;
            oarAsset.SetActive(false);
        }

        if (finalWinPanel != null) finalWinPanel.SetActive(false);
        if (missileSystem == null) missileSystem = FindObjectOfType<MissileSystem>();
        SetPrompt(null);
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.State != GameState.Playing) return;

        switch (CurrentPhase)
        {
            case BoatPhase.Crafting:
                if (playerInZone && Time.time >= nextInputTime && Input.GetKeyDown(KeyCode.B))
                    CraftBoat();
                break;

            case BoatPhase.ReadyToBoard:
                ApplyBuoyancyVisual();

                // Allow boarding / re-entering with M whenever the player is near the boat
                bool nearBoat = IsPlayerNearBoat();
                SetPrompt(nearBoat ? boardPrompt : null);

                if (nearBoat && !isOnBoat && Time.time >= nextInputTime && Input.GetKeyDown(KeyCode.M))
                    BoardBoat();
                break;

            case BoatPhase.OnBoat:
                if (!isOnBoat) break;

                if (Time.time >= nextInputTime && Input.GetKeyDown(KeyCode.F))
                {
                    ExitBoat();
                    break;
                }

                bool canDrive = !stopDrivingAtLakeEnd || !isAtLakeEnd;
                if (Input.GetKey(KeyCode.D) && canDrive)
                    DriveBoat();
                else
                    ApplyBuoyancyVisual();
                break;

            case BoatPhase.Completed:
                ApplyBuoyancyVisual();
                break;
        }
    }

    private bool IsPlayerNearBoat()
    {
        if (boatAsset == null) return false;

        if (playerTransform == null)
        {
            man m = FindObjectOfType<man>();
            if (m != null) CachePlayer(m.GetComponent<Collider>());
        }

        if (playerTransform == null) return false;
        return Vector3.Distance(playerTransform.position, boatAsset.transform.position) <= boardDistance;
    }

    private void PrepareBoatPhysics()
    {
        foreach (Rigidbody rb in boatAsset.GetComponentsInChildren<Rigidbody>(true))
        {
            rb.useGravity = false;
            rb.isKinematic = true;
        }

        foreach (Collider col in boatAsset.GetComponentsInChildren<Collider>(true))
        {
            col.isTrigger = true;
        }
    }

    // ───────────────────────── Trigger Detection ─────────────────────────
    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;

        playerInZone = true;
        CachePlayer(other);

        if (CurrentPhase == BoatPhase.FindingWoods)
        {
            CurrentPhase = BoatPhase.Crafting;
            SetPrompt(craftPrompt);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;

        playerInZone = false;

        if (CurrentPhase == BoatPhase.Crafting)
        {
            CurrentPhase = BoatPhase.FindingWoods;
            SetPrompt(null);
        }
    }

    private void CachePlayer(Collider other)
    {
        if (other == null || playerTransform != null) return;

        man m = other.GetComponentInParent<man>();
        playerTransform = m != null ? m.transform : other.transform;
        playerController = playerTransform.GetComponent<CharacterController>();
        playerMovement = playerTransform.GetComponent<man>();
        playerAnimator = playerTransform.GetComponentInChildren<Animator>();
    }

    private static bool IsPlayer(Collider other)
    {
        return other.CompareTag("Player") || other.GetComponentInParent<man>() != null;
    }

    // ───────────────────────── Craft, Board & Exit ─────────────────────────
    private void CraftBoat()
    {
        nextInputTime = Time.time + inputCooldown;

        if (woodsAsset != null) woodsAsset.SetActive(false);
        if (boatAsset != null)
        {
            PrepareBoatPhysics();
            boatAsset.SetActive(true);
            logicalPos = boatAsset.transform.position;
            logicalRot = boatAsset.transform.rotation;
        }

        CurrentPhase = BoatPhase.ReadyToBoard;
        SetPrompt(boardPrompt);
    }

    private void BoardBoat()
    {
        if (boatAsset == null || isOnBoat) return;

        nextInputTime = Time.time + inputCooldown;
        isOnBoat = true;
        CurrentPhase = BoatPhase.OnBoat;

        CheckLakeEnd();
        SetPrompt(isAtLakeEnd ? exitAtEndPrompt : drivePrompt);

        // Snap cleanly to sittingPosition and lock player to the boat
        if (playerTransform != null)
        {
            Transform seat = sittingPosition != null ? sittingPosition : boatAsset.transform;
            Vector3 oldPos = playerTransform.position;

            if (playerMovement != null) playerMovement.enabled = false;
            if (playerController != null) playerController.enabled = false;

            playerTransform.SetParent(null, true);
            playerTransform.SetPositionAndRotation(seat.position, seat.rotation);
            playerTransform.SetParent(boatAsset.transform, true);

            if (Camera.main != null)
                Camera.main.transform.position += (seat.position - oldPos);

            if (playerAnimator != null)
            {
                SetAnimFloat("Speed", 0f);
                SetAnimBool(sittingAnimBool, true);
            }
        }

        // Re-enable and cleanly attach the oar on every entry
        if (oarAsset != null)
        {
            oarAsset.SetActive(true);

            Transform hand = oarHandSocket;
            if (hand == null && attachOarToRightHand && playerAnimator != null && playerAnimator.isHuman)
                hand = playerAnimator.GetBoneTransform(HumanBodyBones.RightHand);

            if (hand != null)
            {
                oarAsset.transform.SetParent(hand, false);
                oarAsset.transform.localPosition = Vector3.zero;
                oarAsset.transform.localRotation = Quaternion.identity;
            }
            else
            {
                oarAsset.transform.SetParent(boatAsset.transform, false);
                oarAsset.transform.localPosition = oarStartLocalPos;
                oarAsset.transform.localRotation = oarStartLocalRot;
            }
        }

        logicalPos = boatAsset.transform.position;
        logicalRot = boatAsset.transform.rotation;
    }

    private void ExitBoat()
    {
        if (!isOnBoat) return;

        nextInputTime = Time.time + inputCooldown;
        isOnBoat = false;
        SetPrompt(null);

        if (oarAsset != null)
        {
            oarAsset.transform.SetParent(boatAsset.transform, false);
            oarAsset.transform.localPosition = oarStartLocalPos;
            oarAsset.transform.localRotation = oarStartLocalRot;
            oarAsset.SetActive(false);
        }

        if (isAtLakeEnd)
        {
            LandSafelyAtEnd();
        }
        else
        {
            // Mid-lake exit: unparent, restore controls, and allow re-boarding with M
            if (playerTransform != null)
            {
                Vector3 oldPos = playerTransform.position;
                playerTransform.SetParent(null, true);

                Vector3 dropPos = boatAsset.transform.position + boatAsset.transform.right * midLakeExitSideOffset + Vector3.up * 0.5f;
                Quaternion dropRot = Quaternion.Euler(0f, playerTransform.eulerAngles.y, 0f);
                playerTransform.SetPositionAndRotation(dropPos, dropRot);

                if (Camera.main != null)
                    Camera.main.transform.position += (dropPos - oldPos);

                if (playerAnimator != null)
                    SetAnimBool(sittingAnimBool, false);

                if (playerController != null) playerController.enabled = true;
                if (playerMovement != null) playerMovement.enabled = true;
            }

            CurrentPhase = BoatPhase.ReadyToBoard;
        }
    }

    // ───────────────────────── Safe Landing, Clear Missiles & Victory Music ─────────────────────────
    private void LandSafelyAtEnd()
    {
        if (hasWon) return;
        hasWon = true;
        CurrentPhase = BoatPhase.Completed;

        if (playerTransform != null)
        {
            Vector3 oldPos = playerTransform.position;
            playerTransform.SetParent(null, true);

            Vector3 landPos = safeLandingPoint != null
                ? safeLandingPoint.position + Vector3.up * landingHeightOffset
                : boatAsset.transform.position + Vector3.up * 0.5f;

            Quaternion landRot = safeLandingPoint != null
                ? Quaternion.Euler(0f, safeLandingPoint.eulerAngles.y, 0f)
                : Quaternion.Euler(0f, playerTransform.eulerAngles.y, 0f);

            playerTransform.SetPositionAndRotation(landPos, landRot);

            if (Camera.main != null)
                Camera.main.transform.position += (landPos - oldPos);

            if (playerAnimator != null)
            {
                SetAnimBool(sittingAnimBool, false);
                SetAnimFloat("Speed", 0f);
            }

            if (playerController != null) playerController.enabled = true;
            if (playerMovement != null) playerMovement.enabled = true;
        }

        if (missileSystem == null) missileSystem = FindObjectOfType<MissileSystem>();
        if (missileSystem != null) missileSystem.StopAndClearAll();

        if (backgroundAudioToStop != null) backgroundAudioToStop.Stop();

        if (victoryAudioSource != null && victoryMusicClip != null)
        {
            victoryAudioSource.clip = victoryMusicClip;
            victoryAudioSource.Play();
        }

        if (timerHudObject != null) timerHudObject.SetActive(false);
        if (timerTextObject != null) timerTextObject.SetActive(false);
        if (heartHudObject != null) heartHudObject.SetActive(false);

        if (GameManager.Instance != null && GameManager.Instance.Timer != null)
            GameManager.Instance.Timer.enabled = false;

        if (finalWinPanel != null)
        {
            finalWinPanel.SetActive(true);
            finalWinPanel.transform.SetAsLastSibling();

            if (finalWinText != null)
            {
                finalWinText.gameObject.SetActive(true);
                finalWinText.text = survivalMessage;
            }
        }

        Time.timeScale = 1f;
    }

    // ───────────────────────── Driving & Lake End Check ─────────────────────────
    private void DriveBoat()
    {
        Transform target = destination != null ? destination : lakeEndZone;

        if (target != null)
        {
            Vector3 targetPos = target.position;
            Vector3 flatDir = targetPos - logicalPos;
            flatDir.y = 0f;

            if (flatDir.sqrMagnitude > 0.001f && turnSpeed > 0f)
            {
                Quaternion targetRot = Quaternion.LookRotation(flatDir);
                logicalRot = Quaternion.Slerp(logicalRot, targetRot, turnSpeed * Time.deltaTime);
            }

            logicalPos = Vector3.MoveTowards(logicalPos, targetPos, moveSpeed * Time.deltaTime);
        }
        else
        {
            Vector3 forward = logicalRot * Vector3.forward;
            forward.y = 0f;
            logicalPos += forward.normalized * (moveSpeed * Time.deltaTime);
        }

        ApplyBuoyancyVisual();

        CheckLakeEnd();
        if (isAtLakeEnd)
        {
            SetPrompt(exitAtEndPrompt);
        }
    }

    private void CheckLakeEnd()
    {
        Transform endPoint = lakeEndZone != null ? lakeEndZone : destination;
        if (endPoint == null) return;

        float distXZ = Vector2.Distance(
            new Vector2(logicalPos.x, logicalPos.z),
            new Vector2(endPoint.position.x, endPoint.position.z));

        if (distXZ <= lakeEndRadius)
        {
            isAtLakeEnd = true;
        }
    }

    private void ApplyBuoyancyVisual()
    {
        if (boatAsset == null) return;

        Transform boatTr = boatAsset.transform;
        if (!enableWaterBob)
        {
            boatTr.SetPositionAndRotation(logicalPos, logicalRot);
            return;
        }

        bobTimer += Time.deltaTime;
        float bobOffset = Mathf.Sin(bobTimer * bobSpeed) * bobHeight;
        float rock = Mathf.Sin(bobTimer * bobSpeed * 0.8f) * rockAngle;

        boatTr.position = logicalPos + Vector3.up * bobOffset;
        boatTr.rotation = logicalRot * Quaternion.Euler(0f, 0f, rock);
    }

    // ───────────────────────── Helpers ─────────────────────────
    private void SetPrompt(string message)
    {
        PromptChanged?.Invoke(message);

        if (promptText == null) return;

        if (string.IsNullOrEmpty(message))
            promptText.gameObject.SetActive(false);
        else
        {
            promptText.text = message;
            promptText.gameObject.SetActive(true);
        }
    }

    private void SetAnimFloat(string param, float value)
    {
        if (playerAnimator.runtimeAnimatorController == null) return;
        foreach (AnimatorControllerParameter p in playerAnimator.parameters)
        {
            if (p.name == param && p.type == AnimatorControllerParameterType.Float)
            {
                playerAnimator.SetFloat(param, value);
                return;
            }
        }
    }

    private void SetAnimBool(string param, bool value)
    {
        if (string.IsNullOrEmpty(param) || playerAnimator.runtimeAnimatorController == null) return;
        foreach (AnimatorControllerParameter p in playerAnimator.parameters)
        {
            if (p.name == param && p.type == AnimatorControllerParameterType.Bool)
            {
                playerAnimator.SetBool(param, value);
                return;
            }
        }
    }
}