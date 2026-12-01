// ============================================================
// Клас: SliceEntry (+ SliceRow)
// Відповідальність: один запис конфігурації нарізки: який PNG, розмір клітинки, pivot, префікс імен спрайтів
//   і перелік рядків аркуша з назвами анімацій (рядок 0 — верхній). Лише дані, жодної логіки.
// Хто викликає / від чого залежить: лежить у списку SliceConfig; читають SpriteSheetSlicer (нарізка), SpriteImportRules (Multiple)
//   і E4-T3 (генерація AnimationClip-ів за rows). Заповнює SliceConfigCreator.
// Ключові правила GDD: §Р9 — pivot юнітів знизу по центру (виміряно (0,5; 0,30)), кадри Tiny Swords 192×192, тайли 64 px.
// ============================================================
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    [Serializable]
    public class SliceRow
    {
        /// <summary>Індекс рядка аркуша, 0 = верхній.</summary>
        public int rowIndex;
        /// <summary>Назва анімації для цього рядка (Idle, Run, AttackSide1…); порожньо — статичні кадри.</summary>
        public string animName;
    }

    [Serializable]
    public class SliceEntry
    {
        /// <summary>Шлях до PNG відносно кореня проєкту: Assets/ThirdParty/….png</summary>
        public string path;
        public int cellW = 192;
        public int cellH = 192;
        /// <summary>Pivot у частках клітинки; юніти — ноги (0,5; 0,30), ефекти й тайли — центр.</summary>
        public Vector2 pivot = new Vector2(0.5f, 0.30f);
        /// <summary>Префікс імен спрайтів: {prefix}_{row}_{col}.</summary>
        public string prefix;
        /// <summary>Рядки з анімаціями; порожній список — аркуш статичних тайлів.</summary>
        public List<SliceRow> rows = new List<SliceRow>();
    }
}
