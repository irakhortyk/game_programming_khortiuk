// ============================================================
// Клас: BuildArena
// Відповідальність: точка входу для агента — запускає ArenaBootstrapper.BuildArena() без меню.
// Хто викликає / від чого залежить: `unity command script run --file AgentScripts/BuildArena.cs --entry ArcaneTowers.AgentScripts.BuildArena.Run`.
// Ключові правила GDD: —
// ============================================================
using ArcaneTowers.Editor;

namespace ArcaneTowers.AgentScripts
{
    public static class BuildArena
    {
        /// <summary>Генерує або перезаписує Assets/_Game/Scenes/Arena.unity.</summary>
        public static void Run()
        {
            ArenaBootstrapper.BuildArena();
        }
    }
}
