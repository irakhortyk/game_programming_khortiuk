// ============================================================
// Клас: EdgeCaseTests
// Відповідальність: граничні випадки правил на TestArena (E6-T3): енергія 9,9 + 0,5 → 10, а не 10,4; карта рівно за всю енергію грається;
//   обидві фортеці в одному тіку → Draw; фортеця на 239,99 с → перемога, а не підрахунок за часом; юніт перевибирає ціль, коли її вбило заклинання;
//   Голем після знищення башти йде до фортеці; після «Restart» (новий Build + StartMatch) у UnitRegistry лише 6 живих споруд; Heal не воскрешає мертвих.
// Хто викликає / від чого залежить: Unity Test Runner (EditMode); TestArena, TestData, GameManager, CardPlayService, SpellCaster, Unit.
//   Юніти тікаються напряму (не через BattleLoop), щоб башти не втручались у сценарій.
// Ключові правила GDD: §2 (кінець матчу, 240 с), §4 (енергія max 10), §7 (ціль → наступна; дорога → башта → фортеця), §Р6 (Лікування лише живим).
// ============================================================
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Tests.Fakes;
using ArcaneTowers.Units;
using NUnit.Framework;
using UnityEngine;

namespace ArcaneTowers.Tests
{
    public class EdgeCaseTests
    {
        private const float Eps = 1e-4f;
        private static readonly Vector2 InLeftZone = new Vector2(-TestArena.LaneX, -8f);
        private static readonly Vector2 Clearing = new Vector2(0f, -4f);   // далеко від споруд (як у SpellTests)

        private TestArena _arena;
        private MatchRulesData _rules;
        private GameManager _gm;

        [SetUp]
        public void SetUp()
        {
            _arena = TestArena.Build();
        }

        [TearDown]
        public void TearDown()
        {
            if (_rules != null)
            {
                Object.DestroyImmediate(_rules);
                _rules = null;
            }
            _arena.Destroy();
        }

        private void StartMatch(float energyStart)
        {
            if (_rules != null)
            {
                Object.DestroyImmediate(_rules);
            }
            _rules = TestData.MakeRules(energyStart);
            _gm = _arena.Root.AddComponent<GameManager>();
            _gm.Init(_rules, _arena.Context, _arena.Loop, _arena.Deck, _arena.Deck, 1);
            _gm.StartMatch();
        }

        private Unit Warrior(Team team, Vector2 pos) => _arena.SpawnUnit(_arena.WarriorData, team, LaneId.Left, pos);

        private static int FindSlot(PlayerSide side, CardKind kind)
        {
            for (int i = 0; i < Deck.HandSize; i++)
            {
                if (side.Deck.Hand[i].kind == kind)
                {
                    return i;
                }
            }
            Assert.Fail("у руці немає карти типу " + kind);
            return -1;
        }

        [Test]
        public void Energy_9_9_Plus0_5_Is10_Not10_4()
        {
            var bank = new EnergyBank(9.9f, 10f, 0.5f, 1f, 180f);
            bank.Tick(1f, 0f);                                                        // +0,5 → було б 10,4
            Assert.AreEqual(10f, bank.Current, Eps);
            Assert.AreEqual(0.4f, bank.Wasted, Eps, "надлишок згорів, а не накопичився");
            bank.Tick(1f, 1f);
            Assert.AreEqual(10f, bank.Current, Eps, "на стелі лишається 10");
        }

        [Test]
        public void Card_CostingExactlyAllEnergy_IsPlayed()
        {
            StartMatch(3f);                                                           // Воїн коштує 3
            int slot = FindSlot(_gm.Player, CardKind.Troop);
            PlayResult result = new CardPlayService(_arena.Context, _gm).TryPlay(_gm.Player, slot, InLeftZone);
            Assert.AreEqual(PlayResult.Ok, result);
            Assert.AreEqual(0f, _gm.Player.Energy.Current, Eps);
            Assert.AreEqual(7, UnitRegistry.All.Count, "6 споруд + Воїн");
        }

        [Test]
        public void BothFortressesDie_SameTick_Draw()
        {
            StartMatch(5f);
            MatchOutcome received = MatchOutcome.None;
            GameEvents.MatchEnded += o => received = o;
            _arena.EnemyTowers[0].TakeDamage(99999f);                                 // за баштами гравець вів би 1:0 — фортеці важливіші
            _arena.PlayerFortress.TakeDamage(99999f);
            _arena.EnemyFortress.TakeDamage(99999f);
            _gm.Tick(0.05f);
            Assert.AreEqual(MatchOutcome.Draw, _gm.Outcome);
            Assert.AreEqual(MatchOutcome.Draw, received);
            Assert.AreEqual(MatchState.Ended, _gm.State);
        }

