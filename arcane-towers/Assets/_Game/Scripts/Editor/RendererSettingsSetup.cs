// ============================================================
// Клас: RendererSettingsSetup
// Відповідальність: вмикає на Assets/Settings/Renderer2D.asset сортування прозорих об'єктів по осі Y (Transparency Sort Mode = Custom Axis, вісь (0; 1; 0)):
//   спрайт із більшим y вважається дальшим і малюється першим — юніт нижче на екрані перекриває того, хто вище (top-down, pivot знизу). Через SerializedObject,
//   ідемпотентно.
// Хто викликає / від чого залежить: ArenaBootstrapper.BuildArena. Лише Editor. Дозволена правка Settings — вимога тікета E4-T4.
// Ключові правила GDD: §Р9 — Transparency Sort Mode = Custom Axis (0, 1, 0).
// ============================================================
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.Editor
{
    public static class RendererSettingsSetup
    {
        private const string Renderer2DPath = "Assets/Settings/Renderer2D.asset";

        /// <summary>Ставить Custom Axis (0,1,0), якщо ще не стоїть. Повертає true, якщо асет змінено.</summary>
        public static bool EnsureYSorting()
        {
            Object renderer = AssetDatabase.LoadAssetAtPath<Object>(Renderer2DPath);
            if (renderer == null)
            {
                Debug.LogError("RendererSettingsSetup: немає " + Renderer2DPath);
                return false;
            }
            var so = new SerializedObject(renderer);
            SerializedProperty mode = so.FindProperty("m_TransparencySortMode");
            SerializedProperty axis = so.FindProperty("m_TransparencySortAxis");
            if (mode.intValue == (int)TransparencySortMode.CustomAxis && axis.vector3Value == Vector3.up)
            {
                return false;
            }
            mode.intValue = (int)TransparencySortMode.CustomAxis;
            axis.vector3Value = Vector3.up;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(renderer);
            AssetDatabase.SaveAssets();
            return true;
        }
    }
}
