using UnityEngine;

namespace PSW.Unity
{
    [DisallowMultipleComponent]
    public sealed class BattleSceneManager : MonoBehaviour
    {
        [SerializeField] private BattleBootstrap _battle;
        [SerializeField] private BattleRulesAsset _rules;
        [SerializeField] private BotWeightsAsset _weights;

        private void Start()
        {
            _battle.Initialize(_rules, _weights);
        }
    }
}
