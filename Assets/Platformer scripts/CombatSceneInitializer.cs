using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Đặt trong Combat scene.
/// 1. Đọc CombatDataCarrier → StartCombat
/// 2. Khi Victory/Defeat → fade → quay về map đúng vị trí
/// </summary>
public class CombatSceneInitializer : MonoBehaviour
{
    [Header("Kết quả sau combat")]
    [Tooltip("Delay trước khi về map (giây)")]
    public float returnDelay = 1.5f;

    private CombatManager combat;

    private void Start()
    {
        combat = CombatManager.Instance;
        if (combat == null) { Debug.LogError("[CombatInit] CombatManager null!"); return; }

        // Subscribe kết quả
        combat.OnVictory += OnVictory;
        combat.OnDefeat += OnDefeat;

        if (!CombatDataCarrier.HasData)
        {
            Debug.LogWarning("[CombatInit] Không có data — test trực tiếp từ scene");
            return;
        }

        // Áp stun flag
        CombatStunFlag.StunEnemies = CombatDataCarrier.StunEnemies;
        CombatStunFlag.StunPlayers = CombatDataCarrier.StunPlayers;

        // StartCombat
        combat.StartCombat(
            CombatDataCarrier.PendingPlayers,
            CombatDataCarrier.PendingEnemies);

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