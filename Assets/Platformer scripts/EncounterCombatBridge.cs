using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bridges encounter outcome to combat setup and scene transition.
/// Simplified version.
/// </summary>
public class EncounterCombatBridge : MonoBehaviour
{
    public static EncounterCombatBridge Instance { get; private set; }

    private List<(CharacterData, int, int)> pendingPlayers;
    private List<(CharacterData, int, int)> pendingEnemies;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[Bridge] Duplicate instance found, destroying");
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Debug.Log("[Bridge] ✅ EncounterCombatBridge initialized");
    }

    // ─────────────────────────────────────────────────────────

    public void PrepareEncounter(
        List<(CharacterData, int, int)> players,
        List<(CharacterData, int, int)> enemies)
    {
        if (players != null) pendingPlayers = players;
        if (enemies != null) pendingEnemies = enemies;
        Debug.Log($"[Bridge] Prepared: {pendingPlayers?.Count ?? 0} players, {pendingEnemies?.Count ?? 0} enemies");
    }

    public void ForceStartCombat(EncounterResult result)
    {
        Debug.Log($"[Bridge] 🎯 ForceStartCombat received: {result.Outcome}");

        // Determine stun flags
        bool stunEnemies = (result.Outcome == EncounterOutcome.ParryPerfect);
        bool stunPlayers = (result.Outcome == EncounterOutcome.ParryFail);
        Debug.Log($"[Bridge] Stun flags: enemies={stunEnemies}, players={stunPlayers}");

        // Save combat data
        if (pendingPlayers != null && pendingEnemies != null)
        {
            CombatDataCarrier.PendingPlayers = pendingPlayers;
            CombatDataCarrier.PendingEnemies = pendingEnemies;
            CombatDataCarrier.StunEnemies = stunEnemies;
            CombatDataCarrier.StunPlayers = stunPlayers;

            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
                CombatDataCarrier.PlayerPosition = playerObj.transform.position;

            CombatDataCarrier.OriginMapScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Debug.Log("[Bridge] ✓ Combat data saved to carrier");
        }
        else
        {
            Debug.LogWarning("[Bridge] ⚠️ No pending data! (pendingPlayers or pendingEnemies is null)");
        }

        // Transition to combat scene
        if (SceneTransitionManager.Instance != null)
        {
            Debug.Log("[Bridge] ✓ SceneTransitionManager found, calling GoToCombat()");
            SceneTransitionManager.Instance.GoToCombat();
        }
        else
        {
            Debug.LogError("[Bridge] ✗ SceneTransitionManager.Instance is NULL! Scene will NOT transition!");
        }
    }

    // Keep legacy support
    private void Start()
    {
        if (EncounterManager.Instance != null)
            EncounterManager.Instance.OnEncounterComplete += result => ForceStartCombat(result);

        if (CombatManager.Instance != null)
        {
            CombatManager.Instance.OnVictory += () => MapEncounterTrigger.Instance?.OnCombatEnd(true);
            CombatManager.Instance.OnDefeat += () => MapEncounterTrigger.Instance?.OnCombatEnd(false);
        }
    }
}

