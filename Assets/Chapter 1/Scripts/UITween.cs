using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Animasi UI bersama berbasis DOTween. Semua tween memakai waktu tanpa skala (SetUpdate(true))
/// agar tetap berjalan saat permainan dijeda, dan terikat ke objeknya (SetLink) supaya otomatis
/// berhenti saat objek dihapus.
/// </summary>
public static class UITween
{
    /// <summary>
    /// Jendela muncul: latar memudar masuk, kotak jendela membesar sedikit dengan pantulan.
    /// Jika root adalah latar gelap layar penuh, yang dibesarkan adalah jendela di dalamnya.
    /// </summary>
    public static void PopIn(GameObject root, float duration = 0.28f, Transform window = null)
    {
        if (!root) return;
        var group = Group(root);
        group.DOKill();
        group.alpha = 0f;
        group.DOFade(1f, duration * 0.7f).SetUpdate(true).SetLink(root);

        if (!window) window = WindowOf(root.transform);
        window.DOKill();
        window.localScale = Vector3.one * 0.88f;
        window.DOScale(1f, duration).SetEase(Ease.OutBack).SetUpdate(true).SetLink(window.gameObject);
    }

    /// <summary>Elemen daftar muncul: memudar dan membesar dari 0.92, bisa ditunda untuk efek berurutan.</summary>
    public static void Appear(Component target, float delay = 0f, float duration = 0.22f)
    {
        if (!target) return;
        var go = target.gameObject;
        var group = Group(go);
        group.DOKill();
        group.alpha = 0f;
        group.DOFade(1f, duration).SetDelay(delay).SetUpdate(true).SetLink(go);

        var t = target.transform;
        t.DOKill();
        t.localScale = Vector3.one * 0.92f;
        t.DOScale(1f, duration).SetDelay(delay).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(go);
    }

    /// <summary>Panel tab berganti: isi memudar masuk dan sedikit naik.</summary>
    public static void FadeIn(GameObject panel, float duration = 0.18f)
    {
        if (!panel) return;
        var group = Group(panel);
        group.DOKill();
        group.alpha = 0f;
        group.DOFade(1f, duration).SetUpdate(true).SetLink(panel);
    }

    /// <summary>Menarik perhatian pada nilai yang berubah (uang, status, bintang).</summary>
    public static void Punch(Component target, float strength = 0.15f, float duration = 0.3f)
    {
        if (!target || !target.gameObject.activeInHierarchy) return;
        var t = target.transform;
        t.DOComplete();
        t.DOPunchScale(Vector3.one * strength, duration, 6, 0.6f).SetUpdate(true).SetLink(t.gameObject);
    }

    /// <summary>Getar singkat ke samping, mis. saat status menjadi buruk.</summary>
    public static void Shake(Component target, float strength = 6f, float duration = 0.35f)
    {
        if (!target || !target.gameObject.activeInHierarchy) return;
        var t = target.transform;
        t.DOComplete();
        t.DOShakePosition(duration, new Vector3(strength, 0f, 0f), 18, 0f).SetUpdate(true).SetLink(t.gameObject);
    }

    static CanvasGroup Group(GameObject go)
    {
        var g = go.GetComponent<CanvasGroup>();
        return g ? g : go.AddComponent<CanvasGroup>();
    }

    // Latar penuh layar (anchor 0..1) dianggap peredup; jendelanya adalah anak pertama yang aktif dan punya gambar.
    static Transform WindowOf(Transform root)
    {
        var rt = root as RectTransform;
        bool fullScreen = rt && rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one;
        if (!fullScreen) return root;
        foreach (Transform child in root)
            if (child.gameObject.activeSelf && child.GetComponent<Image>()) return child;
        return root;
    }
}
