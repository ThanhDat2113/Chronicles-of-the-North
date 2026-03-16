using System.Collections;
using UnityEngine;

/// <summary>
/// Cho phép kéo nhân vật trong trận đấu nếu giữ click lâu (long press).
/// - Long press (> 0.5s) → kích hoạt drag mode
/// - Kéo sang slot khác → snap vào grid gần nhất
/// - Quick click → skill selection như bình thường
/// 
/// SETUP:
/// 1. Thêm component này vào Prefab của nhân vật
/// 2. Gán playerGridSlots/enemyGridSlots từ CombatManager
/// </summary>
public class InCombatDragController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform[] playerGridSlots;
    [SerializeField] private Transform[] enemyGridSlots;
    [SerializeField] private Collider unitCollider;

    [Header("Config")]
    [SerializeField] private float longPressThreshold = 0.5f;  // 0.5 giây để kích hoạt drag
    [SerializeField] private float dragPlaneY = 5f;
    [SerializeField] private float snapDistance = 1.5f;

    private Camera mainCamera;
    private UnitView unitView;
    private CombatManager combatManager;

    // State
    private float pressDuration = 0f;
    private bool isDragging = false;
    private bool isLongPressed = false;
    private Vector3 dragStartPos;

    private void Start()
    {
        mainCamera = Camera.main;
        unitView = GetComponent<UnitView>();
        combatManager = CombatManager.Instance;

        if (unitCollider == null)
            unitCollider = GetComponent<Collider>();

        // Auto-find grid slots nếu chưa gán
        if (playerGridSlots == null || playerGridSlots.Length == 0)
            FindGridSlots();
    }

    private void FindGridSlots()
    {
        // Tìm playerGridSlots từ CombatManager
        if (combatManager != null)
        {
            playerGridSlots = combatManager.playerGridSlots;
            enemyGridSlots = combatManager.enemyGridSlots;
        }
    }

    private void Update()
    {
        HandleMouseInput();
    }

    private void HandleMouseInput()
    {
        // Mouse down: start tracking press duration
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider == unitCollider)
            {
                pressDuration = 0f;
                isLongPressed = false;
                isDragging = false;
                dragStartPos = transform.position;
            }
        }

        // Mouse held: track press duration
        if (Input.GetMouseButton(0) && unitCollider != null)
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            bool isHoveringThis = Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider == unitCollider;

            if (isHoveringThis)
            {
                pressDuration += Time.deltaTime;

                // Long press detected
                if (!isLongPressed && pressDuration >= longPressThreshold)
                {
                    isLongPressed = true;
                    isDragging = true;
                    Debug.Log($"[InCombatDrag] Long press detected on {unitView.LinkedUnit.UnitName}");
                }

                // Do dragging
                if (isDragging)
                {
                    DragUnit(ray);
                }
            }
        }

        // Mouse up: drop unit
        if (Input.GetMouseButtonUp(0) && isDragging)
        {
            DropUnitToNearestSlot();
            isDragging = false;
            isLongPressed = false;
        }
        // Quick click (< longPressThreshold): trigger skill selection
        else if (Input.GetMouseButtonUp(0) && !isLongPressed && pressDuration < longPressThreshold)
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            if (Physics.Raycast(ray, out RaycastHit hit, 100f) && hit.collider == unitCollider)
            {
                OnUnitQuickClicked();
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
        bool isPlayer = unitView.LinkedUnit.IsPlayer;
        var gridSlots = isPlayer ? playerGridSlots : enemyGridSlots;

        if (gridSlots == null || gridSlots.Length == 0)
        {
            Debug.LogWarning("[InCombatDrag] No grid slots found!");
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

        // Chỉ snap nếu đủ gần
        if (nearestSlot >= 0 && minDist <= snapDistance)
        {
            transform.position = gridSlots[nearestSlot].position;
            
            // Cập nhật GridSlot trong CombatUnit
            unitView.LinkedUnit.GridSlot = nearestSlot;
            
            Debug.Log($"[InCombatDrag] {unitView.LinkedUnit.UnitName} moved to slot {nearestSlot}");
        }
        else
        {
            // Quay lại vị trí cũ nếu không gần slot nào
            transform.position = dragStartPos;
            Debug.Log($"[InCombatDrag] {unitView.LinkedUnit.UnitName} returned to original position");
        }
    }

    private void OnUnitQuickClicked()
    {
        // Trigger skill selection UI
        // (Giả sử có một event hoặc callback)
        Debug.Log($"[InCombatDrag] Quick click on {unitView.LinkedUnit.UnitName} → show skill selection");
        
        // Gọi event hoặc callback nếu có
        // Ví dụ: CombatManager.Instance?.OnUnitSelected(unitView.LinkedUnit);
    }
}
