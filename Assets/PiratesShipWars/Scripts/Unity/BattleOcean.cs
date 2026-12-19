using System;
using PSW.Application;
using PSW.Domain;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PSW.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class BattleOcean : MaskableGraphic, IPointerClickHandler
    {
        internal const int Step = 106;
        private static readonly Color _water = BattleUi.Rgb(0x198DA3);
        private static readonly Color _deep = BattleUi.Rgb(0x0C587A);
        private static readonly Color _foam = new Color(0.7f, 1, 1, 0.14f);

        private ShipView[] _ships = Array.Empty<ShipView>();
        [SerializeField] private SeaEffects _effects;
        private Material _surface;
        private float _time;
        private bool _playing;
        private BattleSnapshot _state;
        internal ShipView[] Ships => _ships;
        internal SeaEffects Effects => _effects;
        internal BattleSnapshot Presented => _state;
        internal int SelectedCell => _selection?.Cell ?? -1;
        private BattleSelection _selection;
        private bool _inspectOnly;
        private int _inspected;
        private Action<int> _select;

        internal void Bind(Action<int> select)
        {
            _select = select;
            _surface = new Material(material);
            material = _surface;
        }

        protected override void OnDestroy()
        {
            if (_surface != null)
            {
                Destroy(_surface);
            }

            base.OnDestroy();
        }

        internal void ResetMap(BattleSnapshot initial, ShipView[] prefabs)
        {
            _effects.ResetEffects();
            ShipFactory.Despawn(_ships);
            _ships = ShipFactory.Spawn(transform, prefabs, initial);
            _effects.transform.SetAsLastSibling();
        }

        internal void Tick(float dt)
        {
            _time += dt;
            _surface.SetFloat("_SeaTime", _time);
            foreach (ShipView ship in _ships)
            {
                if (ship.gameObject.activeSelf)
                {
                    ship.Float(_time);
                }
            }

            _effects.Tick(dt, _ships);
        }

        internal void BeginAction()
        {
            _playing = true;
            _effects.MarkDefenses(null, null);
            _selection = null;
            SetVerticesDirty();
        }

        internal void Display(BattleSnapshot state, BattleSelection selection, bool inspectOnly, int inspected)
        {
            _playing = false;
            _effects.HideShot();
            _effects.MarkDefenses(state, selection);
            foreach (ShipSnapshot ship in state.Ships)
            {
                _ships[ship.Id].Display(ship);
                _ships[ship.Id].Float(_time);
            }

            _state = state;
            _selection = selection;
            _inspectOnly = inspectOnly;
            _inspected = inspected;
            SetVerticesDirty();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left
                || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position,
                    eventData.pressEventCamera, out Vector2 position))
            {
                return;
            }

            int chosen = CellAt(position);
            if (Board.Contains(chosen))
            {
                _select?.Invoke(chosen);
            }
        }

        internal int CellAt(Vector2 position)
        {
            Vector2 grid = (position - rectTransform.rect.min) / Step;
            return Board.Cell(Mathf.FloorToInt(grid.x), Mathf.FloorToInt(grid.y));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            mesh.AddVert(rect.min, _deep, new Vector2(1, 0));
            mesh.AddVert(new Vector2(rect.xMin, rect.yMax), _water, new Vector2(1, 7));
            mesh.AddVert(rect.max, _water, new Vector2(13, 7));
            mesh.AddVert(new Vector2(rect.xMax, rect.yMin), _deep, new Vector2(13, 0));
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
            for (int cell = 0; cell < Board.Size; cell++)
            {
                Vector2 center = Center(cell);
                if (_state == null)
                {
                    continue;
                }

                if (_state.Config.Board[cell] != PSW.Domain.Terrain.Water)
                {
                    Ring(mesh, center + new Vector2(2, -4), 25, 50, new Color(0, 0.15f, 0.25f, 0.3f));
                    Shore(mesh, center, cell, _state.Config.Board[cell] == PSW.Domain.Terrain.Island);
                }

                if (!_playing && !_inspectOnly && _state.Moves.Cost(cell) > 0)
                {
                    bool canAttack = CombatRules.CanAttackAfterMove(_state, cell);
                    Fill(mesh, center, 50, new Color(0.26f, 0.84f, 1, 0.41f));
                    if (canAttack)
                    {
                        Frame(mesh, center, 48, 4, BattleUi.Mint);
                    }

                    Ring(mesh, center, canAttack ? 11 : 3.5f, canAttack ? 4 : 7, BattleUi.White);
                }
            }

            if (_state == null || _state.Finished || _playing)
            {
                return;
            }

            for (int i = 1; i < Board.Width; i++)
            {
                Vector2 start = rect.min + Vector2.right * (i * Step);
                Line(mesh, start, start + Vector2.up * rect.height, 1.5f, _foam);
            }

            for (int i = 1; i < Board.Height; i++)
            {
                Vector2 start = rect.min + Vector2.up * (i * Step);
                Line(mesh, start, start + Vector2.right * rect.width, 1.5f, _foam);
            }

            Vector2 active = Center(_state.Active.Cell);
            Ring(mesh, active, 47, 5, BattleUi.Gold);
            Line(mesh, active + new Vector2(-10, -37), active + new Vector2(0, -46), 6, BattleUi.Gold);
            Line(mesh, active + new Vector2(10, -37), active + new Vector2(0, -46), 6, BattleUi.Gold);
            foreach (ShipSnapshot ship in _state.Ships)
            {
                if (_inspectOnly && ship.Id == _inspected)
                {
                    Frame(mesh, Center(ship.Cell), 49, 4, BattleUi.White);
                }
                else if (!_inspectOnly && CombatRules.Preview(_state, ship.Id).CanAttack)
                {
                    Frame(mesh, Center(ship.Cell), 49, 5, BattleUi.Red);
                }
            }

            if (_selection == null)
            {
                return;
            }

            Vector2 target = Center(_selection.Cell);
            Frame(mesh, target, 49, 4, BattleUi.Gold);
            Vector2 previous = active;
            foreach (int cell in _selection.Path)
            {
                Dash(mesh, previous, Center(cell));
                previous = Center(cell);
            }

            if (_selection.Attack.HasValue)
            {
                Dash(mesh, active, target);
                Vector2 normal = Vector2.Perpendicular((target - active).normalized);
                Vector2 tip = Vector2.MoveTowards(target, active, 51);
                Vector2 basePoint = Vector2.MoveTowards(tip, active, 17);
                Line(mesh, tip, basePoint + normal * 11, 5, BattleUi.White);
                Line(mesh, tip, basePoint - normal * 11, 5, BattleUi.White);
                Ring(mesh, target, 42, 4, BattleUi.Red);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 axis = i % 2 == 0 ? Vector2.right : Vector2.up;
                    axis *= i >= 2 ? -1 : 1;
                    Line(mesh, target + axis * 30, target + axis * 50, 5, BattleUi.White);
                }
            }
        }

        private static void Shore(VertexHelper mesh, Vector2 center, int cell, bool island)
        {
            const int segments = 48;
            Color foam = new Color(0.75f, 1, 0.98f, 0.8f);
            for (int i = 0; i <= segments; i++)
            {
                float angle = 2 * Mathf.PI * i / segments;
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                float crest = Mathf.Sin(3 * angle + cell) * 2 + Mathf.Cos(angle * 7) * 1.7f;
                float radius = (island ? 48 : 43) + crest;
                int index = mesh.currentVertCount;
                float phase = cell * 0.37f + angle;
                mesh.AddVert(center + dir * (radius - 5), foam, new Vector2(-1, phase));
                mesh.AddVert(center + dir * (radius + 8), foam, new Vector2(-2, phase));
                if (i > 0)
                {
                    mesh.AddTriangle(index - 2, index, index + 1);
                    mesh.AddTriangle(index - 2, index + 1, index - 1);
                }
            }
        }

        internal static Vector2 Center(int cell)
        {
            return Step * new Vector2(cell % Board.Width - 5.5f, cell / Board.Width - 3);
        }

        private static void Frame(VertexHelper mesh, Vector2 p, float radius, float width, Color color)
        {
            Vector2 x = Vector2.right * radius;
            Vector2 y = Vector2.up * radius;
            Line(mesh, p - x - y, p + x - y, width, color);
            Line(mesh, p - x + y, p + x + y, width, color);
            Line(mesh, p - x - y, p - x + y, width, color);
            Line(mesh, p + x - y, p + x + y, width, color);
        }

        private static void Fill(VertexHelper mesh, Vector2 p, float radius, Color color)
        {
            Line(mesh, p - Vector2.right * radius, p + Vector2.right * radius, 2 * radius, color);
        }

        internal static void Shield(VertexHelper mesh, Vector2 p, Color color)
        {
            int index = mesh.currentVertCount;
            mesh.AddVert(p + new Vector2(-12, 12), color, Vector2.zero);
            mesh.AddVert(p + new Vector2(12, 12), color, Vector2.zero);
            mesh.AddVert(p + new Vector2(10, -5), color, Vector2.zero);
            mesh.AddVert(p + new Vector2(0, -14), color, Vector2.zero);
            mesh.AddVert(p + new Vector2(-10, -5), color, Vector2.zero);
            for (int i = 1; i <= 3; i++)
            {
                mesh.AddTriangle(index, index + i, index + i + 1);
            }

            Line(mesh, p + Vector2.up * 8, p - Vector2.up * 7, 4, BattleUi.Ink);
            Line(mesh, p + Vector2.right * 7, p - Vector2.right * 7, 4, BattleUi.Ink);
        }

        internal static void Ring(VertexHelper mesh, Vector2 p, float radius, float width, Color color, int segments = 40)
        {
            float inner = radius - width * 0.5f;
            float outer = radius + width * 0.5f;
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * 2 * Mathf.PI / segments;
                Vector2 axis = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                int index = mesh.currentVertCount;
                mesh.AddVert(p + axis * inner, color, Vector2.zero);
                mesh.AddVert(p + axis * outer, color, Vector2.zero);
                if (i > 0)
                {
                    mesh.AddTriangle(index - 2, index, index + 1);
                    mesh.AddTriangle(index - 2, index + 1, index - 1);
                }
            }
        }

        private static void Dash(VertexHelper mesh, Vector2 start, Vector2 end)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(start, end) / 19));
            for (int i = 0; i < count; i++)
            {
                Line(mesh, Vector2.Lerp(start, end, (i + 0.15f) / count),
                    Vector2.Lerp(start, end, (i + 0.75f) / count), 5, BattleUi.Gold);
            }
        }

        internal static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color)
        {
            Vector2 offset = Vector2.Perpendicular(to - from).normalized * (width * 0.5f);
            int index = mesh.currentVertCount;
            mesh.AddVert(from - offset, color, Vector2.zero);
            mesh.AddVert(from + offset, color, Vector2.zero);
            mesh.AddVert(to + offset, color, Vector2.zero);
            mesh.AddVert(to - offset, color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index + 2, index + 3, index);
        }
    }
}
