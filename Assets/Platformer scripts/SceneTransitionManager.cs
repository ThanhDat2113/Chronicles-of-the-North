using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Scene transition manager - simplified version.
/// Handles fade effects when switching scenes.
/// 
/// Setup:
/// 1. Add empty GameObject "SceneTransitionManager" at ROOT level (not nested)
/// 2. Attach this script
/// 3. Create Canvas (Screen Space - Overlay, Sort Order 999)
/// 4. Add Image child "FadePanel" (black, full screen, alpha 0)
/// 5. Drag FadePanel Image into fadeImage field
/// 6. Assign scene names matching Build Settings
/// </summary>
public class SceneTransitionManager : MonoBehaviour
{
    public static SceneTransitionManager Instance { get; private set; }

    [Header("UI References")]
    public Image fadeImage;
    public float fadeDuration = 0.5f;

    [Header("Scene Names")]
    public string mapSceneName = "MapScene";
    public string combatSceneName = "CombatScene";

    private bool isTransitioning = false;

    private void Awake()
    {
        // Singleton pattern - destroy if already exists
        if (Instance != null && Instance != this)
        {
            Debug.Log($"[SceneTransitionManager] Duplicate found, destroying");
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        Debug.Log("[SceneTransitionManager] ✅ Initialized (DontDestroyOnLoad)");
        
        if (fadeImage == null)
        {
            Debug.LogError("[SceneTransitionManager] ❌ fadeImage is NULL! Assign FadePanel Image in inspector!");
            return;
        }

        // Start with black screen
        fadeImage.color = new Color(0, 0, 0, 1);
        StartCoroutine(FadeInInitial());
    }

    // ─────────────────────────────────────────────────────────
    // Public transition methods
    // ─────────────────────────────────────────────────────────

    public void GoToCombat()
    {
        if (isTransitioning)
        {
            Debug.LogWarning("[SceneTransitionManager] Already transitioning!");
            return;
        }
        Debug.Log("[SceneTransitionManager] 🔴 GoToCombat → " + combatSceneName);
        StartCoroutine(DoTransition(combatSceneName));
    }

    public void GoToMap()
    {
        if (isTransitioning) return;
        Debug.Log("[SceneTransitionManager.GoToMap] Transitioning to " + mapSceneName);
        StartCoroutine(DoTransition(mapSceneName));
    }

    public void GoToScene(string sceneName)
    {
        if (isTransitioning) return;
        Debug.Log($"[SceneTransitionManager.GoToScene] Transitioning to {sceneName}");
        StartCoroutine(DoTransition(sceneName));
    }

    // ─────────────────────────────────────────────────────────
    // Transition coroutines
    // ─────────────────────────────────────────────────────────

    private IEnumerator FadeInInitial()
    {
        yield return StartCoroutine(FadeIn());
    }

    private IEnumerator DoTransition(string sceneName)
    {
        isTransitioning = true;
        Debug.Log("[SceneTransitionManager.DoTransition] Starting transition to: " + sceneName);

        // Fade to black
        yield return StartCoroutine(FadeOut());
        Debug.Log("[SceneTransitionManager] Fade out complete, loading scene...");

        // Load scene
        yield return SceneManager.LoadSceneAsync(sceneName);
        Debug.Log("[SceneTransitionManager] Scene loaded, fading in...");

        // Fade back in
        yield return StartCoroutine(FadeIn());

        isTransitioning = false;
        Debug.Log("[SceneTransitionManager] ✅ Scene transition complete to: " + sceneName);
    }

    private IEnumerator FadeOut()
    {
        if (fadeImage == null) yield break;

        float elapsed = 0f;
        Color color = fadeImage.color;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            color.a = Mathf.Clamp01(elapsed / fadeDuration);
            fadeImage.color = color;
            yield return null;
        }

        color.a = 1f;
        fadeImage.color = color;
    }

    private IEnumerator FadeIn()
    {
        if (fadeImage == null) yield break;

        float elapsed = 0f;
        Color color = fadeImage.color;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.deltaTime;
            color.a = Mathf.Clamp01(1f - elapsed / fadeDuration);
            fadeImage.color = color;
            yield return null;
        }

        color.a = 0f;
        fadeImage.color = color;
    }
}