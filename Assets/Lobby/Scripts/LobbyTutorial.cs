using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Tutorial lobby oleh resepsionis, dimainkan setelah sapaan pertama: berjalan, membaca rak buku,
/// menu jeda, lalu menuju komputer untuk memulai Chapter 1.
/// </summary>
public static class LobbyTutorial
{
    public const string Key = "lobby";

    // Selama tutorial berjalan hanya benda yang sedang ditunjuk yang bisa dipakai (null = tidak ada).
    static LobbyInteractable focus;
    public static bool Allows(LobbyInteractable it) => !TutorialGuide.Running || it == focus;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => focus = null;

    public static void Play(bool force = false)
    {
        var player = Object.FindAnyObjectByType<LobbyPlayer>();
        var shelf = Object.FindAnyObjectByType<LobbyBookshelf>();
        var computer = Object.FindAnyObjectByType<LobbyComputer>();
        var reader = Object.FindAnyObjectByType<BookReader>(FindObjectsInactive.Include);
        if (!player) return;

        Vector3 start = default;
        bool opened = false;
        var arrowLift = Vector3.up * 0.45f; // panah sedikit di atas gelembung [E]

        var steps = new List<TutorialStep>
        {
            new TutorialStep
            {
                text = "Oh ya, karena kamu baru di sini, aku tunjukkan dulu cara bermainnya. " +
                       "Tekan E, Spasi, atau klik untuk melanjutkan.",
            },
            new TutorialStep
            {
                text = "Coba berjalan dengan tombol WASD atau tombol panah.",
                enter = () => { focus = null; start = player.transform.position; },
                until = () => player && Vector2.Distance(player.transform.position, start) > 1.5f,
            },
        };

        if (shelf && reader)
            steps.Add(new TutorialStep
            {
                text = "Bagus! Rak buku itu berisi buku tentang ransomware. Dekati rak buku, lalu tekan E untuk membacanya.",
                worldTarget = () => shelf ? shelf.PromptPosition + arrowLift : (Vector3?)null,
                enter = () => { focus = shelf; opened = false; },
                // Selesai setelah buku dibuka lalu ditutup lagi; pemandu bersembunyi selama buku terbuka.
                until = () =>
                {
                    if (reader && reader.IsOpen) opened = true;
                    return opened && (!reader || !reader.IsOpen);
                },
                hideWhile = () => reader && reader.IsOpen,
            });

        steps.Add(new TutorialStep
        {
            text = "Buku-buku itu bisa kamu baca lagi kapan saja. Isinya membantu di setiap chapter.",
        });
        steps.Add(new TutorialStep
        {
            text = "Tekan Esc kapan saja untuk menjeda permainan. Di sana ada pengaturan volume, layar penuh, " +
                   "dan tombol untuk mengulang tutorial.",
        });
        steps.Add(new TutorialStep
        {
            text = "Sekarang dekati komputer di meja resepsionis, lalu tekan E untuk memulai Chapter 1. Semangat!",
            worldTarget = () => computer ? computer.PromptPosition + arrowLift : (Vector3?)null,
            enter = () => focus = computer,
            until = () => !computer || !computer.CanInteract, // komputer mulai menyala
        });

        TutorialGuide.Play(Key, steps, null, force);
    }
}
