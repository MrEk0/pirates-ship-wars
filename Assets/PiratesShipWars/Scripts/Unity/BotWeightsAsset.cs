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

        public BotWeights Copy()
        {
            return new BotWeights(_damage, _sink, _risk, _loss, _approach, _blocking, _repeat, _swap);
        }
    }
}
