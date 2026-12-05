using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Umpan balik tombol: sedikit membesar saat disorot dan mengecil saat ditekan.
/// Dipasang otomatis ke semua tombol oleh <see cref="ButtonTweenAttacher"/>, jadi tidak perlu ditambahkan manual.
/// </summary>
[DisallowMultipleComponent]
public class ButtonTween : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float hoverScale = 1.04f;
    public float pressScale = 0.94f;
    public float duration = 0.1f;
    [Tooltip("Suara saat ditekan (nama di Sfx); kosong = tanpa suara")]
    public string pressSound = Sfx.Click;
    public bool hoverSound = true;

    /// <summary>Ganti suara tekan sebuah tombol, mis. tab memakai Sfx.Tab.</summary>
    public static void SetSound(Button b, string sound)
    {
        if (!b) return;
        var t = b.GetComponent<ButtonTween>();
        if (!t) t = b.gameObject.AddComponent<ButtonTween>();
        t.pressSound = sound;
    }

    Button button;
    Vector3 baseScale = Vector3.one;
    bool hovered;

    void Awake()
    {
        button = GetComponent<Button>();
        baseScale = transform.localScale;
    }

    void OnDisable()
    {
        hovered = false;
        transform.DOKill();
        transform.localScale = baseScale;
    }

    bool Active => button && button.IsActive() && button.IsInteractable();

    public void OnPointerEnter(PointerEventData e)
    {
        hovered = true;
        if (!Active) return;
        To(hoverScale);
        if (hoverSound) Sfx.Play(Sfx.Hover);
    }
    public void OnPointerExit(PointerEventData e) { hovered = false; To(1f); }
    public void OnPointerDown(PointerEventData e)
    {
        if (!Active || e.button != PointerEventData.InputButton.Left) return;
        To(pressScale);
        if (!string.IsNullOrEmpty(pressSound)) Sfx.Play(pressSound);
    }
    public void OnPointerUp(PointerEventData e) => To(hovered && Active ? hoverScale : 1f);

    void To(float k)
    {
        transform.DOKill();
        transform.DOScale(baseScale * k, duration).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
    }
}

/// <summary>
/// Memasang <see cref="ButtonTween"/> ke setiap tombol yang aktif, termasuk tombol yang dibuat saat permainan berjalan.
/// </summary>
public class ButtonTweenAttacher : MonoBehaviour
{
    float next;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        DOTween.Init();
        var go = new GameObject("button_tween_attacher");
        go.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(go);
        go.AddComponent<ButtonTweenAttacher>();
    }

    void Update()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 0.25f;
        foreach (var b in FindObjectsByType<Button>(FindObjectsInactive.Exclude))
            if (!b.GetComponent<ButtonTween>()) b.gameObject.AddComponent<ButtonTween>();
    }
}
