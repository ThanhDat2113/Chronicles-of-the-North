using UnityEngine;

/// <summary>
/// Enemy trên map — patrol + trigger encounter cutscene khi player lại gần.
///
/// Setup prefab:
///   Root (MapEnemy.cs, SpriteRenderer)
///   ├── BoxCollider2D (body, Is Trigger = false)
///   ├── CircleCollider2D (detect zone, Is Trigger = true, radius 2~3)
///   ├── PlayableDirector (file .playable riêng của enemy này)
///   ├── EncounterSignalReceiver
///   └── EncounterTimelineController
/// </summary>
public class MapEnemy : MonoBehaviour
{
    [Header("Combat Data")]
    public EnemyGroupData enemyGroupData;

    [Header("Encounter")]
    public EncounterTimelineController timelineController;

    [Header("Patrol")]
    public bool doPatrol = true;
    public float patrolSpeed = 1.5f;
    public float patrolRange = 3f;

    // ── Runtime ───────────────────────────────────────────────
    private Vector3 startPos;
    private int patrolDir = 1;
    private bool defeated = false;
    private bool triggered = false;
    private SpriteRenderer sr;

    private void Awake()
    {
        startPos = transform.position;
        sr = GetComponent<SpriteRenderer>();

        // Try to find timelineController in inspector first
        if (timelineController == null)
        {
            // Auto-find if not assigned
            timelineController = GetComponent<EncounterTimelineController>();
            if (timelineController != null)
                Debug.Log("[MapEnemy] ✅ timelineController auto-found on same GameObject");
            else
                Debug.LogError("[MapEnemy] ❌ timelineController not found! Assign it in inspector or add component to GameObject");
        }
        else
        {
            Debug.Log("[MapEnemy] ✅ timelineController assigned in inspector");
        }

        // Subscribe to event if we found the controller
        if (timelineController != null)
        {
            timelineController.OnEncounterComplete += OnEncounterComplete;
            Debug.Log("[MapEnemy] ✅ Subscribed to OnEncounterComplete");
        }
    }

    private void OnDestroy()
    {
        if (timelineController != null)
            timelineController.OnEncounterComplete -= OnEncounterComplete;
    }

    private void Update()
    {
        if (defeated || triggered) return;
        if (!doPatrol) return;

        transform.Translate(Vector3.right * patrolDir * patrolSpeed * Time.deltaTime);
        if (sr != null) sr.flipX = patrolDir < 0;

        float dist = transform.position.x - startPos.x;
        if (Mathf.Abs(dist) >= patrolRange) patrolDir *= -1;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log($"[MapEnemy.OnTriggerEnter2D] Collision with: {other.gameObject.name}, tag: {other.tag}");
        
        if (defeated || triggered) 
        {
            Debug.Log($"[MapEnemy] Trigger blocked: defeated={defeated}, triggered={triggered}");
            return;
        }
        if (!other.CompareTag("Player"))
        {
            Debug.Log($"[MapEnemy] Not a Player tag");
            return;
        }

        var player = other.GetComponent<MapPlayerController>();
        if (player == null) 
        {
            Debug.LogWarning($"[MapEnemy] No MapPlayerController on {other.gameObject.name}");
            return;
        }

        triggered = true;
        Debug.Log("[MapEnemy] 🚨 Encounter triggered!");

        // Chuẩn bị combat data cho bridge
        var playerSetup = MapEncounterTrigger.Instance?.BuildPlayerSetupPublic();
        var enemySetup = MapEncounterTrigger.Instance?.BuildEnemySetupPublic(enemyGroupData);
        
        if (playerSetup != null && enemySetup != null)
        {
            Debug.Log($"[MapEnemy] Setup ready: {playerSetup.Count} players, {enemySetup.Count} enemies");
            EncounterCombatBridge.Instance?.PrepareEncounter(playerSetup, enemySetup);
        }
        else
        {
            Debug.LogWarning("[MapEnemy] ⚠️ playerSetup or enemySetup is null!");
        }

        // Show formation setup UI instead of immediately starting encounter
        Debug.Log("[MapEnemy] Showing formation setup UI...");
        var formationUI = FindObjectOfType<FormationSetupUI>();
        if (formationUI != null && playerSetup != null)
        {
            formationUI.ShowFormationSetup(playerSetup, player, timelineController);
            Debug.Log("[MapEnemy] ✅ Formation setup UI shown");
        }
        else
        {
            // Fallback: start encounter immediately if no UI found
            Debug.LogWarning("[MapEnemy] ⚠️ FormationSetupUI not found, starting encounter directly...");
            if (timelineController != null)
            {
                timelineController.StartEncounter(player);
                Debug.Log("[MapEnemy] ✅ StartEncounter called (fallback)");
            }
        }
    }

    private void OnEncounterComplete(EncounterResult result)
    {
        Debug.Log($"[MapEnemy] OnEncounterComplete: {result.Outcome}");

        // Pass to bridge to handle combat transition
        if (EncounterCombatBridge.Instance != null)
        {
            EncounterCombatBridge.Instance.ForceStartCombat(result);
        }
        else
        {
            Debug.LogError("[MapEnemy] EncounterCombatBridge.Instance is NULL!");
        }
    }

    public void MarkDefeated()
    {
        defeated = true;
        triggered = false;

        // Lưu vào PlayerPrefs để sau khi reload map vẫn biết enemy này đã thua
        PlayerPrefs.SetInt($"defeated_{gameObject.name}", 1);
        PlayerPrefs.Save();

        gameObject.SetActive(false);
    }

    /// <summary>Reset enemy (dùng khi New Game)</summary>
    public static void ResetAllDefeated()
    {
        // Xóa toàn bộ defeated flags — gọi khi bắt đầu game mới
        var enemies = FindObjectsOfType<MapEnemy>();
        foreach (var e in enemies)
            PlayerPrefs.DeleteKey($"defeated_{e.gameObject.name}");
        PlayerPrefs.Save();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        var pos = Application.isPlaying ? startPos : transform.position;
        Gizmos.DrawWireSphere(pos, patrolRange);
    }
}