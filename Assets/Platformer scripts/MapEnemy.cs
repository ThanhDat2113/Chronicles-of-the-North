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

        if (timelineController != null)
            timelineController.OnEncounterComplete += OnEncounterComplete;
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
        if (defeated || triggered) return;
        if (!other.CompareTag("Player")) return;

        var player = other.GetComponent<MapPlayerController>();
        if (player == null) return;

        triggered = true;

        // Chuẩn bị combat data cho bridge
        var playerSetup = MapEncounterTrigger.Instance?.BuildPlayerSetupPublic();
        var enemySetup = MapEncounterTrigger.Instance?.BuildEnemySetupPublic(enemyGroupData);
        if (playerSetup != null && enemySetup != null)
            EncounterCombatBridge.Instance?.PrepareEncounter(playerSetup, enemySetup);

        // Bind player/enemy animator vào SignalReceiver nếu cần
        // (hoặc đã bind sẵn trong prefab)

        // Bắt đầu cutscene
        timelineController?.StartEncounter(player);
    }

    private void OnEncounterComplete(EncounterResult result)
    {
        // Bridge tự StartCombat
        EncounterCombatBridge.Instance?.ForceStartCombat(result);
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