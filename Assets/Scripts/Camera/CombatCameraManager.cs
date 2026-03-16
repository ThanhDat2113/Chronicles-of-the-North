using System.Collections;
using UnityEngine;

public class CombatCameraManager : MonoBehaviour
{
    private Camera mainCamera;
    private Transform cameraTransform;

    [Header("Default State")]
    [Tooltip("Default camera size — chỉnh nhỏ lại ở đây")]
    public float defaultOrthoSize = 7f;
    public Vector3 defaultPosition = Vector3.zero;
    public float cameraHeight = 8f;

    [Header("Zoom Settings")]
    public float clashZoomSize = 4f;
    public float damageZoomSize = 5f;
    public float zoomInDuration = 0.15f;
    public float zoomOutDuration = 0.2f;

    [Header("Follow Settings")]
    private Transform followTarget;
    public Vector3 followOffset = new Vector3(0, 0, -8f);
    public float followSmoothness = 0.10f;

    [Header("Shake Settings")]
    public float shakeIntensity = 0.35f;
    public float shakeDuration = 0.35f;
    public float shakeFrequency = 22f;
    public float finalHitShakeIntensity = 0.60f;
    public float finalHitShakeDuration = 0.45f;

    [Header("Auto Fit")]
    [Tooltip("Buffer % khi auto fit — 1.3 = thêm 30% xung quanh units")]
    public float autoFitBuffer = 1.3f;
    [Tooltip("Min ortho size khi auto fit — để nhỏ lại nếu muốn zoom hơn")]
    public float autoFitMinSize = 5f;

    private float currentOrthoSize;
    private Vector3 targetPosition;
    private Vector3 shakeOffset = Vector3.zero;
    private bool isShaking = false;
    private int activeClashCount = 0;

    private Coroutine zoomCoroutine;
    private Coroutine followCoroutine;
    private Coroutine shakeCoroutine;

    // ─────────────────────────────────────────────────────────
    private void Awake()
    {
        mainCamera = GetComponent<Camera>();
        cameraTransform = transform;

        if (mainCamera == null) { Debug.LogError("[CombatCameraManager] No Camera!"); return; }

        currentOrthoSize = defaultOrthoSize;
        mainCamera.orthographicSize = currentOrthoSize;
        targetPosition = defaultPosition + new Vector3(0, 0, cameraHeight);
        cameraTransform.position = targetPosition;
    }

    private void Start()
    {
        if (CombatManager.Instance != null)
        {
            CombatManager.Instance.OnCombatStarted += HandleCombatStarted;
            CombatManager.Instance.OnClashResolved += HandleClashResolved;
            CombatManager.Instance.OnRoundEnded += HandleRoundEnded;
            CombatManager.Instance.OnDefeat += HandleCombatEnd;
            CombatManager.Instance.OnVictory += HandleCombatEnd;
        }
        StartCoroutine(MonitorPhaseChanges());
    }

    private void OnDestroy()
    {
        if (CombatManager.Instance != null)
        {
            CombatManager.Instance.OnCombatStarted -= HandleCombatStarted;
            CombatManager.Instance.OnClashResolved -= HandleClashResolved;
            CombatManager.Instance.OnRoundEnded -= HandleRoundEnded;
            CombatManager.Instance.OnDefeat -= HandleCombatEnd;
            CombatManager.Instance.OnVictory -= HandleCombatEnd;
        }
    }

    private IEnumerator MonitorPhaseChanges()
    {
        CombatPhase lastPhase = CombatManager.Instance.CurrentPhase;
        while (true)
        {
            yield return new WaitForSeconds(0.1f);
            if (CombatManager.Instance == null) yield break;

            CombatPhase current = CombatManager.Instance.CurrentPhase;
            if (current == CombatPhase.PlayerPlan && lastPhase != CombatPhase.PlayerPlan)
            {
                StopCoroutineIfRunning(zoomCoroutine);
                StopCoroutineIfRunning(followCoroutine);
                followTarget = null;
                currentOrthoSize = defaultOrthoSize;
                targetPosition = defaultPosition + new Vector3(0, 0, cameraHeight);
                shakeOffset = Vector3.zero;

                yield return new WaitForSeconds(0.2f);
                AutoFitUnitsInView();
                Debug.Log("[CombatCamera] Entered PlayerPlan - Reset camera to view all units");
            }
            lastPhase = current;
        }
    }

