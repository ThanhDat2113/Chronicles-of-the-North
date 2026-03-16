using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Đặt trong Combat scene.
/// 1. Đọc CombatDataCarrier → PreBattleFormationEditor
/// 2. Khi Victory/Defeat → fade → quay về map đúng vị trí
/// </summary>
public class CombatSceneInitializer : MonoBehaviour
{
    [Header("Kết quả sau combat")]
    [Tooltip("Delay trước khi về map (giây)")]
    public float returnDelay = 1.5f;

    [Header("Pre-battle editor")]
    [SerializeField] private PreBattleFormationEditor formationEditor;

    private CombatManager combat;

    private void Start()
    {
        combat = CombatManager.Instance;
        if (combat == null) { Debug.LogError("[CombatInit] CombatManager null!"); return; }

        Debug.Log("[CombatInit] ✓ CombatManager found");
        Debug.Log($"  playerGridSlots assigned: {(combat.playerGridSlots != null && combat.playerGridSlots.Length > 0 ? "✓" : "❌")} ({combat.playerGridSlots?.Length ?? 0})");
        Debug.Log($"  enemyGridSlots assigned: {(combat.enemyGridSlots != null && combat.enemyGridSlots.Length > 0 ? "✓" : "❌")} ({combat.enemyGridSlots?.Length ?? 0})");

        // Subscribe kết quả
        combat.OnVictory += OnVictory;
        combat.OnDefeat += OnDefeat;

        if (!CombatDataCarrier.HasData)
        {
            Debug.LogWarning("[CombatInit] Không có data — test trực tiếp từ scene");
            return;
        }

        Debug.Log("[CombatInit] ✓ CombatDataCarrier has data");
        var players = CombatDataCarrier.PendingPlayers;
        var enemies = CombatDataCarrier.PendingEnemies;
        Debug.Log($"  Players: {players?.Count ?? 0}");
        if (players != null)
        {
            for (int i = 0; i < players.Count; i++)
            {
                var (data, level, slot) = players[i];
                Debug.Log($"    [{i}] {data.characterName} lvl{level} slot{slot}");
            }
        }
        Debug.Log($"  Enemies: {enemies?.Count ?? 0}");
        if (enemies != null)
        {
            for (int i = 0; i < enemies.Count; i++)
            {
                var (data, level, slot) = enemies[i];
                Debug.Log($"    [{i}] {data.characterName} lvl{level} slot{slot}");
            }
        }

        // Áp stun flag
        CombatStunFlag.StunEnemies = CombatDataCarrier.StunEnemies;
        CombatStunFlag.StunPlayers = CombatDataCarrier.StunPlayers;

        // Hiển thị pre-battle formation editor
        if (formationEditor == null)
            formationEditor = FindFirstObjectByType<PreBattleFormationEditor>();

        if (formationEditor != null)
        {
            formationEditor.Initialize(
                CombatDataCarrier.PendingPlayers,
                CombatDataCarrier.PendingEnemies);
            Debug.Log("[CombatInit] ✓ Formation editor initialized");
        }
        else
        {
            Debug.LogWarning("[CombatInit] Formation editor not found — falling back to direct StartCombat");
            combat.StartCombat(
                CombatDataCarrier.PendingPlayers,
                CombatDataCarrier.PendingEnemies);
        }

        CombatDataCarrier.Clear();
    }

    private void OnDestroy()
    {
        if (combat == null) return;
        combat.OnVictory -= OnVictory;
        combat.OnDefeat -= OnDefeat;
    }

    // ── Victory: thắng → về map, enemy biến mất ──────────────
    private void OnVictory()
    {
        Debug.Log("[CombatInit] Victory → return to map");
        CombatDataCarrier.DefeatedEnemyId = "defeated"; // flag để MapReturnHandler ẩn enemy
        StartCoroutine(ReturnToMap());
    }

    // ── Defeat: thua → về map, enemy vẫn còn ─────────────────
    private void OnDefeat()
    {
        Debug.Log("[CombatInit] Defeat → return to map");
        CombatDataCarrier.DefeatedEnemyId = null; // không xóa enemy
        StartCoroutine(ReturnToMap());
    }

    private System.Collections.IEnumerator ReturnToMap()
    {
        yield return new WaitForSeconds(returnDelay);

        string mapScene = CombatDataCarrier.OriginMapScene;
        if (string.IsNullOrEmpty(mapScene))
        {
            Debug.LogWarning("[CombatInit] OriginMapScene null — dùng scene đầu tiên");
            mapScene = SceneManager.GetSceneAt(0).name;
        }

        SceneTransitionManager.Instance?.GoToScene(mapScene);
    }
}