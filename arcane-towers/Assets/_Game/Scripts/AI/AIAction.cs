// ============================================================
// Клас: AIAction
// Відповідальність: рішення «мозку» ШІ за один крок: чекати або зіграти карту зі слота handIndex у точці point; score і reason — для логів і тестів.
// Хто викликає / від чого залежить: IAIBrain.Decide повертає; AIController виконує через CardPlayService.TryPlay.
// Ключові правила GDD: §8 — базовий ШІ вибирає карту, дорогу й створює військо або застосовує заклинання.
// ============================================================
using UnityEngine;

namespace ArcaneTowers.AI
{
    public struct AIAction
    {
        public bool wait;
        public int handIndex;
        public Vector2 point;
        public float score;
        public string reason;

        public static AIAction Wait(string reason)
        {
            return new AIAction { wait = true, handIndex = -1, reason = reason };
        }

        public static AIAction Play(int handIndex, Vector2 point, float score, string reason)
        {
            return new AIAction { wait = false, handIndex = handIndex, point = point, score = score, reason = reason };
        }
    }
}
