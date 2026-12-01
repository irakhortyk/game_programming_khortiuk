// ============================================================
// Клас: ReviewCapture
// Відповідальність: керує матчем у Play для кадрів UI/UX-рецензії (після E8-T6): старт, бій з обох боків, вибір картки (привид / коло /
//   заборона), остання хвилина, поразка, нічия; аркуш однієї картки (4 стани в руці + «Далі») і вирізання панелі з кадру (Crop).
// Хто викликає / від чого залежить: агент у Play: `unity command script run --file AgentScripts/ReviewCapture.cs --entry ArcaneTowers.AgentScripts.ReviewCapture.<Метод>`.
//   FindAnyObjectByType і рефлексія дозволені (агент-скрипт). У сцену нічого не записує.
// Ключові правила GDD: —
// ============================================================
using System.IO;
using System.Reflection;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.UI;
using ArcaneTowers.Units;
using UnityEditor;
using UnityEngine;

namespace ArcaneTowers.AgentScripts
{
    public static class ReviewCapture
    {
        private const string Units = "Assets/_Game/Data/Units/";
        private const string Cards = "Assets/_Game/Data/Cards/";
        private static readonly string[] CardNames = { "Warrior", "Archer", "Golem", "Drone", "Spearman", "Fireball", "Heal" };
        private const BindingFlags Priv = BindingFlags.NonPublic | BindingFlags.Instance;

        private static ArenaContext Ctx => Object.FindAnyObjectByType<ArenaInstaller>().Context;
        private static GameManager Game => Object.FindAnyObjectByType<GameManager>();

        /// <summary>Меню → «Нормально» → «Грати» (timeScale 1).</summary>
        public static void Play()
        {
            var ui = Object.FindAnyObjectByType<UIManager>();
            ui.StartPanel.LevelButton(1).onClick.Invoke();
            ui.StartPanel.PlayButton.onClick.Invoke();
            Time.timeScale = 1f;
        }

        /// <summary>Військо гравця і ворога на обох дорогах — зустрінуться біля мостів; timeScale 2.</summary>
        public static void Armies()
        {
            ArenaContext ctx = Ctx;
            for (int i = 0; i < CardNames.Length - 2; i++)
            {
                var data = AssetDatabase.LoadAssetAtPath<UnitData>(Units + CardNames[i] + ".asset");
                ctx.Factory.Spawn(data, Team.Player, LaneId.Left, new Vector2(ctx.Config.leftLaneX, -6f + i * 0.8f));
                ctx.Factory.Spawn(data, Team.Player, LaneId.Right, new Vector2(ctx.Config.rightLaneX, -6f + i * 0.8f));
                ctx.Factory.Spawn(data, Team.Enemy, LaneId.Left, new Vector2(ctx.Config.leftLaneX, 6f - i * 0.8f));
                ctx.Factory.Spawn(data, Team.Enemy, LaneId.Right, new Vector2(ctx.Config.rightLaneX, 6f - i * 0.8f));
            }
            Time.timeScale = 2f;
        }

        /// <summary>Енергія гравця = value (для стану карток), без події — оновлення прийде з наступним Tick.</summary>
        public static void Energy(float value)
        {
            EnergyBank bank = Game.Player.Energy;
            typeof(EnergyBank).GetField("_current", Priv).SetValue(bank, value);
        }

        /// <summary>Вибір першої карти потрібного виду і показ привида в точці (x, y); ввід мишею вимкнено, щоб не перебивав.</summary>
        public static void Preview(bool spell, float x, float y)
        {
            var input = Object.FindAnyObjectByType<PlayerInputController>();
            input.enabled = false;
            var hand = Game.Player.Deck.Hand;
            for (int i = 0; i < hand.Count; i++)
            {
                if ((hand[i].kind == CardKind.Spell) == spell)
                {
                    input.SelectCard(i);
                    Object.FindAnyObjectByType<DeployPreview>(FindObjectsInactive.Include).Track(hand[i], new Vector2(x, y));
                    return;
                }
            }
            Debug.LogWarning("ReviewCapture.Preview: no card of that kind in hand");
        }

