using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

public class EncounterTimelineController : MonoBehaviour
{
    [Header("References")]
    public PlayableDirector director;
    public EncounterSignalReceiver signalReceiver;

    [Header("Config")]
    public int totalParryCount = 3;

    public event System.Action<EncounterResult> OnEncounterComplete;

    private int successCount = 0;
    private int parryCount = 0;
    private bool running = false;

    private void Awake()
    {
        if (signalReceiver != null)
            signalReceiver.OnParryResult += HandleParryResult;

        if (director != null)
            director.stopped += OnDirectorStopped;
    }

    private void OnDestroy()
    {
        if (signalReceiver != null)
            signalReceiver.OnParryResult -= HandleParryResult;

        if (director != null)
            director.stopped -= OnDirectorStopped;
    }

    public void StartEncounter(MapPlayerController player)
    {
        if (running) return;
        running = true;
        successCount = 0;
        parryCount = 0;

        player.Lock();
        signalReceiver.ResetRounds();
        director.Play();
        Debug.Log("[Timeline] ▶ Encounter started");
        
        // Backup: If director doesn't stop within 30 seconds, force complete
        StartCoroutine(TimeoutCheck());
    }

    private IEnumerator TimeoutCheck()
    {
        yield return new WaitForSeconds(30f);
        if (running)
        {
            Debug.LogWarning("[Timeline] ⚠️ Timeout: encounter still running after 30s, forcing completion");
            OnDirectorStopped(director);
        }
    }

    private void HandleParryResult(bool success)
    {
        parryCount++;
        if (success) successCount++;
        Debug.Log($"[Timeline] Parry {parryCount}/{totalParryCount}: {(success ? "✓ SUCCESS" : "✗ MISS")}");
    }

    private void OnDirectorStopped(PlayableDirector d)
    {
        Debug.Log("[Timeline] ⏹ Director stopped, running=" + running);
        
        if (!running)
        {
            Debug.LogWarning("[Timeline] Not running, ignoring director stop");
            return;
        }

        running = false;

        // Calculate result
        EncounterOutcome outcome;
        if (successCount == 0)
            outcome = EncounterOutcome.ParryFail;
        else if (successCount == totalParryCount)
            outcome = EncounterOutcome.ParryPerfect;
        else
            outcome = EncounterOutcome.ParrySuccess;

        var result = new EncounterResult { Outcome = outcome };
        Debug.Log($"[Timeline] 🎯 Result: {outcome} ({successCount}/{totalParryCount} success)");

        // Fire event for MapEnemy
        try
        {
            OnEncounterComplete?.Invoke(result);
            Debug.Log("[Timeline] Event fired to subscribers");
        }
        catch (System.Exception ex)
        {
            Debug.LogError($"[Timeline] Exception in event: {ex}");
        }

        // Always call bridge directly as backup
        Debug.Log("[Timeline] Calling bridge directly");
        if (EncounterCombatBridge.Instance != null)
        {
            EncounterCombatBridge.Instance.ForceStartCombat(result);
        }
        else
        {
            Debug.LogError("[Timeline] ❌ Bridge is null!");
        }
    }
}
