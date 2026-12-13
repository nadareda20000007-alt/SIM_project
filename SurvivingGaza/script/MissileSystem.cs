using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Randomized diagonal missile attack system with very slow, smooth, dodgeable movement,
/// gentle near-impact slowdown, 3-heart Survivor damage, and bubble death at 0 hearts.
/// Attach to an empty GameObject (e.g. MissileSpawner).
/// </summary>
[DefaultExecutionOrder(50)] // Runs LateUpdate after FollowCamera so camera shake layers cleanly
public class MissileSystem : MonoBehaviour
{
    [Header("Player & Fallback Bubble Death")]
    [Tooltip("Auto-finds 'man' or GameObject tagged 'Player' if left empty.")]
    [SerializeField] private Transform human;
    [SerializeField] private float chestHeight = 1f;
    [SerializeField] private float humanHitRadius = 0.9f;
    [Tooltip("Used as fallback only if no Survivor script is on the player.")]
    [SerializeField] private GameObject bubbleDeathPrefab;
    [SerializeField] private AudioClip deathSound;
    [SerializeField] private float bubbleBeforeGameOverDelay = 1.4f;
    [SerializeField] private string deathMessage = "You were hit by a missile!";

    [Header("Missile")]
    [Tooltip("Drag your 'Missels' prefab/object here. Leave empty to use a built-in capsule.")]
    [SerializeField] private GameObject missilePrefab;
    [Tooltip("Adjust if your model faces the wrong way (e.g. 90, 0, 0).")]
    [SerializeField] private Vector3 prefabRotationOffset = Vector3.zero;
    [Tooltip("CHANGED: Drastically lowered to 2.5 units/sec for slow, easy-to-dodge movement.")]
    [SerializeField] private float moveSpeed = 1f;
    [Range(0f, 0.5f)]
    [SerializeField] private float speedRandomness = 0.15f;
    [SerializeField] private float missileRadius = 0.25f;
    [Tooltip("CHANGED: Increased to 20s so slow missiles don't despawn before reaching the ground.")]
    [SerializeField] private float maxLifetime = 30f;
    [SerializeField] private bool showTrail = true;
    [SerializeField] private Color trailColor = new Color(1f, 0.45f, 0.1f);
    [SerializeField] private LayerMask hitLayers = ~0;
    [SerializeField] private float groundY = 0f;

    [Header("Near-Impact Slowdown")]
    [Tooltip("Distance from the player (in meters) where the missile begins slowing down.")]
    [SerializeField] private float slowdownDistance = 7f;
    [Tooltip("CHANGED: Lowered to 1.2 units/sec so the missile glides gently before impact.")]
    [SerializeField] private float slowdownSpeed = 0.4f;

    [Header("Diagonal Trajectory & Randomization")]
    [SerializeField] private Vector2 spawnHeightRange = new Vector2(6f, 10f);
    [SerializeField] private Vector2 diagonalOffsetRange = new Vector2(8f, 15f);
    [SerializeField] private Vector2 spawnIntervalRange = new Vector2(1.2f, 2.8f);
    [Range(0f, 1f)]
    [SerializeField] private float aimAtPlayerChance = 0.45f;
    [SerializeField] private Vector2 missDistanceRange = new Vector2(2f, 9f);

    [Header("Explosion & Camera Shake")]
    [SerializeField] private float explosionRadius = 3.5f;
    [SerializeField] private GameObject explosionPrefab;
    [SerializeField] private AudioClip explosionSound;
    [SerializeField] private float shakeIntensity = 0.35f;
    [SerializeField] private float shakeDuration = 0.35f;
    [SerializeField] private float maxShakeDistance = 50f;

    private class Shot
    {
        public Transform tr;
        public Vector3 dir;
        public float baseSpeed;
        public float currentSpeed;
        public float age;
    }

    private readonly List<Shot> activeShots = new List<Shot>();
    private readonly Queue<Transform> pool = new Queue<Transform>();

