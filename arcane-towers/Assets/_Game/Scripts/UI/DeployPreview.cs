// ============================================================
// Клас: DeployPreview
// Відповідальність: підказка розміщення під курсором (E8-T4, E8-T7), поки вибрано карту: військо — напівпрозорі «привиди» юнітів (перший кадр Idle
//   з префаба гравця, × spawnCount, ті самі зсуви, що UnitFactory.SpreadOffset) зі світлим контуром (4 зсунуті копії-силуети); заклинання — легка
//   заливка радіуса SpellData.radius, чітке кільце-межа і маркери під цілями, яких воно зачепить (той самий SpellArea, що й SpellCaster);
//   поза дозволеною зоною — привид і контур червоні + хрестик. Перевірка зони — ті самі чисті DeployRules, що й у CardPlayService. Лише вигляд.
// Хто викликає / від чого залежить: FeelBuilder (Editor) → Setup / SetupSpell; PlayerInputController.Update → Track(card, point) / Hide().
//   CardData, UnitData.visualPrefabPlayer, DeployRules, SpellArea, UnitRegistry (лише читання), ArenaConfig, FeelSettings.
// Ключові правила GDD: §Р4 — зони розміщення; §5 — заклинання будь-де на арені; вогонь б'є ворогів і споруди, лікування — лише своїх юнітів.
// ============================================================
using System.Collections.Generic;
using ArcaneTowers.Cards;
using ArcaneTowers.Core;
using ArcaneTowers.Match;
using ArcaneTowers.Units;
using ArcaneTowers.Vfx;
using UnityEngine;

namespace ArcaneTowers.UI
{
    public class DeployPreview : MonoBehaviour
    {
        public const int OutlineCopies = 4;                  // контур = силует, зсунутий угору / вниз / ліворуч / праворуч
        private const float MarkerWidth = 2.6f;              // ширина маркера цілі в радіусах цілі; висота — половина (еліпс, як кільце юніта)

        [SerializeField] private ArenaConfig _config;
        [SerializeField] private SpriteRenderer[] _ghosts;   // скільки юнітів може дати одна карта (з запасом)
        [SerializeField] private SpriteRenderer[] _outlines; // OutlineCopies на кожного привида (матеріал-силует)
        [SerializeField] private SpriteRenderer _ring;       // межа радіуса заклинання (спрайт = 1 одиниця в діаметрі)
        [SerializeField] private SpriteRenderer _fill;       // заливка радіуса (диск)
        [SerializeField] private SpriteRenderer _cross;      // «сюди не можна»
        [SerializeField] private SpriteRenderer[] _markers;  // кільця під цілями заклинання
        [SerializeField] private FeelSettings _feel;

        private CardData _shown;
        private Color[] _baseColors = new Color[0];   // tint привидів з префаба (Голем сірий тощо)
        private Color _spellColor;

        /// <summary>Чи підказка зараз видима (тести, eval).</summary>
        public bool Visible => gameObject.activeSelf;
        /// <summary>Чи остання показана точка дозволена.</summary>
        public bool Valid { get; private set; }
        /// <summary>Скільки цілей підсвічено зараз (тести, eval).</summary>
        public int MarkedTargets { get; private set; }

        public void Setup(ArenaConfig config, SpriteRenderer[] ghosts, SpriteRenderer[] outlines, SpriteRenderer cross, FeelSettings feel)
        {
            _config = config;
            _ghosts = ghosts;
            _outlines = outlines;
            _cross = cross;
            _feel = feel;
            gameObject.SetActive(false);
        }

        /// <summary>E8-T7: кільце-межа, заливка й маркери цілей заклинання.</summary>
        public void SetupSpell(SpriteRenderer ring, SpriteRenderer fill, SpriteRenderer[] markers)
        {
            _ring = ring;
            _fill = fill;
            _markers = markers;
        }

