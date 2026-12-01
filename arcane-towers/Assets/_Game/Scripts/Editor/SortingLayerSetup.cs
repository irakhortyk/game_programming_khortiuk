// ============================================================
// Клас: SortingLayerSetup
// Відповідальність: гарантує, що в проєкті є Sorting Layers Ground, Decor, Buildings, Units, Air, Vfx, WorldUI (у цьому порядку знизу вгору).
// Хто викликає / від чого залежить: ArenaBootstrapper перед побудовою сцени. Назви бере з SortingLayerNames. Править ProjectSettings/TagManager.asset через SerializedObject. Лише Editor.
// Ключові правила GDD: — (порядок шарів задано тікетом E1-T4).
// ============================================================
using ArcaneTowers.Core;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class SortingLayerSetup
    {
        private const string TagManagerPath = "ProjectSettings/TagManager.asset";
        private static readonly string[] Required =
        {
            SortingLayerNames.Ground, SortingLayerNames.Decor, SortingLayerNames.Buildings, SortingLayerNames.Units,
            SortingLayerNames.Air, SortingLayerNames.Vfx, SortingLayerNames.WorldUI
        };

        /// <summary>Додає відсутні шари в кінець списку; наявні не чіпає (ідемпотентно). Повертає кількість доданих.</summary>
        public static int EnsureLayers()
        {
            Object tagManager = AssetDatabase.LoadAllAssetsAtPath(TagManagerPath)[0];
            var so = new SerializedObject(tagManager);
            SerializedProperty layers = so.FindProperty("m_SortingLayers");
            int added = 0;
            for (int i = 0; i < Required.Length; i++)
            {
                if (Contains(layers, Required[i]))
                {
                    continue;
                }
                int index = layers.arraySize;
                layers.InsertArrayElementAtIndex(index);              // копія попереднього елемента; перезаписуємо name і uniqueID
                SerializedProperty element = layers.GetArrayElementAtIndex(index);
                element.FindPropertyRelative("name").stringValue = Required[i];
                element.FindPropertyRelative("uniqueID").intValue = StableId(Required[i]);
                added++;
            }
            so.ApplyModifiedProperties();
            return added;
        }

        private static bool Contains(SerializedProperty layers, string name)
        {
            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name)
                {
                    return true;
                }
            }
            return false;
        }

        // Стабільний додатний ненульовий id з назви: повторна генерація на чистому проєкті дає той самий TagManager.
        private static int StableId(string name)
        {
            int hash = 17;
            for (int i = 0; i < name.Length; i++)
            {
                hash = unchecked(hash * 31 + name[i]);
            }
            return (hash & 0x7FFFFFFF) | 1;
        }
    }
}
