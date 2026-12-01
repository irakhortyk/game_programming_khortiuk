// ============================================================
// Клас: AssetInventory
// Відповідальність: інвентаризує сторонні паки — обходить усі PNG в Assets/ThirdParty/, читає розміри з PNG-заголовка
//   і пише таблицю (шлях, ширина×висота, здогадка про сітку кадрів) у docs/asset-inventory.md.
// Хто викликає / від чого залежить: меню Tools → Arcane Towers → Asset Inventory (або eval `AssetInventory.Run()`).
//   Лише Editor; залежить тільки від файлової системи — не чекає імпорту текстур і не залежить від Max Size імпортера.
// Ключові правила GDD: §Р7 (комплект A: анімації Tiny Swords — кадри 192×192, тайли 64 px).
// ============================================================
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class AssetInventory
    {
        private const string ThirdPartyDir = "Assets/ThirdParty";
        private const string OutputPath = "docs/asset-inventory.md";
        /// <summary>Кандидати на розмір клітинки спрайт-аркуша (Tiny Swords: юніти 192, трупи/вогонь 128).</summary>
        private static readonly int[] CellCandidates = { 192, 128 };

        [MenuItem("Tools/Arcane Towers/Asset Inventory")]
        public static void Run()
        {
            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string report = BuildReport(Path.Combine(projectRoot, ThirdPartyDir));
            File.WriteAllText(Path.Combine(projectRoot, OutputPath), report, new UTF8Encoding(false));
            Debug.Log("AssetInventory: записано " + OutputPath);
        }

        /// <summary>Збирає Markdown-звіт: по таблиці на кожен пак (підпапку ThirdParty), рядки відсортовані за шляхом.</summary>
        public static string BuildReport(string thirdPartyAbsolute)
        {
            var sb = new StringBuilder();
            sb.Append("# Інвентар сторонніх паків (генерує `AssetInventory`, не редагувати вручну)\n\n");
            sb.Append("Сітка — здогадка: «N у ряд» якщо ширина кратна висоті; «C×R @S» якщо обидві сторони кратні S (192 або 128) і клітинок більше однієї; інакше «—» (один спрайт або інша клітинка, напр. тайли 64 px).\n\n");
            string[] packs = Directory.GetDirectories(thirdPartyAbsolute);
            System.Array.Sort(packs);
            int total = 0;
            foreach (string pack in packs)
            {
                string[] files = Directory.GetFiles(pack, "*.png", SearchOption.AllDirectories);
                System.Array.Sort(files);
                total += files.Length;
                sb.Append("## ").Append(Path.GetFileName(pack)).Append(" — ").Append(files.Length).Append(" PNG\n\n");
                if (files.Length == 0)
                {
                    sb.Append("(PNG немає — лише шрифти/звук/ліцензія)\n\n");
                    continue;
                }
                sb.Append("| Файл | Розмір | Сітка |\n|---|---|---|\n");
                foreach (string file in files)
                    sb.Append(Row(pack, file));
                sb.Append('\n');
            }
            sb.Append("Разом PNG: ").Append(total).Append('\n');
            return sb.ToString();
        }

        private static string Row(string pack, string file)
        {
            string rel = file.Substring(pack.Length + 1).Replace('\\', '/');
            if (!TryReadPngSize(file, out int w, out int h))
                return "| `" + rel + "` | не PNG | — |\n";
            return "| `" + rel + "` | " + w + "×" + h + " | " + GuessGrid(w, h) + " |\n";
        }

        /// <summary>Читає ширину й висоту з IHDR: байти 16–19 і 20–23, big-endian. Повертає false, якщо сигнатура не PNG.</summary>
        public static bool TryReadPngSize(string path, out int width, out int height)
        {
            width = height = 0;
            var header = new byte[24];
            using (FileStream fs = File.OpenRead(path))
            {
                if (fs.Read(header, 0, header.Length) < header.Length) return false;
            }
            // Сигнатура PNG: 0x89 'P' 'N' 'G'.
            if (header[0] != 0x89 || header[1] != 'P' || header[2] != 'N' || header[3] != 'G') return false;
            width = BigEndian(header, 16);
            height = BigEndian(header, 20);
            return true;
        }

        private static int BigEndian(byte[] b, int offset)
        {
            return (b[offset] << 24) | (b[offset + 1] << 16) | (b[offset + 2] << 8) | b[offset + 3];
        }

        /// <summary>Здогадка про сітку кадрів: горизонтальна стрічка квадратних кадрів або аркуш із клітинкою 192/128.</summary>
        public static string GuessGrid(int w, int h)
        {
            if (h > 0 && w % h == 0 && w / h > 1)
                return (w / h) + " у ряд (кадр " + h + "×" + h + ")";
            foreach (int cell in CellCandidates)
            {
                if (w % cell != 0 || h % cell != 0) continue;
                int cols = w / cell, rows = h / cell;
                if (cols > 1 && rows > 1)
                    return cols + "×" + rows + " @" + cell;
            }
            return "—";
        }
    }
}
