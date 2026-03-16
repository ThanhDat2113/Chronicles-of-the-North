using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Validates encounter setup in the scene.
/// Add this to any GameObject to check for missing references.
/// </summary>
public class SetupValidator : MonoBehaviour
{
    private void Start()
    {
        Debug.Log("\n" + new string('=', 60));
        Debug.Log("🔍 SETUP VALIDATION");
        Debug.Log(new string('=', 60));

        // Check SceneTransitionManager
        if (SceneTransitionManager.Instance != null)
        {
            Debug.Log("✅ SceneTransitionManager found");
            if (SceneTransitionManager.Instance.fadeImage == null)
                Debug.LogError("   ❌ fadeImage is NULL!");
            else
                Debug.Log("   ✅ fadeImage is assigned");
        }
        else
        {
            Debug.LogError("❌ SceneTransitionManager.Instance is NULL!");
        }

        // Check EncounterCombatBridge
        if (EncounterCombatBridge.Instance != null)
        {
            Debug.Log("✅ EncounterCombatBridge found");
        }
        else
        {
            Debug.LogError("❌ EncounterCombatBridge.Instance is NULL!");
        }

        // Check MapEnemy
        var mapEnemy = FindObjectOfType<MapEnemy>();
        if (mapEnemy != null)
        {
            Debug.Log($"✅ MapEnemy found: {mapEnemy.gameObject.name}");
            if (mapEnemy.GetComponent<EncounterTimelineController>() == null)
            {
                Debug.LogError("   ❌ EncounterTimelineController component missing!");
            }
            else
            {
                Debug.Log("   ✅ EncounterTimelineController component found");
            }

            var timeline = mapEnemy.GetComponent<EncounterTimelineController>();
            if (timeline != null)
            {
                if (timeline.director == null)
                    Debug.LogError("   ❌ PlayableDirector is NULL!");
                else
                    Debug.Log("   ✅ PlayableDirector is assigned");

                if (timeline.signalReceiver == null)
                    Debug.LogError("   ❌ EncounterSignalReceiver is NULL!");
                else
                    Debug.Log("   ✅ EncounterSignalReceiver is assigned");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ MapEnemy not found in scene (only spawned on demand?)");
        }

        // Check Build Settings
        var scenes = new string[SceneManager.sceneCountInBuildSettings];
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            scenes[i] = System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
        }
        Debug.Log($"📋 Build Settings scenes: {string.Join(", ", scenes)}");

        Debug.Log(new string('=', 60) + "\n");
    }
}
