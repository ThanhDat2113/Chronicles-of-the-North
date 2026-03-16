using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum ParryRoundResult { Perfect, Hit, Miss }

/// <summary>
/// Hiển thị và điều khiển animation ring parry.
///
/// Hierarchy cần có:
///   ParryRingUI (GameObject)
///     ├── TargetRing   (Image, ImageType=Filled, dùng làm vòng ngoài cố định)
///     ├── ShrinkRing   (Image, ImageType=Filled, thu nhỏ dần)
///     ├── PerfectRing  (Image, viền nhỏ hơn — vùng perfect)
///     └── FeedbackText (TextMeshProUGUI — "PERFECT!", "HIT!", "MISS!")
/// </summary>
public class ParryRingUI : MonoBehaviour
{
    [Header("Ring References")]
    public RectTransform targetRing;    // Vòng ngoài cố định (to)
    public RectTransform shrinkRing;    // Vòng thu nhỏ dần
    public RectTransform perfectZone;   // Vùng nhỏ hơn bên trong target — optional

    [Header("Visual")]
    public Image targetRingImg;  // Image của target ring
    public Image shrinkRingImg;  // Image của shrink ring
    public TextMeshProUGUI feedbackText;

    [Header("Config")]
    [Tooltip("Kích thước bắt đầu của shrink ring (tương đối với target ring = 1)")]
    public float startSizeMultiplier = 2.2f;

    [Tooltip("Thời gian thu nhỏ từ ngoài vào (giây) ở tốc độ chuẩn")]
    public float shrinkDuration = 2.0f;

    [Tooltip("Độ dày vùng HIT (scale tolerance)")]
    public float hitTolerance = 0.12f;

    [Tooltip("Độ dày vùng PERFECT (scale tolerance, nhỏ hơn hit)")]
    public float perfectTolerance = 0.04f;

    [Header("Colors")]
    public Color colorIdle = new Color(1f, 1f, 1f, 0.5f);
    public Color colorPerfect = new Color(1f, 0.9f, 0.1f, 1f);
    public Color colorHit = new Color(0.3f, 1f, 0.3f, 1f);
    public Color colorMiss = new Color(1f, 0.2f, 0.2f, 1f);

    // ── Runtime ───────────────────────────────────────────────
    private float targetSize;       // world size của target ring
    private float currentSize;      // size hiện tại của shrink ring
    private float shrinkSpeed;
    private bool roundActive;
    private bool inputReceived;
    private Action<ParryRoundResult> onRoundComplete;

    // ─────────────────────────────────────────────────────────
    private void Awake()
    {
        if (feedbackText != null) feedbackText.gameObject.SetActive(false);
        SetRingsActive(false);
    }

    private void Update()
    {
        if (!roundActive) return;

        // Thu nhỏ shrink ring
        currentSize -= shrinkSpeed * Time.deltaTime;

        // Clamp: không nhỏ hơn 0
        if (currentSize < 0f) currentSize = 0f;

        ApplyShrinkSize(currentSize);

        // Đổi màu shrink ring khi gần target
        float diff = Mathf.Abs(currentSize - 1f); // 1 = target size (normalized)
        if (diff <= perfectTolerance)
            shrinkRingImg.color = colorPerfect;
        else if (diff <= hitTolerance)
            shrinkRingImg.color = colorHit;
        else
            shrinkRingImg.color = colorIdle;

        // Bắt Space
        if (Input.GetKeyDown(KeyCode.Space) && !inputReceived)
        {
            inputReceived = true;
            roundActive = false;
            EvaluateInput();
            return;
        }

        // Shrink ring đã đi qua target hoàn toàn → Miss
        if (currentSize < (1f - hitTolerance) && !inputReceived)
        {
            inputReceived = true;
            roundActive = false;
            FinishRound(ParryRoundResult.Miss);
        }
    }

    // ── Public API ────────────────────────────────────────────

    public void StartRound(float speedMultiplier, Action<ParryRoundResult> callback)
    {
        onRoundComplete = callback;
        inputReceived = false;

        targetSize = targetRing.sizeDelta.x;   // lấy size thật của target ring
        currentSize = startSizeMultiplier;       // normalized: 1 = target size

        // Tốc độ: từ startSizeMultiplier → 0 trong shrinkDuration giây
        shrinkSpeed = startSizeMultiplier / (shrinkDuration / speedMultiplier);

        ApplyShrinkSize(currentSize);
        SetRingsActive(true);

        if (shrinkRingImg != null) shrinkRingImg.color = colorIdle;
        if (feedbackText != null) feedbackText.gameObject.SetActive(false);

        roundActive = true;
    }

    public void ShowFeedback(ParryRoundResult result)
    {
        StartCoroutine(FeedbackCoroutine(result));
    }

    // ── Internal ──────────────────────────────────────────────
    private void EvaluateInput()
    {
        float diff = Mathf.Abs(currentSize - 1f);

        ParryRoundResult result;
        if (diff <= perfectTolerance)
            result = ParryRoundResult.Perfect;
        else if (diff <= hitTolerance)
            result = ParryRoundResult.Hit;
        else
            result = ParryRoundResult.Miss;

        FinishRound(result);
    }

    private void FinishRound(ParryRoundResult result)
    {
        roundActive = false;
        SetRingsActive(false);
        onRoundComplete?.Invoke(result);
    }

    // Áp dụng size: currentSize là multiplier so với targetSize
    private void ApplyShrinkSize(float normalizedSize)
    {
        if (shrinkRing == null) return;
        float px = targetSize * normalizedSize;
        shrinkRing.sizeDelta = new Vector2(px, px);
    }

    private void SetRingsActive(bool active)
    {
        if (targetRing != null) targetRing.gameObject.SetActive(active);
        if (shrinkRing != null) shrinkRing.gameObject.SetActive(active);
        if (perfectZone != null) perfectZone.gameObject.SetActive(active);
    }

    private IEnumerator FeedbackCoroutine(ParryRoundResult result)
    {
        if (feedbackText == null) yield break;

        feedbackText.gameObject.SetActive(true);

        switch (result)
        {
            case ParryRoundResult.Perfect:
                feedbackText.text = "PERFECT!";
                feedbackText.color = colorPerfect;
                break;
            case ParryRoundResult.Hit:
                feedbackText.text = "HIT!";
                feedbackText.color = colorHit;
                break;
            case ParryRoundResult.Miss:
                feedbackText.text = "MISS!";
                feedbackText.color = colorMiss;
                break;
        }

        // Fade out
        float elapsed = 0f;
        float duration = 0.5f;
        Color baseColor = feedbackText.color;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float alpha = Mathf.Lerp(1f, 0f, elapsed / duration);
            feedbackText.color = new Color(baseColor.r, baseColor.g, baseColor.b, alpha);
            yield return null;
        }

        feedbackText.gameObject.SetActive(false);
    }
}