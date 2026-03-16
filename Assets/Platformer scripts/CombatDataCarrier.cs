using System.Collections.Generic;

/// <summary>
/// Static carrier — giữ data combat qua scene load.
/// Không phải MonoBehaviour, tồn tại suốt runtime.
/// </summary>
public static class CombatDataCarrier
{
    public static List<(CharacterData, int, int)> PendingPlayers { get; set; }
    public static List<(CharacterData, int, int)> PendingEnemies { get; set; }
    public static bool StunEnemies { get; set; }
    public static bool StunPlayers { get; set; }

    // ── Map return data ───────────────────────────────────────
    public static string OriginMapScene { get; set; } // tên map scene cần quay về
    public static UnityEngine.Vector3 PlayerPosition { get; set; } // vị trí player trên map
    public static string DefeatedEnemyId { get; set; } // ID enemy đã thắng (để ẩn)

    public static bool HasData =>
        PendingPlayers != null && PendingEnemies != null;

    public static void Clear()
    {
        PendingPlayers = null;
        PendingEnemies = null;
        StunEnemies = false;
        StunPlayers = false;
        // Không clear OriginMapScene/PlayerPosition — cần dùng khi về map
    }

    public static void ClearAll()
    {
        Clear();
        OriginMapScene = null;
        PlayerPosition = UnityEngine.Vector3.zero;
        DefeatedEnemyId = null;
    }
}