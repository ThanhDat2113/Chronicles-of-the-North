using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Kết nối Encounter (Timeline hoặc EncounterManager) → CombatManager.
/// Effect: stun enemy (ParryPerfect) hoặc stun player (ParryFail).
/// </summary>
public class EncounterCombatBridge : MonoBehaviour
{
    public static EncounterCombatBridge Instance { get; private set; }

    private List<(CharacterData, int, int)> pendingPlayers;
    private List<(CharacterData, int, int)> pendingEnemies;

    public bool StunAllEnemiesRound1 { get; private set; }
    public bool StunAllPlayersRound1 { get; private set; }

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        // Subscribe EncounterManager cũ nếu có
        if (EncounterManager.Instance != null)
            EncounterManager.Instance.OnEncounterComplete += OnEncounterComplete;

        if (CombatManager.Instance != null)
        {
            CombatManager.Instance.OnVictory += OnCombatVictory;
            CombatManager.Instance.OnDefeat += OnCombatDefeat;
        }
    }

    private void OnDestroy()
    {
        if (EncounterManager.Instance != null)
            EncounterManager.Instance.OnEncounterComplete -= OnEncounterComplete;

        if (CombatManager.Instance != null)
        {
            CombatManager.Instance.OnVictory -= OnCombatVictory;
            CombatManager.Instance.OnDefeat -= OnCombatDefeat;
        }
    }

    // ── Public API ────────────────────────────────────────────

    public void PrepareEncounter(
        List<(CharacterData, int, int)> players,
        List<(CharacterData, int, int)> enemies)
    {
        pendingPlayers = players;
        pendingEnemies = enemies;
    }

    /// <summary>
    /// Gọi từ MapEnemy (timeline flow) sau khi encounter kết thúc.
    /// </summary>
    public void ForceStartCombat(EncounterResult result)
    {
        OnEncounterComplete(result);
    }

    // ── Internal ──────────────────────────────────────────────
    private void OnEncounterComplete(EncounterResult result)
    {
        StunAllEnemiesRound1 = false;
        StunAllPlayersRound1 = false;

        switch (result.Outcome)
        {
            case EncounterOutcome.ParryPerfect:
                StunAllEnemiesRound1 = true;
                Debug.Log("[Bridge] ParryPerfect → Enemy stun round 1");
                break;
            case EncounterOutcome.ParrySuccess:
                Debug.Log("[Bridge] ParrySuccess → Không ai stun");
                break;
            case EncounterOutcome.ParryFail:
                StunAllPlayersRound1 = true;
                Debug.Log("[Bridge] ParryFail → Player stun round 1");
                break;
        }

        if (pendingPlayers == null || pendingEnemies == null)
        {
            Debug.LogError("[Bridge] pendingSetup null!");
            return;
        }

        // Lưu data vào CombatDataCarrier
        CombatDataCarrier.PendingPlayers = pendingPlayers;
        CombatDataCarrier.PendingEnemies = pendingEnemies;
        CombatDataCarrier.StunEnemies = StunAllEnemiesRound1;
        CombatDataCarrier.StunPlayers = StunAllPlayersRound1;

        // Lưu vị trí player và tên map để quay về sau combat
        var playerObj = UnityEngine.GameObject.FindGameObjectWithTag("Player");
        if (playerObj != null)
            CombatDataCarrier.PlayerPosition = playerObj.transform.position;
        CombatDataCarrier.OriginMapScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;

        pendingPlayers = null;
        pendingEnemies = null;

        // Chuyển sang Combat scene
        SceneTransitionManager.Instance?.GoToCombat();
    }

    private void OnCombatVictory() => MapEncounterTrigger.Instance?.OnCombatEnd(true);
    private void OnCombatDefeat() => MapEncounterTrigger.Instance?.OnCombatEnd(false);
}