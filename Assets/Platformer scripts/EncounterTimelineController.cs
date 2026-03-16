using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// Điều phối encounter dùng Timeline.
/// Thay thế EncounterManager cũ cho enemy có cutscene riêng.
///
/// Setup trên MapEnemy:
///   1. Thêm PlayableDirector → assign file .playable riêng của enemy này
///   2. Thêm EncounterSignalReceiver → assign parryRingUI
///   3. Thêm script này → assign director + signalReceiver
///   4. Trong MapEnemy: thay vì gọi EncounterManager, gọi controller này
/// </summary>
public class EncounterTimelineController : MonoBehaviour
{
    [Header("References")]
    public PlayableDirector director;
    public EncounterSignalReceiver signalReceiver;

    [Header("Config — số lần parry trong timeline này")]
    public int totalParryCount = 3;

    // ── Events ────────────────────────────────────────────────
    public event System.Action<EncounterResult> OnEncounterComplete;

    // ── Runtime ───────────────────────────────────────────────
    private int successCount = 0;
    private int parryCount = 0;
    private bool running = false;

    // ─────────────────────────────────────────────────────────
    private void Awake()
    {
        if (signalReceiver != null)
            signalReceiver.OnParryResult += HandleParryResult;

        if (director != null)
            director.stopped += OnTimelineStopped;
    }

    private void OnDestroy()
    {
        if (signalReceiver != null)
            signalReceiver.OnParryResult -= HandleParryResult;

        if (director != null)
            director.stopped -= OnTimelineStopped;
    }

    // ── Public API ────────────────────────────────────────────

    /// <summary>
    /// Gọi từ MapEnemy khi player chạm vào trigger zone.
    /// Thay thế EncounterManager.StartEncounter()
    /// </summary>
    public void StartEncounter(MapPlayerController player)
    {
        if (running) return;
        running = true;
        successCount = 0;
        parryCount = 0;

        player.Lock();
        signalReceiver.ResetRounds();

        // Play timeline cutscene
        director.Play();
    }

    // ── Nhận kết quả mỗi vòng parry ──────────────────────────
    private void HandleParryResult(bool success)
    {
        parryCount++;
        if (success) successCount++;

        Debug.Log($"[Timeline] Parry {parryCount}/{totalParryCount}: {(success ? "SUCCESS" : "MISS")}");
    }

    // ── Timeline kết thúc ─────────────────────────────────────
    private void OnTimelineStopped(PlayableDirector d)
    {
        if (!running) return;
        running = false;

        // Tính outcome dựa trên số lần thành công
        EncounterOutcome outcome;
        if (successCount == 0)
            outcome = EncounterOutcome.ParryFail;
        else if (successCount == totalParryCount)
            outcome = EncounterOutcome.ParryPerfect;
        else
            outcome = EncounterOutcome.ParrySuccess;

        var result = new EncounterResult { Outcome = outcome };
        Debug.Log($"[Timeline] Encounter done: {outcome} ({successCount}/{totalParryCount})");

        OnEncounterComplete?.Invoke(result);
    }
}