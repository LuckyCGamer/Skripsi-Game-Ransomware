using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Pembaca buku (prefab ui_book_reader): menampilkan rak buku atau langsung satu buku.
/// Tombol: panah kiri/kanan atau A/D untuk ganti halaman, Esc untuk kembali/menutup.
/// </summary>
public class BookReader : MonoBehaviour
{
    [SerializeField] GameObject root;
    [SerializeField] TMP_Text headerTitle;
    [SerializeField] Button closeButton;

    [Header("Rak buku")]
    [SerializeField] GameObject libraryView;
    [SerializeField] Transform bookGrid;
    [Tooltip("Sampul buku contoh (nonaktif); teks pertama = judul, kedua = subjudul")]
    [SerializeField] Button bookTemplate;

    [Header("Halaman")]
    [SerializeField] GameObject pageView;
    [SerializeField] TMP_Text pageText;
    [SerializeField] TMP_Text pageNumber;
    [SerializeField] Button prevButton;
    [SerializeField] Button nextButton;
    [SerializeField] Button backButton;

    readonly List<Button> covers = new List<Button>();
    KnowledgeLibrary library;
    KnowledgeBook book;
    int page;
    Action onClose;

    public bool IsOpen => root.activeSelf;

    void Awake()
    {
        bookTemplate.gameObject.SetActive(false);
        root.SetActive(false);
        closeButton.onClick.AddListener(Close);
        prevButton.onClick.AddListener(() => Turn(-1));
        nextButton.onClick.AddListener(() => Turn(1));
        backButton.onClick.AddListener(ShowLibrary);
    }

    /// <summary>Buka rak buku berisi semua buku di library.</summary>
    public void OpenLibrary(KnowledgeLibrary lib, Action closed = null)
    {
        library = lib;
        onClose = closed;
        root.SetActive(true);
        BuildCovers();
        ShowLibrary();
    }

    /// <summary>Buka satu buku langsung (tanpa rak), mulai dari halaman startPage (0 = halaman pertama).</summary>
    public void OpenBook(KnowledgeBook b, Action closed = null, int startPage = 0)
    {
        library = null;
        onClose = closed;
        root.SetActive(true);
        ShowBook(b);
        if (startPage > 0) Turn(startPage);
    }

    public void Close()
    {
        root.SetActive(false);
        var cb = onClose;
        onClose = null;
        cb?.Invoke();
    }

    void BuildCovers()
    {
        foreach (var c in covers) Destroy(c.gameObject);
        covers.Clear();
        foreach (var b in library.books)
        {
            if (!b) continue;
            var cover = Instantiate(bookTemplate, bookGrid);
            cover.gameObject.SetActive(true);
            cover.targetGraphic.color = b.coverColor;
            var texts = cover.GetComponentsInChildren<TMP_Text>(true);
            texts[0].text = b.title;
            if (texts.Length > 1)
            {
                texts[1].text = b.subtitle;
                texts[1].margin = new Vector4(8f, 0f, 8f, 0f); // jarak dari tepi bidang sampul
            }
            var captured = b;
            cover.onClick.AddListener(() => ShowBook(captured));
            covers.Add(cover);
        }
    }

    void ShowLibrary()
    {
        if (!library) { Close(); return; }
        book = null;
        headerTitle.text = "Rak Buku";
        libraryView.SetActive(true);
        pageView.SetActive(false);
        backButton.gameObject.SetActive(false);
        Select(covers.Count > 0 ? covers[0] : closeButton);
    }

    void ShowBook(KnowledgeBook b)
    {
        book = b;
        page = 0;
        headerTitle.text = b.title;
        libraryView.SetActive(false);
        pageView.SetActive(true);
        backButton.gameObject.SetActive(library != null);
        ShowPage();
        Select(nextButton.interactable ? nextButton : closeButton);
    }

    void ShowPage()
    {
        int count = book.pages != null ? book.pages.Length : 0;
        pageText.text = count > 0 ? book.pages[page] : "";
        pageNumber.text = count > 0 ? $"Halaman {page + 1} / {count}" : "";
        prevButton.interactable = page > 0;
        nextButton.interactable = page < count - 1;
    }

    void Turn(int dir)
    {
        if (!book || book.pages == null) return;
        int p = Mathf.Clamp(page + dir, 0, book.pages.Length - 1);
        if (p == page) return;
        page = p;
        ShowPage();
        // Tetap fokus di tombol yang masih aktif agar navigasi keyboard tidak hilang.
        if (!nextButton.interactable) Select(prevButton);
        else if (!prevButton.interactable) Select(nextButton);
    }

    static void Select(Selectable s)
    {
        if (EventSystem.current && s) EventSystem.current.SetSelectedGameObject(s.gameObject);
    }

    void Update()
    {
        if (!IsOpen) return;
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.escapeKey.wasPressedThisFrame)
        {
            if (book && library) ShowLibrary();
            else Close();
            return;
        }
        if (!book) return;
        if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Turn(-1);
        if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Turn(1);
    }
}
