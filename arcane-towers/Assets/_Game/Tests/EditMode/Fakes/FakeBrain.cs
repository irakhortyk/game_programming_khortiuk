// ============================================================
// Клас: FakeBrain
// Відповідальність: тестовий IAIBrain, що завжди повертає задану дію і рахує виклики Decide — перевіряти AIController без справжньої логіки.
// Хто викликає / від чого залежить: AIControllerTests. Лише тестова збірка.
// Ключові правила GDD: —
// ============================================================
using ArcaneTowers.AI;

namespace ArcaneTowers.Tests.Fakes
{
    public class FakeBrain : IAIBrain
    {
        public AIAction Next;
        public int Calls { get; private set; }

        public FakeBrain(AIAction next)
        {
            Next = next;
        }

        public AIAction Decide(AIContext ctx)
        {
            Calls++;
            return Next;
        }
    }
}
