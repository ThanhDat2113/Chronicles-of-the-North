using System.Collections;
using UnityEngine;

/// <summary>
/// Điều phối Encounter screen — 1 lần parry duy nhất.
/// Số lần parry config được trong Inspector (parryRounds).
///
/// Flow:
///   Map: chạm enemy → PrepareEncounter() → StartEncounter()
///   → Parry mini-game (N vòng, config được)
///   → Tất cả Perfect/Hit → ParrySuccess/Perfect
///   → Bất kỳ Miss nào  → ParryFail (player stun)
///   → OnEncounterComplete(result) → EncounterCombatBridge → StartCombat
/// </summary>
public class EncounterManager : MonoBehaviour
{
    public static EncounterManager Instance { get; private set; }

    [Header("References")]
    public GameObject encounterUIRoot;
    public ParryRingUI parryRingUI;

    [Header("Config")]
    [Tooltip("Số vòng parry: 1, 3, 5, 10... tuỳ bạn muốn")]
    public int parryRounds = 1;

    [Tooltip("Thời gian chờ trước vòng đầu")]
    public float startDelay = 0.4f;

    [Tooltip("Thời gian nghỉ giữa các vòng")]
    public float betweenRoundDelay = 0.5f;

    [Tooltip("Nếu true: miss 1 lần là fail ngay. Nếu false: phải miss hết mới fail")]
    public bool failOnFirstMiss = false;

    // ── Events ────────────────────────────────────────────────
    public event System.Action<EncounterResult> OnEncounterComplete;

    // ── Runtime ───────────────────────────────────────────────
    private bool encounterActive;

    // ─────────────────────────────────────────────────────────
    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        if (encounterUIRoot != null) encounterUIRoot.SetActive(false);
    }

    // ── Public API ────────────────────────────────────────────
    public void StartEncounter()
    {
        if (encounterActive) return;
        StartCoroutine(RunEncounter());
    }

    // ─────────────────────────────────────────────────────────
    private IEnumerator RunEncounter()
    {
        encounterActive = true;

        if (encounterUIRoot != null) encounterUIRoot.SetActive(true);
        yield return new WaitForSeconds(startDelay);

        int perfectCount = 0;
        int missCount = 0;
        bool earlyFail = false;

        for (int round = 0; round < parryRounds; round++)
        {
            // Tốc độ tăng dần theo vòng
            float speed = 1f + round * 0.15f;

            // Chạy 1 vòng parry
            ParryRoundResult roundResult = ParryRoundResult.Miss;
            bool done = false;

            parryRingUI.StartRound(speed, r => { roundResult = r; done = true; });
            yield return new WaitUntil(() => done);

            // Feedback
            parryRingUI.ShowFeedback(roundResult);

            if (roundResult == ParryRoundResult.Perfect) perfectCount++;
            else if (roundResult == ParryRoundResult.Miss)
            {
                missCount++;
                if (failOnFirstMiss) { earlyFail = true; break; }
            }

            if (round < parryRounds - 1)
                yield return new WaitForSeconds(betweenRoundDelay);
        }

        // ── Tính outcome ──────────────────────────────────────
        EncounterOutcome outcome;

        if (earlyFail || missCount == parryRounds)
        {
            // Miss hết → player stun
            outcome = EncounterOutcome.ParryFail;
        }
        else if (perfectCount == parryRounds)
        {
            // Perfect hết → enemy stun
            outcome = EncounterOutcome.ParryPerfect;
        }
        else if (perfectCount > missCount)
        {
            // Nhiều perfect hơn miss → enemy stun
            outcome = EncounterOutcome.ParryPerfect;
        }
        else if (missCount == 0)
        {
            // Hit hết, không perfect → không ai stun
            outcome = EncounterOutcome.ParrySuccess;
        }
        else
        {
            // Hòa hoặc miss nhiều hơn → player stun
            outcome = EncounterOutcome.ParryFail;
        }

        // ── Kết thúc ──────────────────────────────────────────
        yield return new WaitForSeconds(0.3f);
        if (encounterUIRoot != null) encounterUIRoot.SetActive(false);
        encounterActive = false;

        OnEncounterComplete?.Invoke(new EncounterResult { Outcome = outcome });
    }
}