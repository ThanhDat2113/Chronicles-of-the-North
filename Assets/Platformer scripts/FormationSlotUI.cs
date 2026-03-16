using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

/// <summary>
/// Individual formation slot — draggable character in formation setup.
/// </summary>
public class FormationSlotUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private Image portrait;
    private TextMeshProUGUI characterName;
    private FormationSetupUI formationUI;
    private int characterIndex;
    private CharacterData characterData;

    private CanvasGroup canvasGroup;
    private Vector2 originalPosition;

    private void Awake()
    {
        portrait = GetComponent<Image>();
        characterName = GetComponentInChildren<TextMeshProUGUI>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void Setup(CharacterData data, int index, FormationSetupUI ui)
    {
        characterData = data;
        characterIndex = index;
        formationUI = ui;

        // Set display
        if (portrait != null && data.portrait != null)
            portrait.sprite = data.portrait;
        if (characterName != null)
            characterName.text = data.characterName;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        originalPosition = GetComponent<RectTransform>().anchoredPosition;
        if (canvasGroup != null) canvasGroup.alpha = 0.7f;
        Debug.Log($"[FormationSlot] Begin drag: {characterData.characterName}");
    }

    public void OnDrag(PointerEventData eventData)
    {
        GetComponent<RectTransform>().anchoredPosition += eventData.delta;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (canvasGroup != null) canvasGroup.alpha = 1f;

        // Check if dropped on another slot
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            formationUI.formationGridContainer as RectTransform,
            eventData.position,
            eventData.pressEventCamera,
            out Vector2 localPoint);

        // Simple grid snap detection
        int newSlot = GetClosestSlotIndex(localPoint);
        if (newSlot >= 0 && newSlot != characterIndex)
        {
            formationUI.SwapCharacterPositions(characterIndex, newSlot);
        }
        else
        {
            // Snap back if not dropped on valid slot
            GetComponent<RectTransform>().anchoredPosition = originalPosition;
        }
    }

    private int GetClosestSlotIndex(Vector2 worldPos)
    {
        // Simple 3-column grid detection
        int col = Mathf.RoundToInt(worldPos.x / 150f);
        int row = Mathf.RoundToInt(-worldPos.y / 150f);
        
        int slotIndex = row * 3 + col;
        return (slotIndex >= 0 && slotIndex < 5) ? slotIndex : -1;
    }
}
