using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hasil akhir (Gambar 3.10): skor total maks. 300, ringkasan keputusan ketiga chapter, dan pilihan bermain lagi.
/// Jika <see cref="resultScreen"/> diisi, hasil ditampilkan bergaya skor game: halaman Skor (bilah per chapter),
/// lalu halaman Benar dan Salah yang menggabungkan keputusan dari ketiga chapter.
/// </summary>
public class FinalResultController : MonoBehaviour
{
    [SerializeField] TMP_Text totalText;
    [SerializeField] ChapterResultView chapter1;
    [SerializeField] ChapterResultView chapter2;
    [SerializeField] ChapterResultView chapter3;
    [SerializeField] Button playAgainButton;
    [SerializeField] Button quitButton;
    [SerializeField] string mainMenuSceneName = "StartScreen";
    [SerializeField] string lobbySceneName = "Lobby";
    [Tooltip("Layar hasil bergaya skor game (opsional); jika kosong, dipakai tampilan daftar lama")]
    [SerializeField] ResultScreen resultScreen;

    static readonly string[] Titles = { "Chapter 1 - Investigasi", "Chapter 2 - Persiapan Pertahanan", "Chapter 3 - Serangan Ransomware" };

    void Start()
    {
        if (resultScreen)
        {
            ShowResultScreen();
            return;
        }
        chapter1.Show(Titles[0], GameSession.Chapter1Score, GameSession.Chapter1Summary);
        chapter2.Show(Titles[1], GameSession.Chapter2Score, GameSession.Chapter2Summary);
        chapter3.Show(Titles[2], GameSession.Chapter3Score, GameSession.Chapter3Summary);
        totalText.text = $"{GameSession.TotalScore} / 300";

        playAgainButton.onClick.AddListener(PlayAgain);
        quitButton.onClick.AddListener(Quit);
    }

    void ShowResultScreen()
    {
        var final = new ResultScreen.Report { total = GameSession.TotalScore, max = 300 };
        var scores = new[] { GameSession.Chapter1Score, GameSession.Chapter2Score, GameSession.Chapter3Score };
        var reports = new[] { GameSession.Chapter1Report, GameSession.Chapter2Report, GameSession.Chapter3Report };
        int penalty = 0, unplayed = 0;

        for (int i = 0; i < 3; i++)
        {
            bool played = scores[i] >= 0;
            if (!played) unplayed++;
            final.AddCategory(Titles[i], Mathf.Max(0, scores[i]), 100);
            if (reports[i] == null) continue;
            penalty += reports[i].penalty;
            foreach (var item in reports[i].items)
                final.Add(item.correct, $"Chapter {i + 1} · {item.category}", item.title, item.detail);
        }

        // Pengurangan sudah termasuk dalam skor tiap chapter; di sini hanya ditampilkan sebagai keterangan.
        final.penalty = penalty;
        final.penaltyLabel = "Total pengurangan";
        if (unplayed > 0) final.note = $"{unplayed} chapter belum dimainkan dan dihitung 0.";

        // Setelah skor akhir pemain bisa kembali ke lobby (main lagi) atau ke menu utama.
        resultScreen.Show("Hasil Akhir", final, "Kembali ke Lobby", BackToLobby);
        resultScreen.SetSecondary("Menu Utama", PlayAgain);
    }

    void PlayAgain()
    {
        GameSession.Reset();
        SceneFade.LoadScene(mainMenuSceneName);
    }

    void BackToLobby()
    {
        GameSession.Reset();
        SceneFade.LoadScene(Application.CanStreamedLevelBeLoaded(lobbySceneName) ? lobbySceneName : mainMenuSceneName);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
