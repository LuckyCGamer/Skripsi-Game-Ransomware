using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Chapter3
{
    /// <summary>
    /// Merakit serangan Chapter 3 secara acak dari bank skenario.
    /// Dari skenario dasar diambil deskripsi serangan, sistem yang pertama terinfeksi, dan sistem
    /// penyebaran pertama (keduanya disinggung di deskripsi). Urutan penyebaran berikutnya dan
    /// menit-menit penyebarannya diacak, sehingga pemain tidak bisa menghafal kapan dan ke mana
    /// ransomware menyebar.
    /// </summary>
    public static class Chapter3Generator
    {
        public static Chapter3Scenario Generate(Chapter3Scenario[] bank, int baseIndex, System.Random rng = null)
        {
            rng ??= new System.Random();
            var source = bank[baseIndex];
            var ordered = source.spread.Where(s => s.system != null).OrderBy(s => s.minute).ToList();

            // Semua sistem yang pernah muncul di bank, selain yang sudah terinfeksi sejak awal.
            var systems = bank.SelectMany(b => b.infectedSystems.Concat(b.spread.Select(s => s.system)))
                              .Where(s => s != null).Distinct()
                              .Where(s => !source.infectedSystems.Contains(s)).ToList();

            // Sistem penyebaran pertama tetap (sesuai deskripsi), sisanya diacak.
            var first = ordered.Count > 0 ? ordered[0].system : null;
            var rest = systems.Where(s => s != first).OrderBy(_ => rng.Next()).ToList();
            var order = new List<Chapter3System>();
            if (first != null) order.Add(first);
            order.AddRange(rest);

            // Menit penyebaran: langkah pertama di sekitar menit aslinya, lalu jarak acak.
            int minute = ordered.Count > 0 ? ordered[0].minute + rng.Next(-5, 6) : rng.Next(18, 31);
            minute = Mathf.Max(10, minute);
            var spread = new List<SpreadStep>();
            for (int i = 0; i < order.Count; i++)
            {
                if (i > 0) minute += i == 1 ? rng.Next(18, 33) : rng.Next(25, 41);
                spread.Add(new SpreadStep { system = order[i], minute = minute });
            }

            var result = ScriptableObject.CreateInstance<Chapter3Scenario>();
            result.name = "Generated_" + source.name;
            result.attackDescription = source.attackDescription;
            result.infectedSystems = source.infectedSystems.ToArray();
            result.spread = spread.ToArray();
            return result;
        }
    }
}
