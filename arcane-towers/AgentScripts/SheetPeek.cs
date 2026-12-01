// ============================================================
// Клас: SheetPeek
// Відповідальність: агент-інструмент — зберігає збільшений фрагмент аркуша спрайтів (перші рядки × 6 кадрів, ×2, nearest) у PNG,
//   щоб роздивитися кадри (наприклад, де меч Воїна в кожному кадрі). Нічого не змінює в проєкті.
// Хто викликає / від чого залежить: `unity command script run --file AgentScripts/SheetPeek.cs --entry ArcaneTowers.AgentScripts.SheetPeek.Warrior`.
// Ключові правила GDD: —
// ============================================================
using System.IO;
using UnityEngine;

namespace ArcaneTowers.AgentScripts
{
    public static class SheetPeek
    {
        public static void Warrior() => Peek("Assets/ThirdParty/TinySwords_CC0/Factions/Knights/Troops/Warrior/Blue/Warrior_Blue.png", 192, 4, "Screenshots/peek-warrior.png");
        public static void Torch() => Peek("Assets/ThirdParty/TinySwords_CC0/Factions/Goblins/Troops/Torch/Blue/Torch_Blue.png", 192, 5, "Screenshots/peek-torch.png");
        public static void Pawn() => Peek("Assets/ThirdParty/TinySwords_CC0/Factions/Knights/Troops/Pawn/Blue/Pawn_Blue.png", 192, 6, "Screenshots/peek-pawn.png");
        public static void Spearman() => Peek("Assets/_Game/Art/Units/Spearman/Spearman_Blue.png", 192, 5, "Screenshots/peek-spearman.png");
        public static void SpearmanRed() => Peek("Assets/_Game/Art/Units/Spearman/Spearman_Red.png", 192, 1, "Screenshots/peek-spearman-red.png");

        // rows рядків зверху, по 6 кадрів, центральна частина клітинки 128×128, масштаб ×2.
        private static void Peek(string path, int cell, int rows, string outPath)
        {
            var t = new Texture2D(2, 2);
            t.LoadImage(File.ReadAllBytes(path));
            const int crop = 128, scale = 2, cols = 6;
            int off = (cell - crop) / 2;
            var o = new Texture2D(cols * crop * scale, rows * crop * scale);
            var bg = new Color32[o.width * o.height];
            for (int i = 0; i < bg.Length; i++) bg[i] = new Color32(120, 170, 90, 255);
            o.SetPixels32(bg);
            for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            for (int y = 0; y < crop; y++)
            for (int x = 0; x < crop; x++)
            {
                Color px = t.GetPixel(c * cell + off + x, t.height - (r + 1) * cell + off + y);
                if (px.a < 0.5f) continue;
                for (int dy = 0; dy < scale; dy++)
                for (int dx = 0; dx < scale; dx++)
                    o.SetPixel((c * crop + x) * scale + dx, ((rows - 1 - r) * crop + y) * scale + dy, px);
            }
            o.Apply();
            File.WriteAllBytes(outPath, o.EncodeToPNG());
            Debug.Log("SheetPeek → " + outPath);
        }
    }
}