    private void LateUpdate()
    {
        if (followTarget != null)
            cameraTransform.position = Vector3.Lerp(cameraTransform.position,
                followTarget.position + followOffset, followSmoothness) + shakeOffset;
        else
            cameraTransform.position = Vector3.Lerp(cameraTransform.position,
                targetPosition, followSmoothness) + shakeOffset;

        mainCamera.orthographicSize = Mathf.Lerp(
            mainCamera.orthographicSize, currentOrthoSize, 0.15f);
    }

    // ── Public API ────────────────────────────────────────────
    public void ZoomToUnit(Transform unit, float zoomSize = 0)
    {
        if (unit == null) return;
        if (zoomSize <= 0) zoomSize = damageZoomSize;
        StopCoroutineIfRunning(zoomCoroutine);
        StopCoroutineIfRunning(followCoroutine);
        followTarget = unit;
        zoomCoroutine = StartCoroutine(ZoomInCoroutine(zoomSize));
    }

    public void PlayClashZoom(Transform unit1, Transform unit2)
    {
        if (unit1 == null || unit2 == null) return;
        activeClashCount++;
        Vector3 mid = (unit1.position + unit2.position) * 0.5f;
        StartCoroutine(ClashZoomSequence(mid));
    }

    public void EndClashZoom()
    {
        if (activeClashCount > 0)
        {
            activeClashCount--;
            if (activeClashCount == 0)
            {
                StopCoroutineIfRunning(zoomCoroutine);
                zoomCoroutine = StartCoroutine(ZoomOutCoroutine());
            }
        }
    }

    public void PlayImpactShake()
    {
        StopCoroutineIfRunning(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeCoroutine());
    }

    public void PlayFinalImpactShake()
    {
        StopCoroutineIfRunning(shakeCoroutine);
        shakeCoroutine = StartCoroutine(ShakeCoroutine(true));
    }

    public void ResetCamera()
    {
        StopCoroutineIfRunning(zoomCoroutine);
        StopCoroutineIfRunning(followCoroutine);
        followTarget = null;
        shakeOffset = Vector3.zero;
        isShaking = false;
        activeClashCount = 0;
        currentOrthoSize = defaultOrthoSize;
        targetPosition = defaultPosition + new Vector3(0, 0, cameraHeight);
    }

    public void AutoFitUnitsInView()
    {
        var unitViews = FindObjectsOfType<UnitView>();
        if (unitViews.Length == 0) return;

        Vector3 min = unitViews[0].transform.position;
        Vector3 max = unitViews[0].transform.position;
        foreach (var v in unitViews)
        {
            min = Vector3.Min(min, v.transform.position);
            max = Vector3.Max(max, v.transform.position);
        }

        Vector3 center = (min + max) * 0.5f;
        float width = Mathf.Abs(max.x - min.x);
        float height = Mathf.Abs(max.y - min.y);
        float aspect = mainCamera.aspect;

        // Tính size cần thiết để fit cả width lẫn height
        float sizeByHeight = height * 0.5f;
        float sizeByWidth = width * 0.5f / aspect;
        float required = Mathf.Max(sizeByHeight, sizeByWidth);

        // Buffer + min từ Inspector (không hardcode)
        float fitSize = Mathf.Max(required * autoFitBuffer, autoFitMinSize);

        defaultOrthoSize = fitSize;
        defaultPosition = center;
        currentOrthoSize = fitSize;
        targetPosition = center + new Vector3(0, 0, cameraHeight);
        followTarget = null;
        shakeOffset = Vector3.zero;

        Debug.Log($"[CombatCamera] Auto-fit: Size={fitSize:F2}, Center={center}, Units={unitViews.Length}");
    }

