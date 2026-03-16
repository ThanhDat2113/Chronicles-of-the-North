using UnityEngine;

/// <summary>
/// Đặt trong Map scene (cùng GameObject với MapEncounterTrigger).
/// Khi quay về từ Combat:
///   1. Restore vị trí player về đúng chỗ trước khi đụng độ
///   2. Ẩn enemy đã bị thắng
/// </summary>
public class MapReturnHandler : MonoBehaviour
{
    private void Start()
    {
        // Không có data quay về → lần đầu vào map, bỏ qua
        if (string.IsNullOrEmpty(CombatDataCarrier.OriginMapScene)) return;

        RestorePlayerPosition();
        HandleDefeatedEnemy();
        CombatDataCarrier.ClearAll();
    }

    // ── Restore vị trí player ─────────────────────────────────
    private void RestorePlayerPosition()
    {
        var playerObj = GameObject.FindGameObjectWithTag("Player");
        if (playerObj == null)
        {
            Debug.LogWarning("[MapReturn] Không tìm thấy Player tag!");
            return;
        }

        Vector3 savedPos = CombatDataCarrier.PlayerPosition;
        if (savedPos == Vector3.zero) return;

        playerObj.transform.position = savedPos;
        Debug.Log($"[MapReturn] Restored player position: {savedPos}");
    }

    // ── Ẩn enemy đã thắng ─────────────────────────────────────
    private void HandleDefeatedEnemy()
    {
        if (string.IsNullOrEmpty(CombatDataCarrier.DefeatedEnemyId)) return;

        // Tìm enemy đang triggered (đã đụng độ player)
        // MapEnemy sẽ tự SetActive(false) khi MarkDefeated được gọi
        // Nhưng vì scene reload → enemy spawn lại → cần dùng persistent ID

        // Cách đơn giản: dùng PlayerPrefs lưu danh sách enemy đã thắng
        // Enemy cần có 1 unique ID (tên GameObject hoặc index)
        var enemies = FindObjectsOfType<MapEnemy>();
        foreach (var e in enemies)
        {
            string key = $"defeated_{e.gameObject.name}";
            if (PlayerPrefs.GetInt(key, 0) == 1)
            {
                e.gameObject.SetActive(false);
                Debug.Log($"[MapReturn] Enemy {e.name} already defeated → hidden");
            }
        }
    }
}