        /// <summary>Зняти вибір, сховати привид, повернути ввід.</summary>
        public static void Unselect()
        {
            var input = Object.FindAnyObjectByType<PlayerInputController>();
            input.ClearSelection();
            Object.FindAnyObjectByType<DeployPreview>(FindObjectsInactive.Include).Hide();
            input.enabled = true;
        }

        /// <summary>Час матчу → за 0,3 с до останньої хвилини (банер, ×2 енергія).</summary>
        public static void FinalMinute() => SetElapsed(Game.TimeLeft > 60f ? Game.MatchDuration - 60.3f : Game.Elapsed);

        /// <summary>Час матчу → кінець через 0,1 с (без знищених башт — нічия або за HP).</summary>
        public static void TimeUp() => SetElapsed(Game.MatchDuration - 0.1f);

        /// <summary>Руйнування фортеці гравця → ПОРАЗКА.</summary>
        public static void Lose()
        {
            Ctx.GetFortress(Team.Player).TakeDamage(100000f);
            Time.timeScale = 1f;
        }

        /// <summary>Аркуш картки: timeScale 0; слоти руки — доступна / вибрана / бракує половини / бракує майже всього; «Далі» — та сама.</summary>
        public static void CardSheet(int cardIndex)
        {
            Time.timeScale = 0f;
            var card = AssetDatabase.LoadAssetAtPath<CardData>(Cards + CardNames[cardIndex] + ".asset");
            var ui = Object.FindAnyObjectByType<UIManager>();
            var slots = (CardSlotView[])typeof(UIManager).GetField("_slots", Priv).GetValue(ui);
            var next = (CardSlotView)typeof(UIManager).GetField("_next", Priv).GetValue(ui);
            slots[0].Show(card, true, false);
            slots[1].Show(card, true, true);
            slots[2].Show(card, false, false, 0.5f);
            slots[3].Show(card, false, false, 0.15f);
            next.Show(card, true, false);
            Debug.Log("ReviewCapture.CardSheet: " + card.displayName);
        }

        /// <summary>Вирізає з PNG src прямокутник об'єкта objectName (екранні координати Overlay-Canvas) з полем pad → dst.</summary>
        public static void Crop(string src, string dst, string objectName, int pad)
        {
            var rt = GameObject.Find(objectName).GetComponent<RectTransform>();
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes(src));
            int x0 = Mathf.Max(0, (int)corners[0].x - pad), y0 = Mathf.Max(0, (int)corners[0].y - pad);
            int x1 = Mathf.Min(tex.width, (int)corners[2].x + pad), y1 = Mathf.Min(tex.height, (int)corners[2].y + pad);
            var outTex = new Texture2D(x1 - x0, y1 - y0, TextureFormat.RGBA32, false);
            outTex.SetPixels(tex.GetPixels(x0, y0, x1 - x0, y1 - y0));
            outTex.Apply();
            File.WriteAllBytes(dst, outTex.EncodeToPNG());
            Debug.Log($"ReviewCapture.Crop: {objectName} {x1 - x0}x{y1 - y0} → {dst}");
        }

        // Обгортки без параметрів для `script run --entry` (скрипт ефемерний — eval його не бачить).
        public static void Freeze() => Time.timeScale = 0f;
        public static void GhostValid() { Freeze(); Preview(false, -4.5f, -5f); }
        public static void GhostInvalid() { Freeze(); Preview(false, 2f, 5f); }
        public static void SpellRing() { Unselect(); Freeze(); Preview(true, -4.5f, 8f); }
        public static void FireRing() => TrackCard("Fireball", Ctx.GetTower(Team.Enemy, LaneId.Left).Position + new Vector2(0.6f, -0.8f));
        public static void HealRing()
        {
            ITargetable ally = null;
            foreach (ITargetable t in UnitRegistry.All) if (t.Team == Team.Player && t.Kind != TargetKind.Building) { ally = t; break; }
            TrackCard("Heal", ally != null ? ally.Position : Vector2.zero);
        }

