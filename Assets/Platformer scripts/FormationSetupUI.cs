using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Formation setup UI — shown before encounter starts.
/// Allows player to drag characters to reposition them in the grid.
/// 
/// SETUP:
/// 1. Create a Canvas (Screen Space - Overlay)
/// 2. Create a Panel container for the formation grid
/// 3. Create character position slots (5 draggable items)
/// 4. Add a "Start Battle" button
/// 5. Attach this script to the Canvas
/// 6. Reference FromMapEnemy when encounter is triggered
/// </summary>
public class FormationSetupUI : MonoBehaviour
{
    [Header("UI References")]
    public Canvas canvas;
    public Button startBattleButton;
    public Transform formationGridContainer;
    public GameObject characterSlotPrefab;

    [Header("Config")]
    public float slotSpacing = 150f;

    private List<(CharacterData data, int level, int slot)> currentFormation;
    private MapPlayerController currentPlayer;
    private EncounterTimelineController timelineController;
    private List<FormationSlotUI> slotUIs = new();

    private void Start()
    {
        if (canvas != null) canvas.gameObject.SetActive(false);
        if (startBattleButton != null) startBattleButton.onClick.AddListener(OnStartBattleClicked);
    }

    public void ShowFormationSetup(
        List<(CharacterData, int, int)> formation,
        MapPlayerController player,
        EncounterTimelineController timeline)
    {
        currentFormation = new List<(CharacterData, int, int)>(formation);
        currentPlayer = player;
        timelineController = timeline;

        if (canvas != null) canvas.gameObject.SetActive(true);
        RebuildFormationDisplay();
        
        Debug.Log($"[FormationSetupUI] Showing formation setup: {formation.Count} characters");
    }

    private void RebuildFormationDisplay()
    {
        // Clear old slots
        foreach (var slotUI in slotUIs)
        {
            if (slotUI != null) Destroy(slotUI.gameObject);
        }
        slotUIs.Clear();

        if (formationGridContainer == null) return;

        // Create UI for each character
        for (int i = 0; i < currentFormation.Count; i++)
        {
            var (data, level, slot) = currentFormation[i];

            var go = Instantiate(characterSlotPrefab, formationGridContainer);
            var slotUI = go.GetComponent<FormationSlotUI>();
            if (slotUI == null) slotUI = go.AddComponent<FormationSlotUI>();

            slotUI.Setup(data, i, this);
            slotUIs.Add(slotUI);

            // Position in grid (simple 5-slot layout)
            var rect = go.GetComponent<RectTransform>();
            if (rect != null)
            {
                rect.anchoredPosition = new Vector2((i % 3) * slotSpacing, -(i / 3) * slotSpacing);
            }
        }
    }

    public void SwapCharacterPositions(int indexA, int indexB)
    {
        if (indexA < 0 || indexA >= currentFormation.Count ||
            indexB < 0 || indexB >= currentFormation.Count)
            return;

        // Swap in list
        var temp = currentFormation[indexA];
        currentFormation[indexA] = currentFormation[indexB];
        currentFormation[indexB] = temp;

        // Update UI
        RebuildFormationDisplay();
        Debug.Log($"[FormationSetupUI] Swapped positions: {indexA} ↔ {indexB}");
    }

    private void OnStartBattleClicked()
    {
        Debug.Log("[FormationSetupUI] ✅ Start Battle clicked!");

        // Update the bridge with new formation
        if (EncounterCombatBridge.Instance != null)
        {
            EncounterCombatBridge.Instance.PrepareEncounter(currentFormation, null);
            Debug.Log("[FormationSetupUI] ✓ Updated bridge with new formation");
        }

        // Close UI
        if (canvas != null) canvas.gameObject.SetActive(false);

        // Start encounter
        if (timelineController != null && currentPlayer != null)
        {
            timelineController.StartEncounter(currentPlayer);
            Debug.Log("[FormationSetupUI] ✓ StartEncounter called");
        }
    }
}