    public void ScamAdjustDistance(float factor)
    {
        defaultOrthoSize = Mathf.Max(defaultOrthoSize * Mathf.Clamp(factor, 0.5f, 2f), 2f);
    }

    public void ZoomToArea(Vector3 center, float radius)
    {
        StopCoroutineIfRunning(zoomCoroutine);
        followTarget = null;
        targetPosition = center + new Vector3(0, 0, cameraHeight);
        zoomCoroutine = StartCoroutine(ZoomInCoroutine(damageZoomSize));
    }

    // ── Coroutines ────────────────────────────────────────────
    private IEnumerator ZoomInCoroutine(float targetSize)
    {
        float start = currentOrthoSize, elapsed = 0f;
        while (elapsed < zoomInDuration)
        {
            elapsed += Time.deltaTime;
            currentOrthoSize = Mathf.Lerp(start, targetSize,
                EaseInOutQuad(Mathf.Clamp01(elapsed / zoomInDuration)));
            yield return null;
        }
        currentOrthoSize = targetSize;
    }

    private IEnumerator ZoomOutCoroutine()
    {
        float start = currentOrthoSize, elapsed = 0f;
        while (elapsed < zoomOutDuration)
        {
            elapsed += Time.deltaTime;
            currentOrthoSize = Mathf.Lerp(start, defaultOrthoSize,
                EaseInOutQuad(Mathf.Clamp01(elapsed / zoomOutDuration)));
            yield return null;
        }
        currentOrthoSize = defaultOrthoSize;
        followTarget = null;
        targetPosition = defaultPosition + new Vector3(0, 0, cameraHeight);
    }

    private IEnumerator ClashZoomSequence(Vector3 clashCenter)
    {
        float start = currentOrthoSize, elapsed = 0f;
        targetPosition = clashCenter + new Vector3(0, 0, cameraHeight);
        while (elapsed < zoomInDuration)
        {
            elapsed += Time.deltaTime;
            currentOrthoSize = Mathf.Lerp(start, clashZoomSize,
                EaseInOutQuad(Mathf.Clamp01(elapsed / zoomInDuration)));
            yield return null;
        }
        currentOrthoSize = clashZoomSize;
        yield return new WaitForSeconds(0.1f);
        yield return StartCoroutine(ShakeCoroutine());
        yield return new WaitForSeconds(0.3f);
    }

    private IEnumerator ShakeCoroutine(bool isFinalHit = false)
    {
        isShaking = true;
        float intensity = isFinalHit ? finalHitShakeIntensity : shakeIntensity;
        float duration = isFinalHit ? finalHitShakeDuration : shakeDuration;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float decay = 1f - (elapsed / duration);
            float noiseX = Mathf.PerlinNoise(elapsed * shakeFrequency, 0f) - 0.5f;
            float noiseY = Mathf.PerlinNoise(elapsed * shakeFrequency, 1f) - 0.5f;
            shakeOffset = new Vector3(noiseX * intensity * decay,
                                       noiseY * intensity * decay, 0f);
            yield return null;
        }
        shakeOffset = Vector3.zero;
        isShaking = false;
    }

    // ── Event Handlers ────────────────────────────────────────
    private void HandleCombatStarted() => Invoke(nameof(AutoFitUnitsInView), 0.2f);

    private void HandleClashResolved(ClashResult result)
    {
        if (result.Winner == null) return;
        var view = FindUnitView(result.Winner);
        if (view != null) { ZoomToUnit(view.transform, damageZoomSize); PlayImpactShake(); }
    }

    private void HandleRoundEnded() => ResetCamera();
    private void HandleCombatEnd() => ResetCamera();

    // ── Helpers ───────────────────────────────────────────────
    private void StopCoroutineIfRunning(Coroutine c) { if (c != null) StopCoroutine(c); }

    private UnitView FindUnitView(CombatUnit unit)
    {
        foreach (var v in FindObjectsOfType<UnitView>())
            if (v.LinkedUnit == unit) return v;
        return null;
    }

    private float EaseInOutQuad(float t) =>
        t < 0.5f ? 2f * t * t : -1f + (4f - 2f * t) * t;
}