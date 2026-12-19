using PSW.AI;
using UnityEngine;

namespace PSW.Unity
{
    [CreateAssetMenu(menuName = "Pirates Ship Wars/Bot weights", fileName = "BotWeights")]
    public sealed class BotWeightsAsset : ScriptableObject
    {
        [SerializeField, Min(0)] private float _damage = 1;
        [SerializeField, Min(0)] private float _sink = 1.2f;
        [SerializeField, Min(0)] private float _risk = 0.9f;
        [SerializeField, Min(0)] private float _loss = 1;
        [SerializeField, Min(0)] private float _approach = 0.25f;
        [SerializeField, Min(0)] private float _blocking = 0.15f;
        [SerializeField, Min(0)] private float _repeat = 0.15f;
        [SerializeField, Min(0)] private float _swap = 0.1f;
        [SerializeField, Min(0), Tooltip("Бонус за победу и штраф за поражение при завершении матча.")]
        private float _outcome = 4;

        [Header("Дуэль 1 на 1")]
        [SerializeField, Min(1), Tooltip("После скольких полных пар ходов без урона начать сближение активнее.")]
        private int _startPairs = 2;
        [SerializeField, Min(1), Tooltip("Число пар без урона для максимальной агрессии.")]
        private int _fullPairs = 6;
        [SerializeField, Range(0, 1), Tooltip("Доля агрессии при равных HP. Лидер сохраняет обычную тактику.")]
        private float _tiedFactor = 0.5f;
        [SerializeField, Min(0), Tooltip("Максимальная прибавка к весу сближения.")]
        private float _approachBonus = 0.75f;
        [SerializeField, Min(0), Tooltip("Максимальная прибавка к оценке плана с выстрелом.")]
        private float _attackBonus = 0.1f;
        [SerializeField, Range(0, 1), Tooltip("Максимальная доля снимаемого штрафа за ответный урон и гибель.")]
        private float _riskReduction = 0.95f;

        private void OnValidate()
        {
            _fullPairs = Mathf.Max(_startPairs, _fullPairs);
        }

        public BotWeights Copy()
        {
            var duel = new DuelWeights(_startPairs, _fullPairs, _tiedFactor, _approachBonus,
                _attackBonus, _riskReduction);
            return new BotWeights(_damage, _sink, _risk, _loss, _approach, _blocking, _repeat, _swap,
                _outcome, duel);
        }
    }
}
