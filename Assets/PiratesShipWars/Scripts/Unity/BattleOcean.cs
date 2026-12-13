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
        private static readonly Color _water = BattleUi.Rgb(0x167F99);
        private static readonly Color _deep = BattleUi.Rgb(0x126783);
        private static readonly Color _foam = new Color(0.7f, 1, 1, 0.21f);

        private BattleSnapshot _state;
        private BattleSelection _selection;
        private bool _inspectOnly;
        private int _inspected;
        private Action<int> _select;

        internal void Bind(Action<int> select)
        {
            _select = select;
        }

        internal void Display(BattleSnapshot state, BattleSelection selection, bool inspectOnly, int inspected)
        {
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

            Vector2 grid = (position - rectTransform.rect.min) / Step;
            int cell = Board.Cell(Mathf.FloorToInt(grid.x), Mathf.FloorToInt(grid.y));
            if (Board.Contains(cell))
            {
                _select?.Invoke(cell);
            }
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = rectTransform.rect;
            mesh.AddVert(rect.min, _deep, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin, rect.yMax), _water, Vector2.zero);
            mesh.AddVert(rect.max, _water, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax, rect.yMin), _deep, Vector2.zero);
            mesh.AddTriangle(0, 1, 2);
            mesh.AddTriangle(2, 3, 0);
            for (int cell = 0; cell < Board.Size; cell++)
            {
                Vector2 center = Center(cell);
                Vector2 ripple = center + new Vector2((cell * 47 % 74) - 37, (cell * 71 % 80) - 40);
                Line(mesh, ripple, ripple + Vector2.right * 16, 2, _foam);
                Line(mesh, ripple + new Vector2(6, -6), ripple + new Vector2(15, -6), 2, _foam);
                if (_state == null)
                {
                    continue;
                }

                if (_state.Config.Board[cell] != PSW.Domain.Terrain.Water)
                {
                    Ring(mesh, center, 48, 9, _foam);
                }

                if (!_inspectOnly && _state.Moves.Cost(cell) > 0)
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

            if (_state == null || _state.Finished)
            {
                return;
            }

            Vector2 active = Center(_state.Active.Cell);
            Ring(mesh, active, 47, 5, BattleUi.Gold);
            Line(mesh, active + new Vector2(-10, -37), active + new Vector2(0, -46), 6, BattleUi.Gold);
            Line(mesh, active + new Vector2(10, -37), active + new Vector2(0, -46), 6, BattleUi.Gold);
            foreach (ShipSnapshot ship in _state.Ships)
            {
                if (ship.IsAlive && ship.IsArmored)
                {
                    Shield(mesh, Center(ship.Cell) + new Vector2(36, -34), BattleUi.Mint);
                }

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
                if (_selection.Attack.Value.Cover)
                {
                    Vector2 direction = (active - target).normalized;
                    Vector2 edge = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y)
                        ? Vector2.right * Mathf.Sign(direction.x) : Vector2.up * Mathf.Sign(direction.y);
                    Vector2 perpendicular = Vector2.Perpendicular(edge) * 32;
                    Vector2 middle = target + edge * 49;
                    Line(mesh, middle - perpendicular, middle + perpendicular, 8, BattleUi.Mint);
                    Shield(mesh, middle + edge * 12, BattleUi.Mint);
                }

                Ring(mesh, target, 42, 4, BattleUi.Red);
                for (int i = 0; i < 4; i++)
                {
                    Vector2 axis = i % 2 == 0 ? Vector2.right : Vector2.up;
                    axis *= i >= 2 ? -1 : 1;
                    Line(mesh, target + axis * 30, target + axis * 50, 5, BattleUi.White);
                }
            }
        }

        private Vector2 Center(int cell)
        {
            return rectTransform.rect.min + Step * new Vector2(cell % Board.Width + 0.5f, cell / Board.Width + 0.5f);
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

        private static void Shield(VertexHelper mesh, Vector2 p, Color color)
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

        private static void Ring(VertexHelper mesh, Vector2 p, float radius, float width, Color color)
        {
            int segments = radius < 12 ? 16 : 48;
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

        private static void Line(VertexHelper mesh, Vector2 from, Vector2 to, float width, Color color)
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
