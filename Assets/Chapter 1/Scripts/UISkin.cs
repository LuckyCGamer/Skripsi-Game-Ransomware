using TMPro;
using UnityEngine;

/// <summary>
/// Tampilan bersama untuk antarmuka yang dibuat dari kode (menu jeda, kartu pembuka chapter):
/// sprite jendela dan tombol serta font yang sama dengan pop-up game. Disimpan di Resources/UISkin.
/// </summary>
[CreateAssetMenu(menuName = "Skripsi/UI Skin", fileName = "UISkin")]
public class UISkin : ScriptableObject
{
    public Sprite window;
    public Sprite button;
    [Tooltip("Pengali piksel sprite sliced (sama dengan pop-up: 0.5)")]
    public float pixelsPerUnitMultiplier = 0.5f;
    public TMP_FontAsset font;
    public Color textColor = new Color(0.086f, 0.094f, 0.235f);
    public Color bodyColor = new Color(0.133f, 0.149f, 0.251f);
    public Color highlightColor = new Color(0.82f, 0.97f, 0.95f);

    [Header("Pemandu tutorial (NPC resepsionis)")]
    public string guideName = "Resepsionis";
    [Tooltip("Bilah dialog yang sama dengan dialog lobby (Dialog_Bar)")]
    public Sprite guideDialogBar;
    public Sprite[] guidePortraitIdle;
    public Sprite[] guidePortraitTalk;
    [Tooltip("Frame panah memantul (indikator dialog), juga dipakai untuk menunjuk objek")]
    public Sprite[] guideArrow;

    [Header("Laporan kerugian Chapter 3")]
    public Sprite lossMoneyIcon;
    public Sprite lossTimeIcon;
    public Sprite lossDataIcon;

    static UISkin cached;
    public static UISkin Get() => cached ? cached : cached = Resources.Load<UISkin>("UISkin");
}
