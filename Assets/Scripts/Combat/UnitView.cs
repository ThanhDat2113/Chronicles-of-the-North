using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class UnitView : MonoBehaviour
{
    [Header("References")]
    public SpriteRenderer spriteRenderer;
    public Animator animator;
    public HitEventReceiver hitReceiver;

    // ── Public ────────────────────────────────────────────────
    public CombatUnit LinkedUnit { get; private set; }

    // ── Runtime data ──────────────────────────────────────────
    private CombatUnit currentTarget;
    private List<HitData> pendingHits = new();
    private SkillData currentSkill;
    private CombatCameraManager cameraManager;

    // ── In-Combat Drag & Long Press ───────────────────────────
    [Header("In-Combat Drag (Planning Phase)")]
    [SerializeField] private float longPressThreshold = 0.5f;  // 0.5 giây để kích hoạt drag
    [SerializeField] private float dragPlaneY = 5f;
    [SerializeField] private float snapDistance = 1.5f;

    private Camera mainCamera;
    private Collider unitCollider;
    private Transform[] playerGridSlots;
    private Transform[] enemyGridSlots;

    private float pressDuration = 0f;
    private bool isDragging = false;
    private bool isLongPressed = false;
    private Vector3 dragStartPos;

    public event System.Action<CombatUnit> OnUnitClicked;  // Quick click event

    // ─────────────────────────────────────────────────────────
    public void Setup(CombatUnit unit)
    {
        LinkedUnit = unit;

        if (unit.Data.battleSprite != null)
            spriteRenderer.sprite = unit.Data.battleSprite;

        // Enemy nhìn sang trái
        spriteRenderer.flipX = !unit.IsPlayer;

        // Find camera manager
        if (cameraManager == null)
            cameraManager = FindFirstObjectByType<CombatCameraManager>();

        // Find collider + grid slots cho drag
        if (unitCollider == null)
            unitCollider = GetComponent<Collider>();

        if (mainCamera == null)
            mainCamera = Camera.main;

        if (playerGridSlots == null || playerGridSlots.Length == 0)
            FindGridSlots();

        // Lắng nghe events từ CombatUnit
        unit.OnDamageTaken += (dmg, hitIndex) => 
        {
            TriggerHitFlash();
            // Camera effect: Zoom vào unit bị damage
            if (cameraManager != null)
            {
                cameraManager.ZoomToUnit(transform, cameraManager.damageZoomSize);
                cameraManager.PlayImpactShake();
            }
        };
        unit.OnDied += () => StartCoroutine(DeathFade());

        // Lắng nghe Animation Events
        if (hitReceiver != null)
        {
            hitReceiver.OnHitFrame += ProcessHitAtFrame;
            hitReceiver.OnVFXFrame += ProcessVFXAtFrame;
        }
    }

    private void FindGridSlots()
    {
        // Auto-find grid slots từ CombatManager
        var combatManager = CombatManager.Instance;
        if (combatManager != null)
        {
            playerGridSlots = combatManager.playerGridSlots;
            enemyGridSlots = combatManager.enemyGridSlots;
        }
    }

    private void Update()
    {
        // Handle long press + drag (chỉ hoạt động trong planning phase)
        if (CombatManager.Instance?.CurrentPhase == CombatPhase.PlayerPlan)
        {
            HandleMouseInput();
        }
    }

    private void OnDestroy()
    {
        if (hitReceiver != null)
        {
            hitReceiver.OnHitFrame -= ProcessHitAtFrame;
            hitReceiver.OnVFXFrame -= ProcessVFXAtFrame;
        }
    }

    // ── Set data trước khi animation chạy ────────────────────
    public void SetCurrentSkill(SkillData skill)
    {
        currentSkill = skill;
    }

    public void SetPendingHits(List<HitData> hits, CombatUnit target)
    {
        pendingHits = new List<HitData>(hits);
        currentTarget = target;
    }

    public void ClearPendingHits()
    {
        pendingHits.Clear();
        currentTarget = null;
        currentSkill = null;
    }

    // ── Animation Trigger ─────────────────────────────────────
    public void SetAnimationTrigger(string triggerName)
    {
        if (animator != null && !string.IsNullOrEmpty(triggerName))
            animator.SetTrigger(triggerName);
    }

    // ── Chờ animation clip chạy xong hoàn toàn ─────────────
    // Cơ chế:
    //   1. Lưu hash của state HIỆN TẠI (trước khi trigger)
    //   2. Polling đến khi Animator chuyển sang state KHÁC (state mới)
    //   3. Đọc length của state mới, chờ hết
    //   Timeout 4s phòng trường hợp Animator không chuyển state
    public IEnumerator WaitUntilAnimationDone(string triggerName)
    {
        if (animator == null) yield break;

        // Lưu hash state hiện tại trước khi trigger
        int prevStateHash = animator.GetCurrentAnimatorStateInfo(0).fullPathHash;

        // Bước 1: chờ Animator chuyển sang state MỚI (khác state cũ)
        float waitTimeout = 0.5f;
        float waited = 0f;
        while (waited < waitTimeout)
        {
            var info = animator.GetCurrentAnimatorStateInfo(0);
            if (info.fullPathHash != prevStateHash)
                break;
            waited += Time.deltaTime;
            yield return null;
        }

        if (waited >= waitTimeout)
        {
            Debug.LogWarning($"[UnitView] '{triggerName}': Animator không đổi state " +
                             $"sau {waitTimeout}s. Trigger có đúng tên không?");
            yield break;
        }

        // Bước 2: đọc length của state mới, chờ hết
        var newStateInfo = animator.GetCurrentAnimatorStateInfo(0);
        float clipLength = newStateInfo.length;

        // Tính thời gian đã chạy rồi, chờ phần còn lại
        float alreadyElapsed = newStateInfo.normalizedTime * clipLength;
        float remaining = Mathf.Max(0f, clipLength - alreadyElapsed);

        Debug.Log($"[UnitView] '{triggerName}' clipLength={clipLength:F2}s " +
                  $"remaining={remaining:F2}s");

        yield return new WaitForSeconds(remaining);
    }

    // ── Được gọi từ Animation Event — OnHit ──────────────────
    private void ProcessHitAtFrame(int hitIndex)
    {
        if (currentTarget == null)
        {
            Debug.LogWarning($"[UnitView] ProcessHitAtFrame: currentTarget is null");
            return;
        }

        if (hitIndex >= pendingHits.Count)
        {
            Debug.LogWarning($"[UnitView] hitIndex {hitIndex} vượt quá " +
                             $"pendingHits.Count {pendingHits.Count}");
            return;
        }

        var hit = pendingHits[hitIndex];
        currentTarget.TakeDamage(hit.Damage, hitIndex);

        // Shake mạnh hơn cho hit cuối cùng
        bool isFinalHit = (hitIndex == pendingHits.Count - 1);
        if (isFinalHit && cameraManager != null)
        {
            cameraManager.PlayFinalImpactShake();
        }

        Debug.Log($"[Hit {hitIndex + 1}/{pendingHits.Count}] " +
                  $"{LinkedUnit.UnitName} → {currentTarget.UnitName}: {hit.Damage} dmg");
    }

    // ── Được gọi từ Animation Event — OnSpawnVFX ─────────────
    private void ProcessVFXAtFrame(int vfxIndex)
    {
        if (currentSkill?.vfxPrefab == null) return;
        if (currentTarget == null) return;

        Vector3 spawnPos = Vector3.zero;

        var targetView = FindObjectsByType<UnitView>(FindObjectsSortMode.None)
            .FirstOrDefault(v => v.LinkedUnit == currentTarget);

        if (targetView != null)
            spawnPos = targetView.transform.position;

        spawnPos += Vector3.up * currentSkill.vfxOffset;

        var vfx = Instantiate(currentSkill.vfxPrefab, spawnPos, Quaternion.identity);
        Destroy(vfx, 2f);

        Debug.Log($"[VFX] Spawn {currentSkill.vfxPrefab.name} tại {spawnPos}");
    }

    // ── Helper: lấy độ dài clip ───────────────────────────────
    public float GetClipLength(string clipName)
    {
        if (animator?.runtimeAnimatorController == null) return 0.5f;

        foreach (var clip in animator.runtimeAnimatorController.animationClips)
            if (clip.name == clipName) return clip.length;

        return 0.5f;
    }

    // ── Long Press + Drag Logic ───────────────────────────────
    private void HandleMouseInput()
    {
        if (unitCollider == null || mainCamera == null) return;

        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);

        // Mouse down: start tracking press
        if (Input.GetMouseButtonDown(0))
        {
            if (Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider == unitCollider)
            {
                pressDuration = 0f;
                isLongPressed = false;
                isDragging = false;
                dragStartPos = transform.position;
            }
        }

        // Mouse held: track press duration + drag
        if (Input.GetMouseButton(0) && unitCollider != null)
        {
            bool isHoveringThis = Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider == unitCollider;

            if (isHoveringThis)
            {
                pressDuration += Time.deltaTime;

                // Long press detected
                if (!isLongPressed && pressDuration >= longPressThreshold)
                {
                    isLongPressed = true;
                    isDragging = true;
                    Debug.Log($"[UnitView] Long press on {LinkedUnit.UnitName} → drag mode activated");
                }

                // Do dragging
                if (isDragging)
                {
                    DragUnit(ray);
                }
            }
        }

        // Mouse up: drop or quick click
        if (Input.GetMouseButtonUp(0))
        {
            if (isDragging)
            {
                DropUnitToNearestSlot();
                isDragging = false;
                isLongPressed = false;
            }
            else if (!isLongPressed && pressDuration < longPressThreshold)
            {
                // Quick click → trigger skill selection
                if (Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider == unitCollider)
                {
                    Debug.Log($"[UnitView] Quick click on {LinkedUnit.UnitName}");
                    OnUnitClicked?.Invoke(LinkedUnit);
                }
            }

            pressDuration = 0f;
        }
    }

    private void DragUnit(Ray ray)
    {
        // Plane tại dragPlaneY để tính position
        Plane dragPlane = new Plane(Vector3.up, Vector3.zero + Vector3.up * dragPlaneY);
        if (dragPlane.Raycast(ray, out float distance))
        {
            Vector3 targetPos = ray.origin + ray.direction * distance;
            transform.position = targetPos;
        }
    }

    private void DropUnitToNearestSlot()
    {
        var gridSlots = LinkedUnit.IsPlayer ? playerGridSlots : enemyGridSlots;

        if (gridSlots == null || gridSlots.Length == 0)
        {
            Debug.LogWarning($"[UnitView] No grid slots found for {LinkedUnit.UnitName}");
            return;
        }

        // Tìm slot gần nhất
        float minDist = float.MaxValue;
        int nearestSlot = -1;

        for (int i = 0; i < gridSlots.Length; i++)
        {
            if (gridSlots[i] == null) continue;

            float dist = Vector3.Distance(transform.position, gridSlots[i].position);
            if (dist < minDist)
            {
                minDist = dist;
                nearestSlot = i;
            }
        }

        // Snap nếu đủ gần
        if (nearestSlot >= 0 && minDist <= snapDistance)
        {
            transform.position = gridSlots[nearestSlot].position;
            LinkedUnit.GridSlot = nearestSlot;
            Debug.Log($"[UnitView] {LinkedUnit.UnitName} moved to slot {nearestSlot}");
        }
        else
        {
            // Quay lại vị trí cũ
            transform.position = dragStartPos;
            Debug.Log($"[UnitView] {LinkedUnit.UnitName} returned to original position");
        }
    }

    // ── Hit Flash ─────────────────────────────────────────────
    public void TriggerHitFlash()
    {
        StartCoroutine(HitFlash());
    }

    private IEnumerator HitFlash()
    {
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.08f);
        spriteRenderer.color = Color.white;
        yield return new WaitForSeconds(0.05f);
        spriteRenderer.color = Color.red;
        yield return new WaitForSeconds(0.08f);
        spriteRenderer.color = Color.white;
    }

    // ── Death ─────────────────────────────────────────────────
    private IEnumerator DeathFade()
    {
        SetAnimationTrigger("Die");

        float elapsed = 0f;
        float duration = 0.6f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsed / duration);
            spriteRenderer.color = new Color(1f, 1f, 1f, alpha);
            yield return null;
        }

        gameObject.SetActive(false);
    }
}