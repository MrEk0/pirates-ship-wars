using PSW.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PSW.Unity
{
    public sealed class ShipView : MonoBehaviour
    {
        [SerializeField] private RectTransform _pivot;
        [SerializeField] private CanvasGroup _opacity;
        [SerializeField] private Image _body;
        [SerializeField] private Image _fore;
        [SerializeField] private Image _aft;
        [SerializeField] private Sprite[] _blue;
        [SerializeField] private Sprite[] _red;
        [SerializeField] private Image _badge;
        [SerializeField] private TMP_Text _health;
        [SerializeField] private Image _bar;
        private int _id;

        internal float Heading { get; set; }
        internal bool Smoking { get; private set; }
        internal Vector2 Position
        {
            get => ((RectTransform)transform).anchoredPosition;
            set => ((RectTransform)transform).anchoredPosition = value;
        }

        internal static int DamageLevel(int hp, int maximum)
        {
            return hp <= 0 ? 3 : hp * 100 <= maximum * 30 ? 2 : hp * 100 <= maximum * 75 ? 1 : 0;
        }

        internal Sprite Portrait => _body.sprite;

        internal void Display(ShipSnapshot ship)
        {
            _id = ship.Id;
            gameObject.SetActive(ship.IsAlive);
            if (!ship.IsAlive)
            {
                return;
            }

            Position = BattleOcean.Center(ship.Cell);
            bool blue = ship.Team == Team.A;
            int maximum = ship.Stats.MaxHealth;
            int stage = DamageLevel(ship.Health, maximum);
            Sprite[] sprites = blue ? _blue : _red;
            _body.sprite = sprites[stage];
            _fore.sprite = sprites[3];
            _aft.sprite = sprites[3];
            _badge.gameObject.SetActive(true);
            _badge.rectTransform.anchoredPosition = new Vector2(ship.IsArmored ? -11 : 0, 38);
            _badge.color = blue ? BattleUi.Rgb(0x10385F) : BattleUi.Rgb(0x742D37);
            _health.text = ship.Stats.DisplayName[0] + " " + ship.Health;
            _bar.fillAmount = (float)ship.Health / maximum;
            _bar.color = stage == 2 ? BattleUi.Red : stage == 1 ? BattleUi.Gold : BattleUi.Mint;
            Smoking = stage == 2;
            _opacity.alpha = 1;
            _pivot.localScale = Vector3.one;
        }

        internal void Float(float time)
        {
            float phase = time * 2.2f + _id * 2.47f;
            _pivot.anchoredPosition = Vector2.up * (1.45f * Mathf.Sin(phase) - 5);
            _pivot.localRotation = Quaternion.Euler(0, 0, Heading + 1.8f * Mathf.Sin(phase * 0.79f));
        }

        internal void Sink(float t)
        {
            _badge.gameObject.SetActive(false);
            _opacity.alpha = 1 - Mathf.SmoothStep(0, 1, t);
            _pivot.localScale = Vector3.one * (1 - 0.65f * t * t);
            _pivot.localRotation = Quaternion.Euler(0, 0, Heading - 22 * t);
            _pivot.anchoredPosition = Vector2.down * (5 + 13 * t);
        }
    }
}