    private Transform missilesRoot;
    private Mesh capsuleMesh;
    private Material fallbackMat;
    private Material trailMat;
    private Transform cam;
    private Vector3 shakeOffset;
    private Coroutine shakeRoutine;
    private Survivor survivor;

    private float nextSpawnTimer;
    private bool humanDead;

    private void Awake()
    {
        missilesRoot = new GameObject("Missiles").transform;

        GameObject tmp = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        capsuleMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
        Destroy(tmp);

        Shader sh = Shader.Find("Universal Render Pipeline/Lit")
                 ?? Shader.Find("Standard")
                 ?? Shader.Find("Sprites/Default");
        fallbackMat = new Material(sh) { color = trailColor };

        Shader tSh = Shader.Find("Sprites/Default");
        if (tSh != null) trailMat = new Material(tSh);

        if (human == null)
        {
            man player = FindObjectOfType<man>();
            if (player != null) human = player.transform;
            else
            {
                GameObject tagged = GameObject.FindGameObjectWithTag("Player");
                if (tagged != null) human = tagged.transform;
            }
        }

        if (human != null)
        {
            survivor = human.GetComponent<Survivor>() ?? FindObjectOfType<Survivor>();
        }

        cam = Camera.main != null ? Camera.main.transform : null;
        ScheduleNextSpawn();
    }

    private void OnDestroy()
    {
        if (fallbackMat != null) Destroy(fallbackMat);
        if (trailMat != null) Destroy(trailMat);
        if (missilesRoot != null) Destroy(missilesRoot.gameObject);
    }