        // Підказка для карти з Data/Cards без вибору в руці: ввід вимкнено, час стоїть.
        private static void TrackCard(string cardName, Vector2 point)
        {
            Freeze();
            Object.FindAnyObjectByType<PlayerInputController>().enabled = false;
            var card = AssetDatabase.LoadAssetAtPath<CardData>(Cards + cardName + ".asset");
            var preview = Object.FindAnyObjectByType<DeployPreview>(FindObjectsInactive.Include);
            preview.Track(card, point);
            Debug.Log($"ReviewCapture.TrackCard {cardName}: marked {preview.MarkedTargets}");
        }

        /// <summary>Рецензія v1.2: Гобліни обох команд, Голем і Воїн поруч біля лівого мосту — кадр для порівняння силуетів; timeScale 1.</summary>
        public static void Goblins()
        {
            ArenaContext ctx = Ctx;
            float x = ctx.Config.leftLaneX;
            Spawn(ctx, "Spearman", Team.Player, x, -2.2f);
            Spawn(ctx, "Spearman", Team.Enemy, x, 2.2f);
            Spawn(ctx, "Golem", Team.Player, x, -4f);
            Spawn(ctx, "Warrior", Team.Player, x, -5.5f);
            Spawn(ctx, "Archer", Team.Enemy, x, 4f);
            Spawn(ctx, "Drone", Team.Enemy, x, 5.5f);
            Spawn(ctx, "Drone", Team.Player, x, -7f);
            Time.timeScale = 1f;
        }

        private static void Spawn(ArenaContext ctx, string unit, Team team, float x, float y)
        {
            ctx.Factory.Spawn(AssetDatabase.LoadAssetAtPath<UnitData>(Units + unit + ".asset"), team, LaneId.Left, new Vector2(x, y));
        }

        /// <summary>Збільшений ×4 фрагмент кадру навколо лівого мосту (юніти зблизька) → Screenshots/review-9/zoom-left-lane.png.</summary>
        public static void ZoomLeftLane()
        {
            var tex = new Texture2D(2, 2);
            tex.LoadImage(File.ReadAllBytes("Screenshots/review-9/18-goblins-golem-warrior.png"));
            const int x0 = 660, y0 = 380, w = 240, h = 320, k = 4;   // пікселі кадру 1920×1080, y від низу
            var o = new Texture2D(w * k, h * k, TextureFormat.RGBA32, false);
            for (int y = 0; y < h * k; y++)
            for (int x = 0; x < w * k; x++) o.SetPixel(x, y, tex.GetPixel(x0 + x / k, y0 + y / k));
            o.Apply();
            File.WriteAllBytes("Screenshots/review-9/zoom-left-lane.png", o.EncodeToPNG());
        }

        public static void CropCardsReview7() => CropCardsIn("Screenshots/review-7");
        public static void Card0() => CardSheet(0);
        public static void Card1() => CardSheet(1);
        public static void Card2() => CardSheet(2);
        public static void Card3() => CardSheet(3);
        public static void Card4() => CardSheet(4);
        public static void Card5() => CardSheet(5);
        public static void Card6() => CardSheet(6);
        public static void CropCards() => CropCardsIn("Screenshots/review");
        public static void CropCardsE8T7() => CropCardsIn("Screenshots/e8t7");
        public static void CropCardsE8T9() => CropCardsIn("Screenshots/e8t9");
        public static void CropCardsReview2() => CropCardsIn("Screenshots/review-2");
        public static void CropCardsReview3() => CropCardsIn("Screenshots/review-3");
        public static void CropCardsReview4() => CropCardsIn("Screenshots/review-4");
        private static void CropCardsIn(string dir) { for (int i = 0; i < CardNames.Length; i++) Crop($"{dir}/card-{i}-{CardNames[i]}-full.png", $"{dir}/card-{i}-{CardNames[i]}.png", "RightPanel", 12); }

        private static void SetElapsed(float value)
        {
            typeof(GameManager).GetField("_elapsed", Priv).SetValue(Game, value);
        }
    }
}
