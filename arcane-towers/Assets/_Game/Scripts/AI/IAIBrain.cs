// ============================================================
// Клас: IAIBrain
// Відповідальність: інтерфейс «мозку» ШІ: зі знімка ситуації (AIContext) повертає одне рішення (AIAction). Реалізації: RandomBrain (E3-T1), ScoreBrain (E3-T3).
// Хто викликає / від чого залежить: AIController раз на thinkInterval. Мозок не торкається сцени — лише читає AIContext.
// Ключові правила GDD: §8 — базовий і покращений ШІ.
// ============================================================
namespace ArcaneTowers.AI
{
    public interface IAIBrain
    {
        AIAction Decide(AIContext ctx);
    }
}