        [Test]
        public void FortressKilledAt239_99_PlayerWin_NotTimeCount()
        {
            StartMatch(5f);
            _arena.PlayerTowers[0].TakeDamage(99999f);                                // за часом вигравав би ворог (башти 0:1)
            _gm.TimeLeft = 0.01f;                                                     // 239,99 с
            _arena.EnemyFortress.TakeDamage(99999f);
            _gm.Tick(0.05f);                                                          // цей самий крок перетинає 240 с
            Assert.AreEqual(MatchOutcome.PlayerWin, _gm.Outcome, "фортеця важливіша за підрахунок башт");
            Assert.AreEqual(MatchState.Ended, _gm.State);
        }

        [Test]
        public void TargetKilledBySpell_UnitRetargets()
        {
            Unit attacker = Warrior(Team.Player, Clearing);
            Unit near = Warrior(Team.Enemy, Clearing + new Vector2(0f, 0.8f));        // у радіусі атаки 0,8
            Unit far = Warrior(Team.Enemy, Clearing + new Vector2(0f, 3f));          // в огляді 5,5, поза атакою
            near.TakeDamage(600f);                                                    // 300 HP — куля (350) доб'є
            attacker.Tick(0.1f);
            Assert.AreSame(near, attacker.Combat.CurrentTarget);
            Assert.AreEqual(UnitState.Attacking, attacker.State);
            _arena.Context.Spells.Cast(_arena.FireballData, Team.Player, near.Position);
            _arena.Context.Spells.Tick(0.6f);
            Assert.IsFalse(near.IsAlive);
            Assert.IsTrue(far.IsAlive, "далекий пережив кулю (900 − 350)");
            attacker.Tick(0.1f);                                                      // ціль мертва → відпустити → знайти нову
            Assert.AreSame(far, attacker.Combat.CurrentTarget);
            Assert.AreEqual(UnitState.Moving, attacker.State, "нова ціль поза радіусом атаки → іде до неї");
            float yBefore = attacker.Position.y;
            attacker.Tick(0.1f);
            Assert.Greater(attacker.Position.y, yBefore, "рухається до нової цілі");
        }

        [Test]
        public void Golem_AfterTowerDestroyed_GoesToFortress()
        {
            UnitData golemData = TestData.MakeWarriorData();
            golemData.targets = TargetMask.Building;                                  // як Голем: лише споруди
            Unit golem = _arena.SpawnUnit(golemData, Team.Player, LaneId.Left, new Vector2(-TestArena.LaneX, 5f));
            golem.Tick(0.1f);
            Assert.AreSame(_arena.EnemyTowers[0], golem.Combat.CurrentTarget, "спершу башта своєї дороги");
            _arena.EnemyTowers[0].TakeDamage(99999f);
            for (int i = 0; i < 150; i++)                                            // 15 с × 1 тайл/с: ~9 тайлів до фортеці
            {
                golem.Tick(0.1f);
            }
            Assert.AreSame(_arena.EnemyFortress, golem.Combat.CurrentTarget);
            Assert.AreEqual(UnitState.Attacking, golem.State);
            Assert.Less(_arena.EnemyFortress.Health.Current, 3000f, "уже б'є фортецю");
            Object.DestroyImmediate(golemData);
        }

        [Test]
        public void Restart_RegistryHasOnlySixStructures_AfterStartMatch()
        {
            StartMatch(10f);
            new CardPlayService(_arena.Context, _gm).TryPlay(_gm.Player, FindSlot(_gm.Player, CardKind.Troop), InLeftZone);
            Warrior(Team.Enemy, Clearing).TakeDamage(99999f);                         // мертвий теж не має пережити Restart
            Assert.AreEqual(7, UnitRegistry.All.Count, "6 споруд + живий Воїн");
            // Restart = перезавантаження сцени: ArenaInstaller.Start робить UnitRegistry.Clear + Init споруд — те саме робить TestArena.Build.
            _arena.Destroy();
            _arena = TestArena.Build();
            StartMatch(5f);
            Assert.AreEqual(6, UnitRegistry.All.Count);
            foreach (ITargetable t in UnitRegistry.All)
            {
                Assert.AreEqual(TargetKind.Building, t.Kind);
                Assert.IsTrue(t.IsAlive);
            }
            Assert.AreEqual(5f, _gm.Player.Energy.Current, Eps);
            Assert.AreEqual(240f, _gm.TimeLeft, Eps);
        }

        [Test]
        public void Heal_DoesNotResurrectDeadUnit()
        {
            Unit dead = Warrior(Team.Player, Clearing);
            dead.TakeDamage(99999f);
            Assert.IsFalse(dead.IsAlive);
            int hits = -1;
            GameEvents.SpellResolved += (s, t, p, h) => hits = h;
            SpellData heal = TestData.MakeHeal();
            _arena.Context.Spells.Cast(heal, Team.Player, Clearing);                  // миттєве, радіус 3
            dead.Heal(350f);                                                          // і напряму
            Assert.AreEqual(0, hits, "мертвий не ціль для лікування");
            Assert.AreEqual(0f, dead.Health.Current, Eps);
            Assert.IsFalse(dead.IsAlive);
            Assert.AreEqual(UnitState.Dead, dead.State);
            Assert.AreEqual(6, UnitRegistry.All.Count, "мертвий не повертається в реєстр");
            Object.DestroyImmediate(heal);
        }
    }
}