        /// <summary>Показати підказку для card у світовій точці point.</summary>
        public void Track(CardData card, Vector2 point)
        {
            gameObject.SetActive(true);
            bool troop = card.kind == CardKind.Troop;
            Valid = troop ? DeployRules.TryGetDeployLane(_config, Team.Player, point, out _) : DeployRules.IsInsideArena(_config, point);
            if (card != _shown)
            {
                _shown = card;
                Dress(card, troop);
            }
            for (int i = 0; i < _ghosts.Length; i++)
            {
                if (!_ghosts[i].enabled) continue;
                _ghosts[i].transform.position = point + UnitFactory.SpreadOffset(i, card.spawnCount, card.spawnSpread);
                Color g = Valid ? _baseColors[i] : _feel.invalidColor;
                g.a = _feel.ghostAlpha;
                _ghosts[i].color = g;
                Color o = Valid ? _feel.ghostOutlineColor : _feel.invalidColor;
                for (int k = 0; k < OutlineCopies; k++) _outlines[i * OutlineCopies + k].color = o;
            }
            Color c = Valid ? _spellColor : _feel.invalidColor;
            _ring.transform.position = point;
            _ring.color = new Color(c.r, c.g, c.b, _feel.spellRingAlpha);
            _fill.transform.position = point;
            _fill.color = new Color(c.r, c.g, c.b, _feel.spellFillAlpha);
            _cross.enabled = !Valid;
            _cross.transform.position = point;
            MarkTargets(troop || !Valid ? null : card.spell, point);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        // Маркери під тими, кого зачепить заклинання в точці point (той самий відбір, що SpellCaster); пульс альфи — unscaled.
        private void MarkTargets(SpellData spell, Vector2 point)
        {
            List<ITargetable> targets = null;
            if (spell != null)
            {
                bool damage = spell.effect == SpellEffect.Damage;
                targets = SpellArea.CollectInRadius(point, spell.radius, damage ? Team.Enemy : Team.Player, damage, UnitRegistry.All);
            }
            MarkedTargets = targets == null ? 0 : Mathf.Min(targets.Count, _markers.Length);
            float a = Mathf.Lerp(_feel.markerAlphaMin, 1f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * _feel.markerPulseSpeed));
            for (int i = 0; i < _markers.Length; i++)
            {
                bool on = i < MarkedTargets;
                _markers[i].enabled = on;
                if (!on) continue;
                ITargetable t = targets[i];
                _markers[i].transform.position = t.Position;
                float w = t.Radius * MarkerWidth;
                _markers[i].transform.localScale = new Vector3(w, w * 0.5f, 1f);
                _markers[i].color = new Color(_spellColor.r, _spellColor.g, _spellColor.b, a);
            }
        }

        // Новий вибір карти: спрайт і масштаб привидів з префаба гравця (і їхніх контурів), або коло потрібного радіуса для заклинання.
        private void Dress(CardData card, bool troop)
        {
            SpriteRenderer body = troop && card.unit.visualPrefabPlayer != null ? card.unit.visualPrefabPlayer.GetComponentInChildren<SpriteRenderer>() : null;
            _baseColors = new Color[_ghosts.Length];
            for (int i = 0; i < _ghosts.Length; i++)
            {
                bool on = troop && i < card.spawnCount && body != null;
                _ghosts[i].enabled = on;
                for (int k = 0; k < OutlineCopies; k++) _outlines[i * OutlineCopies + k].enabled = on;
                if (!on) continue;
                _ghosts[i].sprite = body.sprite;
                _ghosts[i].transform.localScale = body.transform.localScale;
                _baseColors[i] = body.color;
                DressOutline(i, body);
            }
            _ring.enabled = !troop;
            _fill.enabled = !troop;
            if (!troop)
            {
                float d = card.spell.radius * 2f;                       // спрайти кола й диска — 1 одиниця в діаметрі
                _ring.transform.localScale = new Vector3(d, d, 1f);
                _fill.transform.localScale = new Vector3(d, d, 1f);
                _spellColor = card.spell.effect == SpellEffect.Heal ? GamePalette.Heal : GamePalette.Damage;   // вогонь — червоно-помаранчевий: на траві видно краще за золото
            }
        }

        // Контур: копії-силуети (діти привида) зсунуті на ghostOutlineWidth тайла в 4 боки; зсув ділиться на масштаб привида.
        private void DressOutline(int ghost, SpriteRenderer body)
        {
            Vector3 s = body.transform.localScale;
            float w = _feel.ghostOutlineWidth;
            Vector2[] dirs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right };
            for (int k = 0; k < OutlineCopies; k++)
            {
                SpriteRenderer o = _outlines[ghost * OutlineCopies + k];
                o.sprite = body.sprite;
                o.flipX = body.flipX;
                o.transform.localPosition = new Vector3(dirs[k].x * w / Mathf.Abs(s.x), dirs[k].y * w / Mathf.Abs(s.y), 0f);
            }
        }
    }
}
