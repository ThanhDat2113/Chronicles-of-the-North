using System.Collections;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

/// <summary>
/// Nhận Signal từ Timeline → pause Timeline → hiện vòng parry → resume.
///
/// Setup:
///   1. Gán vào cùng GameObject với PlayableDirector
///   2. Trong Timeline Signal Track: Add Signal → chọn asset "ShowParryRing"
///   3. Trong Inspector của SignalReceiver: map "ShowParryRing" → OnParrySignal()
/// </summary>
public class EncounterSignalReceiver : MonoBehaviour, INotificationReceiver
{
    [Header("References")]
    public PlayableDirector director;
    public ParryRingUI parryRingUI;
    public GameObject parryUIRoot;

    [Header("Config")]
    [Tooltip("timeScale khi slow motion trước parry")]
    public float slowMotionScale = 0.15f;
    [Tooltip("Thời gian slow motion (giây thực) trước khi ring hiện")]
    public float slowMotionDuration = 0.6f;
    [Tooltip("Speed multiplier tăng theo vòng")]
    public float speedIncrement = 0.2f;
    [Tooltip("Tổng số vòng parry — phải khớp với số Signal marker trong Timeline")]
    public int totalParryRounds = 3;

    // ── Runtime ───────────────────────────────────────────────
    private int currentRound = 0;
    private bool waitingForParry = false;

    // Callback kết quả: true = success, false = miss
    public event System.Action<bool> OnParryResult;

    // ── INotificationReceiver — nhận signal từ Timeline ──────
    public void OnNotify(Playable origin, INotification notification, object context)
    {
        // Chỉ xử lý khi đang không chờ parry
        if (waitingForParry) return;

        // Bất kỳ signal nào cũng trigger parry
        // (nếu muốn lọc tên signal cụ thể thì cast notification sang SignalEmitter)
        StartCoroutine(ParrySequence());
    }

    // ── Parry Sequence ────────────────────────────────────────
    private IEnumerator ParrySequence()
    {
        waitingForParry = true;

        // 1. Pause timeline
        director.Pause();

        // 2. Slow motion
        Time.timeScale = slowMotionScale;
        yield return new WaitForSecondsRealtime(slowMotionDuration);

        // 3. Restore timeScale, hiện vòng parry
        Time.timeScale = 1f;
        if (parryUIRoot != null) parryUIRoot.SetActive(true);

        // 4. Chạy 1 vòng parry
        float speed = 1f + currentRound * speedIncrement;
        bool done = false;
        bool success = false;

        parryRingUI.StartRound(speed, result =>
        {
            success = (result == ParryRoundResult.Perfect || result == ParryRoundResult.Hit);
            done = true;
        });

        yield return new WaitUntil(() => done);

        // 5. Feedback ngắn
        parryRingUI.ShowFeedback(success
            ? ParryRoundResult.Hit
            : ParryRoundResult.Miss);
        yield return new WaitForSecondsRealtime(0.4f);

        // 6. Ẩn ring UI
        if (parryUIRoot != null) parryUIRoot.SetActive(false);

        // 7. Fire kết quả → EncounterTimelineController xử lý anim tiếp
        OnParryResult?.Invoke(success);

        currentRound++;
        waitingForParry = false;

        // 8. Nếu còn vòng tiếp → Resume timeline
        //    Nếu là vòng cuối → Stop timeline để OnTimelineStopped fire
        if (currentRound < totalParryRounds)
        {
            Debug.Log($"[SignalReceiver] Round {currentRound}/{totalParryRounds} done, resuming timeline");
            director.Resume();
        }
        else
        {
            Debug.Log($"[SignalReceiver] All rounds done, stopping director");
            director.Stop(); // → trigger EncounterTimelineController.OnTimelineStopped
        }
    }

    public void ResetRounds()
    {
        currentRound = 0;
        waitingForParry = false;
        Time.timeScale = 1f;
    }
}