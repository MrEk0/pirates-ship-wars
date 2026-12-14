using PSW.Application;
using PSW.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    // One bounded mesh for particles. The projectile, flash and damage number are reused.
    public sealed class SeaEffects : MaskableGraphic
    {
        [SerializeField] private Image _shot;
        [SerializeField] private Image _flash;
        [SerializeField] private TMP_Text _damage;
        [SerializeField, Range(32, 256)] private int _limit = 128;
        private Particle[] _pool;
        private int _count;
        private float _smokeTimer;
        private float _wakeTimer;
        private int _sequence;
        private BattleSnapshot _state;
        private int _coveredCell = -1;

        private enum Shape { Smoke, Ring, Spray, Wood, Wake }

        private struct Particle
        {
            internal Shape Kind;
            internal Vector2 Origin;
            internal Vector2 Velocity;
            internal float Duration;
            internal float Age;
            internal float Size;
        }

        internal void ResetEffects()
        {
            _pool ??= new Particle[_limit];
            _count = _sequence = 0;
            _smokeTimer = _wakeTimer = 0;
            HideShot();
            SetVerticesDirty();
        }

        internal void HideShot()
        {
            _shot.enabled = _flash.enabled = false;
            _damage.gameObject.SetActive(false);
        }

        private void Emit(Shape kind, Vector2 position, Vector2 speed, float duration, float size)
        {
            if (_count < _pool.Length)
            {
                _pool[_count++] = new Particle
                {
                    Kind = kind, Origin = position, Velocity = speed, Duration = duration, Size = size
                };
                SetVerticesDirty();
            }
        }

        internal void Tick(float dt, ShipView[] ships)
        {
            if (_count != 0)
            {
                for (int i = _count - 1; i >= 0; i--)
                {
                    _pool[i].Age += dt;
                    if (_pool[i].Age >= _pool[i].Duration)
                    {
                        _pool[i] = _pool[--_count];
                    }
                }

                SetVerticesDirty();
            }

            _wakeTimer -= dt;
            _smokeTimer -= dt;
            if (_smokeTimer <= 0)
            {
                _smokeTimer = 0.18f;
                foreach (ShipView ship in ships)
                {
                    if (ship.gameObject.activeSelf && ship.Smoking)
                    {
                        float drift = 12 + Mathf.Sin(++_sequence * 2.4f) * 9;
                        Emit(Shape.Smoke, ship.Position + Vector2.right * 14, new Vector2(drift, 23), 1.3f, 9);
                    }
                }
            }
        }

        internal void Trail(Vector2 center, Vector2 facing)
        {
            if (_wakeTimer > 0)
            {
                return;
            }

            _wakeTimer = 0.04f;
            Vector2 stern = center - facing * 29;
            Vector2 side = Vector2.Perpendicular(facing);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Emit(Shape.Wake, stern + side * (sign * 6), side * (sign * 22) - facing * 13, 1.1f, 6);
            }
        }

        internal void Volley(Vector2 from, Vector2 to, float t)
        {
            _flash.enabled = t < 0.34f;
            _flash.rectTransform.anchoredPosition = from;
            _flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(1, 0.18f, t * 3);
            _shot.enabled = t < 1;
            _shot.rectTransform.anchoredPosition = Vector2.Lerp(from, to, t);
            _shot.rectTransform.localScale = Vector3.one * (1 + Mathf.Sin(t * Mathf.PI) * 0.42f);
        }

        internal void Burst(Vector2 center, bool hit, bool sink)
        {
            Emit(Shape.Ring, center, Vector2.zero, 0.55f, hit ? 34 : 43);
            for (int i = 0; i < 13; i++)
            {
                float a = i * 2.4f;
                Vector2 direction = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                Shape type = !hit ? Shape.Spray : sink && i % 2 == 0 ? Shape.Wood : Shape.Smoke;
                Emit(type, center, direction * (50 + i * 4), 0.42f + i * 0.022f, hit ? 10 : 4);
            }
        }

        internal void Muzzle(Vector2 center)
        {
            for (int i = -2; i <= 2; i++)
            {
                Emit(Shape.Smoke, center, new Vector2(i * 16, 20 + i * 4), 0.48f, 10);
            }
        }

        internal void Impact(Vector2 center, BattleEvent action, float elapsed)
        {
            _shot.enabled = false;
            _flash.enabled = action.Hit && elapsed < 0.24f;
            _flash.rectTransform.anchoredPosition = center;
            _flash.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.65f, 0.5f, elapsed * 4);
            if (elapsed >= 0.66f)
            {
                _damage.gameObject.SetActive(false);
                return;
            }

            if (!_damage.gameObject.activeSelf)
            {
                _damage.text = action.Hit ? "-" + action.Damage : "Промах";
                _damage.gameObject.SetActive(true);
            }
            _damage.color = action.Hit ? BattleUi.Gold : BattleUi.White;
            _damage.alpha = Mathf.Clamp01((0.66f - elapsed) * 6);
            _damage.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(center.x, -551, 551),
                Mathf.Min(343, center.y + (center.y > 260 ? -62 : 16) + elapsed * 55));
        }

        internal void MarkDefenses(BattleSnapshot state, BattleSelection selection)
        {
            _state = state;
            _coveredCell = selection?.Attack?.Cover == true ? selection.Cell : -1;
            SetVerticesDirty();
        }

        private void DrawDefenses(VertexHelper mesh)
        {
            if (_state == null || _state.Finished)
            {
                return;
            }

            for (int i = 0; i < Board.ShipCount; i++)
            {
                ShipSnapshot ship = _state.Ships[i];
                if (ship.IsAlive && ship.IsArmored)
                {
                    Vector2 badge = BattleOcean.Center(ship.Cell) + new Vector2(39, 36);
                    BattleOcean.Shield(mesh, badge, BattleUi.Gold);
                    BattleOcean.Line(mesh, badge - Vector2.right * 7, badge + Vector2.right * 7, 4, BattleUi.Ink);
                    BattleOcean.Line(mesh, badge - Vector2.up * 7, badge + Vector2.up * 7, 4, BattleUi.Ink);
                }
            }

            if (_coveredCell < 0)
            {
                return;
            }

            Board board = _state.Config.Board;
            Vector2 target = BattleOcean.Center(_coveredCell);
            for (int i = 0; i < board.Obstacles.Count; i++)
            {
                int rock = board.Obstacles[i];
                if (board[rock] != PSW.Domain.Terrain.Rock || Board.Distance(rock, _coveredCell) != 1
                    || !CellIntersection.Touches(_state.Active.Cell, _coveredCell, rock))
                {
                    continue;
                }

                Vector2 edge = (BattleOcean.Center(rock) - target).normalized;
                Vector2 tangent = Vector2.Perpendicular(edge) * 32;
                Vector2 middle = target + edge * 53;
                BattleOcean.Line(mesh, middle - tangent, middle + tangent, 7, BattleUi.Mint);
                Vector2 shield = middle + edge * 13;
                BattleOcean.Shield(mesh, shield, BattleUi.Mint);
                BattleOcean.Line(mesh, shield + new Vector2(-7, 3), shield + Vector2.down * 4, 4, BattleUi.Ink);
                BattleOcean.Line(mesh, shield + new Vector2(7, 3), shield + Vector2.down * 4, 4, BattleUi.Ink);
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            DrawDefenses(mesh);
            for (int i = 0; i < _count; i++)
            {
                Particle p = _pool[i];
                float t = p.Age / p.Duration;
                Vector2 pos = p.Origin + p.Velocity * (p.Age * (1 - 0.4f * t));
                Color tint = new Color(0.87f, 1, 1, (1 - t) * 0.91f);
                switch (p.Kind)
                {
                    case Shape.Smoke:
                        float radius = p.Size * (0.52f + t);
                        BattleOcean.Ring(mesh, pos, radius / 2, radius,
                            new Color(0.14f + t * 0.4f, 0.18f + t * 0.4f, 0.23f + t * 0.4f, 0.72f * (1 - t)), 9);
                        break;
                    case Shape.Ring:
                        BattleOcean.Ring(mesh, pos, 8 + p.Size * t, 5 - 4 * t, tint);
                        break;
                    case Shape.Wood:
                        Color wood = BattleUi.Rgb(0x935A2B);
                        wood.a = 1 - t;
                        BattleOcean.Line(mesh, pos, pos + Vector2.Perpendicular(p.Velocity) * 0.14f, 6, wood);
                        break;
                    default:
                        float width = p.Size * (1 - t * 0.8f);
                        BattleOcean.Line(mesh, pos, pos + p.Velocity.normalized * 8, width, tint);
                        break;
                }
            }
        }
    }
}
