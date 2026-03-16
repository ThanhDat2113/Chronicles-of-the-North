using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Quản lý chuyển scene với hiệu ứng fade.
///
/// Setup:
///   1. Tạo GameObject "SceneTransitionManager" — đặt DontDestroyOnLoad
///   2. Tạo Canvas (Screen Space Overlay, Sort Order 999)
///      └── FadePanel (Image, full screen, màu đen, alpha=0)
///   3. Gán FadePanel vào field fadeImage
///   4. Thêm tên scene vào Build Settings
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("References")]
    public Image fadeImage;
    public float fadeDuration = 0.4f;

    [Header("Scene Names")]
    public string mapSceneName = "MapScene";
    public string combatSceneName = "CombatScene";

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Bắt đầu với màn hình đen → fade in
        if (fadeImage != null)
            fadeImage.color = Color.black;
        StartCoroutine(FadeIn());
    }

    // ── Public API ────────────────────────────────────────────

    public void GoToCombat() =>
        StartCoroutine(TransitionTo(combatSceneName));

    public void GoToMap() =>
        StartCoroutine(TransitionTo(mapSceneName));

    public void GoToScene(string sceneName) =>
        StartCoroutine(TransitionTo(sceneName));

    // ── Coroutines ────────────────────────────────────────────
    private IEnumerator TransitionTo(string sceneName)
    {
        yield return StartCoroutine(FadeOut());
        yield return SceneManager.LoadSceneAsync(sceneName);
        yield return StartCoroutine(FadeIn());
    }

    private IEnumerator FadeOut()
    {
        float elapsed = 0f;
        Color c = fadeImage != null ? fadeImage.color : Color.black;
        c.a = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            c.a = Mathf.Clamp01(elapsed / fadeDuration);
            if (fadeImage != null) fadeImage.color = c;
            yield return null;
        }
        c.a = 1f;
        if (fadeImage != null) fadeImage.color = c;
    }

    private IEnumerator FadeIn()
    {
        float elapsed = 0f;
        Color c = fadeImage != null ? fadeImage.color : Color.black;
        c.a = 1f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            c.a = Mathf.Clamp01(1f - elapsed / fadeDuration);
            if (fadeImage != null) fadeImage.color = c;
            yield return null;
        }
        c.a = 0f;
        if (fadeImage != null) fadeImage.color = c;
    }
}