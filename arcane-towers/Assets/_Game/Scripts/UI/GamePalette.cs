// ============================================================
// Клас: GamePalette
// Відповідальність: єдине джерело кольорів гри (арт-біблія docs/ART-BIBLE.md). Hex узято піпеткою з самих спрайтів Tiny Swords CC0
//   (AgentScripts/PaletteSampler, E8-T1), тому UI, тло, ефекти й текст збігаються з піксель-артом. Лише дані, без логіки.
// Хто викликає / від чого залежить: білдери сцени й HUD, view-класи (з E8-T2…E8-T5); нічого не залежить від логіки бою.
// Ключові правила GDD: §10 — HUD у стилі гри.
// ============================================================
using UnityEngine;

namespace ArcaneTowers.UI
{
    public static class GamePalette
    {
        // --- Світ (Tilemap_Flat, Water, Foam, Tree) ---
        public static readonly Color Water = Hex(0x47ABA9);          // вода й тло камери
        public static readonly Color Foam = Hex(0xC6F0DB);           // піна, світлі відблиски
        public static readonly Color Grass = Hex(0x9BB94E);          // трава
        public static readonly Color GrassShade = Hex(0x79A863);     // тінь трави, кущі
        public static readonly Color Path = Hex(0xF1DA84);           // пісок доріг
        public static readonly Color Foliage = Hex(0x2F966A);        // крони дерев

        // --- Команди (Tower_Blue / Tower_Red) ---
        public static readonly Color Player = Hex(0x448E9F);         // гравець: основний
        public static readonly Color PlayerLight = Hex(0x5AB9BB);    // гравець: світлий (смуги HP, кільця)
        public static readonly Color Enemy = Hex(0xB65555);          // ворог: основний
        public static readonly Color EnemyLight = Hex(0xC5836E);     // ворог: світлий

        // --- UI-матеріали (Carved_9Slides, дерево башт, Ribbon_Yellow) ---
        public static readonly Color Parchment = Hex(0xCCB88D);      // пергамент панелей
        public static readonly Color Wood = Hex(0xB48355);           // дерево
        public static readonly Color WoodDark = Hex(0x6F5A48);       // темне дерево, рамки
        public static readonly Color Gold = Hex(0xDAB570);           // акцент: вибір, перемога, корони
        public static readonly Color Energy = Hex(0x945CEB);         // енергія (усталений колір E4-T8)

        // --- Текст і тіні ---
        public static readonly Color Ink = Hex(0x161C2E);            // контур усіх спрайтів Tiny Swords; тіні, обведення тексту
        public static readonly Color TextDark = Hex(0x3F2914);       // текст на пергаменті
        public static readonly Color TextLight = Hex(0xFFFCE7);      // текст на темному/кольоровому
        public static readonly Color Damage = Hex(0xE8574A);         // спалах удару, відмова
        public static readonly Color Heal = Hex(0x6BD36B);           // лікування

        /// <summary>Затемнення екрана: колір контуру з прозорістю alpha (не чистий чорний — правило арт-біблії).</summary>
        public static Color Dim(float alpha)
        {
            Color c = Ink;
            c.a = alpha;
            return c;
        }

        private static Color Hex(uint rgb)
        {
            return new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
        }
    }
}
