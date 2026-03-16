using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Singleton điều phối Map encounter flow.
/// Expose BuildPlayerSetupPublic/BuildEnemySetupPublic cho MapEnemy dùng.
/// </summary>
public class MapEncounterTrigger : MonoBehaviour
{
    public static MapEncounterTrigger Instance { get; private set; }

    [Header("Player Formation")]
    public PlayerFormationConfig playerFormation;

    private MapPlayerController currentPlayer;
    private MapEnemy currentEnemy;

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    // ── Gọi từ MapEnemy (legacy EncounterManager flow) ────────
    public void TriggerEncounter(MapPlayerController player, MapEnemy enemy)
    {
        currentPlayer = player;
        currentEnemy = enemy;
        player.Lock();
    }

    // ── Gọi từ EncounterCombatBridge sau combat ───────────────
    public void OnCombatEnd(bool playerWon)
    {
        StartCoroutine(ReturnToMap(playerWon));
    }

    private IEnumerator ReturnToMap(bool playerWon)
    {
        yield return new WaitForSeconds(0.8f);
        if (playerWon) currentEnemy?.MarkDefeated();
        currentPlayer?.Unlock();
        currentPlayer = null;
        currentEnemy = null;
    }

    // ── Public helpers — expose cho MapEnemy ──────────────────
    public List<(CharacterData, int, int)> BuildPlayerSetupPublic()
    {
        var list = new List<(CharacterData, int, int)>();
        if (playerFormation == null || playerFormation.slots == null || playerFormation.slots.Length == 0) 
            return list;
        
        // Auto-assign slots 0,1,2,3,4 to each character in order
        int slotIndex = 0;
        foreach (var s in playerFormation.slots)
        {
            if (s?.data == null) continue;
            list.Add((s.data, s.level, slotIndex));
            slotIndex++;
        }
        return list;
    }

    public void UpdatePlayerFormation(List<(CharacterData, int, int)> newFormation)
    {
        Debug.Log($"[MapEncounterTrigger] Updating formation from UI: {newFormation.Count} characters");
        if (EncounterCombatBridge.Instance != null)
        {
            EncounterCombatBridge.Instance.PrepareEncounter(newFormation, null); // Will keep existing enemies
        }
    }

    public List<(CharacterData, int, int)> BuildEnemySetupPublic(EnemyGroupData group)
    {
        var list = new List<(CharacterData, int, int)>();
        if (group == null) return list;
        foreach (var e in group.enemies)
            if (e.data != null) list.Add((e.data, e.level, e.gridSlot));
        return list;
    }
}