using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Mendeteksi hover dan klik pada tag &lt;link&gt; di dalam teks TMP (tautan di isi email).
/// Teks harus raycastTarget = true.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class InlineLinkText : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler, IPointerClickHandler
{
    /// <summary>Kursor masuk ke tautan (id tautan).</summary>
    public Action<string> LinkEnter;
    /// <summary>Kursor keluar dari tautan.</summary>
    public Action LinkExit;
    /// <summary>Tautan diklik (id tautan, tombol mouse).</summary>
    public Action<string, PointerEventData.InputButton> LinkClick;

    TMP_Text text;
    string hovered;

    void Awake()
    {
        text = GetComponent<TMP_Text>();
        text.raycastTarget = true;
    }

    void OnDisable() => SetHovered(null);

    /// <summary>Panggil setelah isi teks diganti agar hover lama tidak tertinggal.</summary>
    public void ResetHover() => hovered = null;

    string LinkAt(Vector2 screenPos, Camera cam)
    {
        int i = TMP_TextUtilities.FindIntersectingLink(text, screenPos, cam);
        return i < 0 ? null : text.textInfo.linkInfo[i].GetLinkID();
    }

    void SetHovered(string id)
    {
        if (id == hovered) return;
        hovered = id;
        if (id == null) LinkExit?.Invoke();
        else LinkEnter?.Invoke(id);
    }

    public void OnPointerEnter(PointerEventData e) => SetHovered(LinkAt(e.position, e.enterEventCamera));
    public void OnPointerMove(PointerEventData e) => SetHovered(LinkAt(e.position, e.enterEventCamera));
    public void OnPointerExit(PointerEventData e) => SetHovered(null);

    public void OnPointerClick(PointerEventData e)
    {
        string id = LinkAt(e.position, e.pressEventCamera);
        if (id != null) LinkClick?.Invoke(id, e.button);
    }
}
