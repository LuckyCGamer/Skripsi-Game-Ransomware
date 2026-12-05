using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

// Shows "> Label <" in teal on the selected button, so keyboard and mouse users see the same focus.
public class MenuButtonFx : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    [SerializeField] private TMP_Text label;
    [SerializeField] private Color normalColor = new Color32(240, 244, 250, 255);
    [SerializeField] private Color selectedColor = new Color32(127, 224, 212, 255);

    private string baseText;

    private void Awake()
    {
        if (!label) label = GetComponentInChildren<TMP_Text>();
        baseText = label.text;
    }

    private void OnDisable() => SetSelected(false);

    public void OnSelect(BaseEventData e) => SetSelected(true);
    public void OnDeselect(BaseEventData e) => SetSelected(false);

    public void OnPointerEnter(PointerEventData e)
    {
        if (EventSystem.current) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    private void SetSelected(bool on)
    {
        if (!label || baseText == null) return;
        label.text = on ? $"> {baseText} <" : baseText;
        label.color = on ? selectedColor : normalColor;
    }
}
