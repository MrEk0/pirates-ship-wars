using System;
using UnityEngine;

namespace PSW.Unity
{
    // Alternative placements are authored on BattleHUD. Both layouts share the same controls.
    public sealed class BattleLayout : MonoBehaviour
    {
        [Serializable]
        private struct Placement
        {
            public RectTransform Target;
            public Vector2 Position;
            public Vector2 Size;
            public float Scale;

            public void Apply()
            {
                Target.anchoredPosition = Position;
                Target.sizeDelta = Size;
                Target.localScale = Vector3.one * Scale;
            }
        }

        [SerializeField] private Vector2 _compactSize = new Vector2(1440, 1150);
        [SerializeField] private Placement[] _compact;
        private Placement[] _wide;
        private Vector2 _wideSize;

        internal bool Compact { get; private set; }

        internal void Fit(Rect area)
        {
            RectTransform root = (RectTransform)transform;
            if (_wide == null)
            {
                _wideSize = root.sizeDelta;
                _wide = new Placement[_compact.Length];
                for (int i = 0; i < _compact.Length; i++)
                {
                    RectTransform target = _compact[i].Target;
                    _wide[i] = new Placement
                    {
                        Target = target, Position = target.anchoredPosition,
                        Size = target.sizeDelta, Scale = target.localScale.x
                    };
                }
            }

            bool compact = area.width < 1.52f * area.height;
            if (compact != Compact)
            {
                Compact = compact;
                root.sizeDelta = compact ? _compactSize : _wideSize;
                foreach (Placement item in compact ? _compact : _wide)
                {
                    item.Apply();
                }
            }

            root.localScale = Vector3.one * Mathf.Min(area.width / root.rect.width, area.height / root.rect.height);
            root.anchoredPosition = area.center;
        }
    }
}
