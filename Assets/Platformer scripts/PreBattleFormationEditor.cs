using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Cho phép kéo thả nhân vật trực tiếp trên lưới trước khi trận đấu bắt đầu.
/// 
/// SETUP:
/// 1. Có cấu trúc Battlefield:
///    - Battlefield
///      ├── player
///      │   ├── slot1 ~ slot9 (empty GameObjects)
///      └── enemy
///          ├── slot1 ~ slot9 (empty GameObjects)
/// 
/// 2. Gán startBattleButton từ Canvas
/// </summary>
public class PreBattleFormationEditor : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Button startBattleButton;
    [SerializeField] private Canvas uiCanvas;
    [SerializeField] private Transform battlefieldRoot;  // Optional: auto-find if null

    [Header("Config")]
    [SerializeField] private float dragPlaneY = 5f;
    [SerializeField] private float gridSlotSize = 1f;

    private Camera mainCamera;
    private CombatManager combatManager;

    // Slot references
    private Transform[] playerSlots = new Transform[9];
    private Transform[] enemySlots = new Transform[9];

    // Thông tin data
    private List<(CharacterData data, int level, int gridSlot)> playerData;
    private List<(CharacterData data, int level, int gridSlot)> enemyData;

    // Unit view được spawn vào slot
    private List<UnitView> spawnedViews = new();
    private Dictionary<UnitView, int> viewToSlotMap = new();  // UnitView → gridSlot (0-8)
    private Dictionary<UnitView, bool> viewIsPlayerMap = new();  // UnitView → isPlayer

    // Drag state
    private UnitView draggedView;
    private Vector3 dragStartPos;
    private int dragStartSlot;

    private void Awake()
    {
        mainCamera = Camera.main;
        combatManager = CombatManager.Instance;
        
        // Tìm Battlefield nếu chưa gán
        if (battlefieldRoot == null)
            battlefieldRoot = FindFirstObjectByType<CombatManager>()?.transform.parent ?? transform.root;
    }

    public void Initialize(
        List<(CharacterData data, int level, int gridSlot)> players,
        List<(CharacterData data, int level, int gridSlot)> enemies)
    {
        playerData = new List<(CharacterData, int, int)>(players);
        enemyData = new List<(CharacterData, int, int)>(enemies);

        Debug.Log($"[PreBattleEditor] Initialize: {players.Count} players, {enemies.Count} enemies");

        // Tìm slot từ Battlefield structure
        if (!FindGridSlots())
        {
            Debug.LogError("[PreBattleEditor] Could not find grid slots in Battlefield!");
            return;
        }

        // Spawn unit views vào các slot
        SpawnUnitViews();

        // Setup button
        if (startBattleButton != null)
            startBattleButton.onClick.AddListener(OnStartBattleClicked);
    }

    private bool FindGridSlots()
    {
        // Tìm player và enemy containers dưới Battlefield
        Transform playerContainer = null;
        Transform enemyContainer = null;

        if (battlefieldRoot != null)
        {
            playerContainer = battlefieldRoot.Find("player");
            enemyContainer = battlefieldRoot.Find("enemy");
        }

        if (playerContainer == null || enemyContainer == null)
        {
            Debug.LogError("[PreBattleEditor] Không tìm được player hoặc enemy container!");
            return false;
        }

        // Tìm 9 slot trong player container
        for (int i = 0; i < 9; i++)
        {
            var slot = playerContainer.Find($"slot{i + 1}");
            if (slot == null)
            {
                Debug.LogWarning($"[PreBattleEditor] Không tìm được player/slot{i + 1}");
                return false;
            }
            playerSlots[i] = slot;
        }

        // Tìm 9 slot trong enemy container
        for (int i = 0; i < 9; i++)
        {
            var slot = enemyContainer.Find($"slot{i + 1}");
            if (slot == null)
            {
                Debug.LogWarning($"[PreBattleEditor] Không tìm được enemy/slot{i + 1}");
                return false;
            }
            enemySlots[i] = slot;
        }

        Debug.Log("[PreBattleEditor] ✓ Tìm thấy tất cả 9 slot cho player và enemy");
        return true;
    }

    private void SpawnUnitViews()
    {
        // Spawn players vào player slots (0-8)
        int playerSpawnIndex = 0;
        foreach (var (data, level, gridSlot) in playerData)
        {
            if (data?.prefab == null) continue;

            int clampedSlot = Mathf.Clamp(gridSlot, 0, 8);
            if (clampedSlot >= playerSlots.Length || playerSlots[clampedSlot] == null) continue;

            // Spawn vào slot
            var go = Instantiate(data.prefab, playerSlots[clampedSlot]);
            go.transform.localPosition = Vector3.zero;  // Căn giữa slot
            go.transform.localRotation = Quaternion.identity;

            var view = go.GetComponent<UnitView>();
            if (view != null)
            {
                // Setup CombatUnit
                var unit = new CombatUnit();
                unit.Initialize(data, level, isPlayer: true);
                unit.GridSlot = clampedSlot;
                view.Setup(unit);

                spawnedViews.Add(view);
                viewToSlotMap[view] = clampedSlot;
                viewIsPlayerMap[view] = true;
                
                Debug.Log($"[PreBattleEditor] Spawned player {data.characterName} at slot {clampedSlot}");
            }

            playerSpawnIndex++;
        }

        // Spawn enemies vào enemy slots (0-8)
        int enemySpawnIndex = 0;
        foreach (var (data, level, gridSlot) in enemyData)
        {
            if (data?.prefab == null) continue;

            int clampedSlot = Mathf.Clamp(gridSlot, 0, 8);
            if (clampedSlot >= enemySlots.Length || enemySlots[clampedSlot] == null) continue;

            // Spawn vào slot
            var go = Instantiate(data.prefab, enemySlots[clampedSlot]);
            go.transform.localPosition = Vector3.zero;  // Căn giữa slot
            go.transform.localRotation = Quaternion.identity;

            var view = go.GetComponent<UnitView>();
            if (view != null)
            {
                var unit = new CombatUnit();
                unit.Initialize(data, level, isPlayer: false);
                unit.GridSlot = clampedSlot;
                view.Setup(unit);

                spawnedViews.Add(view);
                viewToSlotMap[view] = clampedSlot;
                viewIsPlayerMap[view] = false;
                
                Debug.Log($"[PreBattleEditor] Spawned enemy {data.characterName} at slot {clampedSlot}");
            }

            enemySpawnIndex++;
        }
    }

    private void Update()
    {
        // Drag logic
        HandleMouseInput();
    }

    private void HandleMouseInput()
    {
        // Mouse down: start drag
        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            
            // Check hit any unit
            if (Physics.Raycast(ray, out RaycastHit hit, 100f))
            {
                var view = hit.collider.GetComponentInParent<UnitView>();
                if (view != null && spawnedViews.Contains(view))
                {
                    draggedView = view;
                    dragStartPos = draggedView.transform.position;
                    if (viewToSlotMap.TryGetValue(view, out int slot))
                        dragStartSlot = slot;

                    Debug.Log($"[PreBattleEditor] Start dragging {draggedView.LinkedUnit.UnitName}");
                }
            }
        }

        // Mouse drag: move unit
        if (Input.GetMouseButton(0) && draggedView != null)
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            
            // Plane tại dragPlaneY để tính position
            Plane dragPlane = new Plane(Vector3.up, Vector3.zero + Vector3.up * dragPlaneY);
            if (dragPlane.Raycast(ray, out float distance))
            {
                Vector3 targetPos = ray.origin + ray.direction * distance;
                draggedView.transform.position = targetPos;
            }
        }

        // Mouse up: drop unit
        if (Input.GetMouseButtonUp(0) && draggedView != null)
        {
            DropUnitToNearestSlot();
            draggedView = null;
        }
    }

    private void DropUnitToNearestSlot()
    {
        bool isPlayer = viewIsPlayerMap.TryGetValue(draggedView, out bool playerFlag) && playerFlag;
        var gridSlots = isPlayer ? playerSlots : enemySlots;

        // Tìm slot gần nhất
        float minDist = float.MaxValue;
        int nearestSlot = -1;

        for (int i = 0; i < gridSlots.Length; i++)
        {
            if (gridSlots[i] == null) continue;
            
            float dist = Vector3.Distance(draggedView.transform.position, gridSlots[i].position);
            if (dist < minDist)
            {
                minDist = dist;
                nearestSlot = i;
            }
        }

        if (nearestSlot >= 0 && gridSlots[nearestSlot] != null)
        {
            // Di chuyển vào slot (set parent)
            draggedView.transform.SetParent(gridSlots[nearestSlot], worldPositionStays: false);
            draggedView.transform.localPosition = Vector3.zero;
            draggedView.transform.localRotation = Quaternion.identity;
            
            // Cập nhật viewToSlotMap
            viewToSlotMap[draggedView] = nearestSlot;
            
            Debug.Log($"[PreBattleEditor] Dropped {draggedView.LinkedUnit.UnitName} to slot {nearestSlot}");
        }
        else
        {
            // Không tìm được slot gần, quay lại vị trí cũ
            if (dragStartSlot >= 0)
            {
                var startSlot = isPlayer ? playerSlots[dragStartSlot] : enemySlots[dragStartSlot];
                if (startSlot != null)
                {
                    draggedView.transform.SetParent(startSlot, worldPositionStays: false);
                    draggedView.transform.localPosition = Vector3.zero;
                }
            }
        }
    }

    private void OnStartBattleClicked()
    {
        Debug.Log("[PreBattleEditor] Start Battle clicked!");

        // Cập nhật playerData với slot mới từ spawned views
        var updatedPlayers = new List<(CharacterData data, int level, int gridSlot)>();
        
        foreach (var view in spawnedViews)
        {
            // Chỉ cập nhật players, bỏ qua enemies
            if (!viewIsPlayerMap.TryGetValue(view, out bool isPlayer) || !isPlayer)
                continue;

            if (viewToSlotMap.TryGetValue(view, out int newSlot))
            {
                var unit = view.LinkedUnit;
                var originalData = playerData.Find(p => p.data.characterName == unit.UnitName);
                
                if (originalData.data != null)
                {
                    updatedPlayers.Add((originalData.data, originalData.level, newSlot));
                    Debug.Log($"[PreBattleEditor] Updated {unit.UnitName} → slot {newSlot}");
                }
            }
        }

        // Gọi StartCombat với formation mới
        if (combatManager != null)
        {
            combatManager.StartCombat(updatedPlayers, enemyData);
            Debug.Log("[PreBattleEditor] StartCombat called with new formation");
        }

        // Clean up
        Cleanup();
    }

    private void Cleanup()
    {
        // Destroy unit views (CombatManager sẽ spawn lại)
        foreach (var view in spawnedViews)
            if (view != null) Destroy(view.gameObject);
        spawnedViews.Clear();
        viewToSlotMap.Clear();
        viewIsPlayerMap.Clear();

        // Disable UI
        if (uiCanvas != null)
            uiCanvas.gameObject.SetActive(false);
    }
}
