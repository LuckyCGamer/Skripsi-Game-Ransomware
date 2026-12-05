using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>Meneruskan event hover dan klik pointer ke callback (dipakai untuk tautan di email).</summary>
public class HoverRelay : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public Action Enter;
    public Action Exit;
    /// <summary>Klik kiri / kanan / tengah.</summary>
    public Action<PointerEventData.InputButton> Click;

    public void OnPointerEnter(PointerEventData eventData) => Enter?.Invoke();
    public void OnPointerExit(PointerEventData eventData) => Exit?.Invoke();
    public void OnPointerClick(PointerEventData eventData) => Click?.Invoke(eventData.button);
}