    private void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && gm.State != GameState.Playing)
        {
            if (activeShots.Count > 0) ClearFlyingMissiles();
            return;
        }

        if (!humanDead)
        {
            nextSpawnTimer -= Time.deltaTime;
            if (nextSpawnTimer <= 0f)
            {
                SpawnMissile();
                ScheduleNextSpawn();
            }
        }

        MoveShots();
    }

    private void LateUpdate()
    {
        if (cam != null && shakeOffset.sqrMagnitude > 0.000001f)
            cam.position += shakeOffset;
    }

    private void ScheduleNextSpawn()
    {
        float min = Mathf.Min(spawnIntervalRange.x, spawnIntervalRange.y);
        float max = Mathf.Max(spawnIntervalRange.x, spawnIntervalRange.y);
        nextSpawnTimer = Random.Range(min, max);
    }

    private void SpawnMissile()
    {
        Vector3 target = GetTargetPoint();

        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float horizOffset = Random.Range(
            Mathf.Min(diagonalOffsetRange.x, diagonalOffsetRange.y),
            Mathf.Max(diagonalOffsetRange.x, diagonalOffsetRange.y));

        float spawnYOffset = Random.Range(
            Mathf.Min(spawnHeightRange.x, spawnHeightRange.y),
            Mathf.Max(spawnHeightRange.x, spawnHeightRange.y));

        Vector3 spawnPos = new Vector3(
            target.x + Mathf.Cos(angle) * horizOffset,
            target.y + spawnYOffset,
            target.z + Mathf.Sin(angle) * horizOffset);

        Vector3 dir = (target - spawnPos).normalized;
        // CHANGED: Lowered minimum speed floor to 0.15 so slow moveSpeed values work properly
        float speed = Mathf.Max(0.15f, moveSpeed * Random.Range(1f - speedRandomness, 1f + speedRandomness));

        Transform tr = GetFromPool(spawnPos, dir);
        activeShots.Add(new Shot
        {
            tr = tr,
            dir = dir,
            baseSpeed = speed,
            currentSpeed = speed,
            age = 0f
        });
    }

    private Vector3 GetTargetPoint()
    {
        if (human == null) return new Vector3(transform.position.x, groundY, transform.position.z);

        if (Random.value < aimAtPlayerChance)
            return ChestPoint();

        float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
        float dist = Random.Range(
            Mathf.Min(missDistanceRange.x, missDistanceRange.y),
            Mathf.Max(missDistanceRange.x, missDistanceRange.y));

        float x = human.position.x + Mathf.Cos(angle) * dist;
        float z = human.position.z + Mathf.Sin(angle) * dist;

        float rayStartHeight = Mathf.Max(spawnHeightRange.x, spawnHeightRange.y) + 15f;
        if (Physics.Raycast(new Vector3(x, human.position.y + rayStartHeight, z), Vector3.down, out RaycastHit hit, rayStartHeight + 100f, hitLayers, QueryTriggerInteraction.Ignore))
            return hit.point;

        return new Vector3(x, groundY, z);
    }

    private void MoveShots()
    {
        for (int i = activeShots.Count - 1; i >= 0; i--)
        {
            Shot s = activeShots[i];
            if (s.tr == null) { activeShots.RemoveAt(i); continue; }

            s.age += Time.deltaTime;
            if (s.age > maxLifetime)
            {
                ReturnToPool(s.tr);
                activeShots.RemoveAt(i);
                continue;
            }

            Vector3 from = s.tr.position;

            // CHANGED: Gentle slowdown floor (0.15f) so missiles glide smoothly without freezing
            float targetSpeed = s.baseSpeed;
            if (human != null && !humanDead && slowdownDistance > 0.01f)
            {
                float distToPlayer = Vector3.Distance(from, ChestPoint());
                if (distToPlayer < slowdownDistance)
                {
                    float proximity = 1f - Mathf.Clamp01(distToPlayer / slowdownDistance);
                    float minSpeed = Mathf.Max(0.15f, Mathf.Min(slowdownSpeed, s.baseSpeed));
                    targetSpeed = Mathf.Lerp(s.baseSpeed, minSpeed, proximity);
                }
            }
            s.currentSpeed = Mathf.Lerp(s.currentSpeed, targetSpeed, 1f - Mathf.Exp(-5f * Time.deltaTime));

            float step = s.currentSpeed * Time.deltaTime;
            Vector3 to = from + s.dir * step;

            // 1) Direct player hit
            if (human != null && !humanDead && SegmentHitsPlayer(from, to))
            {
                activeShots.RemoveAt(i);
                Explode(s.tr, ChestPoint(), true);
                continue;
            }

            // 2) Environment collider hit
            if (Physics.SphereCast(from, missileRadius, s.dir, out RaycastHit hit, step, hitLayers, QueryTriggerInteraction.Ignore))
            {
                bool hitPlayer = human != null && !humanDead && hit.collider.transform.IsChildOf(human);
                activeShots.RemoveAt(i);
                Explode(s.tr, hitPlayer ? ChestPoint() : hit.point, hitPlayer);
                continue;
            }

            // 3) Fallback ground plane
            if (to.y <= groundY)
            {
                activeShots.RemoveAt(i);
                Explode(s.tr, new Vector3(to.x, groundY, to.z), false);
                continue;
            }

            s.tr.position = to;
        }
    }

    private void Explode(Transform missileTr, Vector3 center, bool directHit)
    {
        ReturnToPool(missileTr);

        if (explosionPrefab != null)
            Destroy(Instantiate(explosionPrefab, center, Quaternion.identity), 5f);

        if (explosionSound != null)
            AudioSource.PlayClipAtPoint(explosionSound, center);

        TriggerShake(center);

        if (human != null && !humanDead)
        {
            if (directHit || Vector3.Distance(center, ChestPoint()) <= explosionRadius)
            {
                if (survivor != null)
                {
                    survivor.TakeDamage(1);
                    if (survivor.IsDead)
                    {
                        humanDead = true;
                        ClearFlyingMissiles();
                    }
                }
                else
                {
                    TriggerBubbleDeath();
                }
            }
        }
    }

    private void TriggerBubbleDeath()
    {
        if (humanDead) return;
        humanDead = true;

        ClearFlyingMissiles();

        if (bubbleDeathPrefab != null)
            Destroy(Instantiate(bubbleDeathPrefab, ChestPoint(), Quaternion.identity), 5f);

        if (deathSound != null)
            AudioSource.PlayClipAtPoint(deathSound, human.position);

        human.gameObject.SetActive(false);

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

    // ───────────────────────── Helpers & Pooling ─────────────────────────
    private bool SegmentHitsPlayer(Vector3 a, Vector3 b)
    {
        Vector3 c = ChestPoint();
        Vector3 ab = b - a;
        float len2 = ab.sqrMagnitude;
        float t = len2 > 0.0001f ? Mathf.Clamp01(Vector3.Dot(c - a, ab) / len2) : 0f;
        return (a + ab * t - c).sqrMagnitude <= humanHitRadius * humanHitRadius;
    }

    private Vector3 ChestPoint() => human.position + Vector3.up * chestHeight;

    private Transform GetFromPool(Vector3 pos, Vector3 dir)
    {
        Transform tr = null;
        while (pool.Count > 0 && tr == null) tr = pool.Dequeue();
        if (tr == null) tr = BuildMissile();

        tr.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
        tr.gameObject.SetActive(true);

        TrailRenderer trail = tr.GetComponent<TrailRenderer>();
        if (trail != null)
        {
            trail.Clear();
            trail.emitting = showTrail;
        }
        return tr;
    }

    private void ReturnToPool(Transform tr)
    {
        if (tr == null) return;
        tr.gameObject.SetActive(false);
        pool.Enqueue(tr);
    }

    private void ClearFlyingMissiles()
    {
        for (int i = 0; i < activeShots.Count; i++)
            ReturnToPool(activeShots[i].tr);
        activeShots.Clear();
    }

    /// <summary>Stops spawning and hides/clears every active missile (e.g. on Level 3 win).</summary>
    public void StopAndClearAll()
    {
        humanDead = true;
        ClearFlyingMissiles();
        if (missilesRoot != null) missilesRoot.gameObject.SetActive(false);
        enabled = false;
    }

    private Transform BuildMissile()
    {
        var root = new GameObject("Missile");
        root.transform.SetParent(missilesRoot, true);

        if (missilePrefab != null)
        {
            GameObject model = Instantiate(missilePrefab, root.transform, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.Euler(prefabRotationOffset);
            model.SetActive(true);

            // Rigidbodies are set kinematic so gravity/forces never accelerate the missile
            foreach (Collider c in model.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (Rigidbody rb in model.GetComponentsInChildren<Rigidbody>(true)) rb.isKinematic = true;
        }
        else
        {
            var body = new GameObject("Body");
            body.transform.SetParent(root.transform, false);
            body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            body.transform.localScale = new Vector3(missileRadius * 2f, missileRadius * 4f, missileRadius * 2f);
            body.AddComponent<MeshFilter>().sharedMesh = capsuleMesh;
            body.AddComponent<MeshRenderer>().sharedMaterial = fallbackMat;
        }

        if (showTrail && trailMat != null)
        {
            var trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.5f;
            trail.startWidth = missileRadius * 1.5f;
            trail.endWidth = 0f;
            trail.sharedMaterial = trailMat;
            trail.startColor = trailColor;
            trail.endColor = new Color(trailColor.r, trailColor.g, trailColor.b, 0f);
        }
        return root.transform;
    }

    private void TriggerShake(Vector3 pos)
    {
        if (cam == null) return;
        float scaled = shakeIntensity * Mathf.Clamp01(1f - Vector3.Distance(cam.position, pos) / maxShakeDistance);
        if (scaled <= 0.001f) return;

        if (shakeRoutine != null) StopCoroutine(shakeRoutine);
        shakeRoutine = StartCoroutine(DoShake(scaled, shakeDuration));
    }

    private IEnumerator DoShake(float intensity, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            shakeOffset = Random.insideUnitSphere * intensity * (1f - t / duration);
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        shakeOffset = Vector3.zero;
        shakeRoutine = null;
    }
}