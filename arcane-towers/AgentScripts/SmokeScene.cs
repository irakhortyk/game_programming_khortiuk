// ============================================================
// Клас: SmokeScene
// Відповідальність: одноразовий скрипт E0-T5 — створює сцену Smoke.unity з камерою, об'єктом SmokeProbe і квадратним спрайтом.
// Хто викликає / від чого залежить: агент через `unity command script run --file AgentScripts/SmokeScene.cs --entry ArcaneTowers.AgentScripts.SmokeScene.Run`.
// Ключові правила GDD: —
// ============================================================
using ArcaneTowers.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArcaneTowers.AgentScripts
{
    public static class SmokeScene
    {
        private const string ScenePath = "Assets/_Game/Scenes/Smoke.unity";
        // Вбудований квадрат пакета 2D Sprite — той самий, що дає меню GameObject → 2D Object → Sprites → Square.
        private const string SquarePath = "Packages/com.unity.2d.sprite/Editor/ObjectMenuCreation/DefaultAssets/Textures/v2/Square.png";

        /// <summary>Створює і зберігає сцену Smoke.unity.</summary>
        public static void Run()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            var probe = new GameObject("SmokeProbe");
            probe.AddComponent<SmokeProbe>();
            var renderer = probe.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
            renderer.color = new Color(0.95f, 0.80f, 0.20f);
            probe.transform.localScale = Vector3.one * 3f;

            bool saved = EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("SmokeScene: saved=" + saved + " sprite=" + (renderer.sprite != null) + " path=" + ScenePath);
        }
    }
}
