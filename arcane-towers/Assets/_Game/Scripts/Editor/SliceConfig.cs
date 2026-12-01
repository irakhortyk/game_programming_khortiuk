// ============================================================
// Клас: SliceConfig
// Відповідальність: ScriptableObject зі списком аркушів для нарізки (Data/Art/SliceConfig.asset) і єдиним правилом
//   іменування спрайтів {prefix}_{row}_{col}, щоб нарізка, тести й генерація анімацій узгоджувались без дублювання рядків.
// Хто викликає / від чого залежить: SliceConfigCreator (створює/заповнює), SpriteSheetSlicer (Slice All), SpriteImportRules
//   (Multiple для аркушів зі списку), SliceConfigTests. Лише Editor.
// Ключові правила GDD: §Р9 (кадри 192×192, 10 fps — fps тут не зберігається, його задасть E4-T3).
// ============================================================
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public class SliceConfig : ScriptableObject
    {
        public const string AssetPath = "Assets/_Game/Data/Art/SliceConfig.asset";

        public List<SliceEntry> entries = new List<SliceEntry>();

        /// <summary>Ім'я спрайта за правилом {prefix}_{row}_{col}; рядок 0 — верхній ряд аркуша.</summary>
        public static string SpriteName(string prefix, int row, int col)
        {
            return prefix + "_" + row + "_" + col;
        }

        /// <summary>Запис для шляху або null.</summary>
        public SliceEntry Find(string assetPath)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].path == assetPath) return entries[i];
            return null;
        }

        /// <summary>Запис за префіксом імен спрайтів (Warrior_Blue…) або null.</summary>
        public SliceEntry FindByPrefix(string prefix)
        {
            for (int i = 0; i < entries.Count; i++)
                if (entries[i].prefix == prefix) return entries[i];
            return null;
        }

        /// <summary>Чи є цей PNG аркушем для нарізки (тоді імпорт має бути Multiple).</summary>
        public bool Contains(string assetPath)
        {
            return Find(assetPath) != null;
        }
    }
}
