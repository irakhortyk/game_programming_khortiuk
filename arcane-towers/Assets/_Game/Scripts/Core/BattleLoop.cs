// ============================================================
// Клас: BattleLoop
// Відповідальність: головний цикл бою — єдиний MonoBehaviour з Update; кожного кадру викликає Tick(dt) у всіх зареєстрованих ITickable
//   у порядку реєстрації. Якщо заданий GameManager, Update крокує лише в стані Playing. Видалення під час Step безпечне: зняті потрапляють у буфер і прибираються після циклу.
// Хто викликає / від чого залежить: Unity викликає Update; тести й headless-симуляція викликають Step(dt) напряму. ArenaBootstrapper ставить на Systems.
// Ключові правила GDD: §Р3 — Time.deltaTime лише тут; детермінований порядок.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Match;
using UnityEngine;

namespace ArcaneTowers.Core
{
    public class BattleLoop : MonoBehaviour
    {
        private readonly List<ITickable> _tickables = new List<ITickable>();
        private readonly List<ITickable> _toRemove = new List<ITickable>();   // зняті всередині Step
        private bool _stepping;
        private GameManager _gameManager;   // null у тестах і до ArenaInstaller.Start

        /// <summary>Кількість зареєстрованих (для тестів і налагодження).</summary>
        public int Count => _tickables.Count;

        /// <summary>Після цього Update крокує лише при GameManager.State == Playing (Ready — до старту, Ended — після).</summary>
        public void SetGameManager(GameManager gameManager)
        {
            _gameManager = gameManager;
        }

        /// <summary>Додає в цикл. null і повторна реєстрація ігноруються.</summary>
        public void Register(ITickable tickable)
        {
            if (tickable == null || _tickables.Contains(tickable))
            {
                return;
            }
            _tickables.Add(tickable);
        }

        /// <summary>Знімає з циклу. Під час Step — відкладено, після завершення кроку; інакше одразу.</summary>
        public void Unregister(ITickable tickable)
        {
            if (!_stepping)
            {
                _tickables.Remove(tickable);
                return;
            }
            if (!_toRemove.Contains(tickable))
            {
                _toRemove.Add(tickable);
            }
        }

        // Єдиний Update у грі (дозволений виняток CLAUDE.md): Time.deltaTime читається лише тут.
        private void Update()
        {
            if (_gameManager != null && _gameManager.State != MatchState.Playing)
            {
                return;
            }
            Step(Time.deltaTime);
        }

        /// <summary>Один крок усіх систем у порядку реєстрації. Публічний — для тестів і симуляції без Unity-кадрів.</summary>
        public void Step(float dt)
        {
            _stepping = true;
            for (int i = 0; i < _tickables.Count; i++)
            {
                ITickable t = _tickables[i];
                if (_toRemove.Contains(t))
                {
                    continue;   // знятий раніше в цьому ж кроці
                }
                t.Tick(dt);
            }
            _stepping = false;
            for (int i = 0; i < _toRemove.Count; i++)
            {
                _tickables.Remove(_toRemove[i]);
            }
            _toRemove.Clear();
        }
    }
}
