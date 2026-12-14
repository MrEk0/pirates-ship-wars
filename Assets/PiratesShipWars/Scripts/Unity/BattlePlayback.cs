using PSW.Domain;
using UnityEngine;

namespace PSW.Unity
{
    // One instance per accepted action. No collision checks or random draws during playback.
    internal sealed class BattlePlayback
    {
        private const float TurnSeconds = 0.13f;
        private const float StepSeconds = 0.24f;
        private const float WatchdogSeconds = 5;
        private readonly BattleOcean _ocean;
        private readonly BattleEvent _action;
        private readonly BattleSnapshot _after;
        private readonly ShipView _actor;
        private readonly SeaEffects _effects;
        private readonly Vector2 _start;
        private readonly float _startHeading;
        private float _activeTime;
        private float _elapsed;
        private bool _fired;
        private bool _landed;

        internal BattlePlayback(BattleOcean ocean, BattleEvent action, BattleSnapshot after)
        {
            _ocean = ocean;
            _action = action;
            _after = after;
            _actor = ocean.Ships[action.Ship];
            _effects = ocean.Effects;
            _start = _actor.Position;
            _startHeading = _actor.Heading;
            ocean.BeginAction();
        }

        internal bool Expired => _activeTime >= WatchdogSeconds;
        internal bool Moving => _action.Kind == BattleEventKind.ShipMoved;
        internal bool IsCurrent(BattleSnapshot snapshot) => ReferenceEquals(_after, snapshot);

        internal bool Advance(float seconds, float speed)
        {
            _activeTime += seconds;
            _elapsed += seconds * speed;
            return Expired || (Moving ? Move() : Attack());
        }

        private bool Move()
        {
            float remaining = _elapsed;
            Vector2 origin = _start;
            float heading = _startHeading;
            foreach (int cell in _action.Path)
            {
                Vector2 end = BattleOcean.Center(cell);
                Vector2 forward = (end - origin).normalized;
                float angle = Vector2.SignedAngle(Vector2.down, forward);
                if (Mathf.Abs(Mathf.DeltaAngle(heading, angle)) > 1)
                {
                    if (remaining < TurnSeconds)
                    {
                        _actor.Position = origin;
                        _actor.Heading = Mathf.LerpAngle(heading, angle, Mathf.SmoothStep(0, 1, remaining / TurnSeconds));
                        return false;
                    }

                    remaining -= TurnSeconds;
                }

                _actor.Heading = angle;
                if (remaining < StepSeconds)
                {
                    float t = remaining / StepSeconds;
                    _actor.Position = Vector2.Lerp(origin, end, Mathf.Lerp(t, Mathf.SmoothStep(0, 1, t), 0.4f));
                    _effects.Trail(_actor.Position, forward);
                    return false;
                }

                remaining -= StepSeconds;
                heading = angle;
                origin = end;
            }

            return true;
        }

        private bool Attack()
        {
            ShipView target = _ocean.Ships[_action.Target];
            Vector2 end = target.Position;
            Vector2 direction = (end - _start).normalized;
            if (!_action.Hit)
            {
                Vector2 side = Vector2.Perpendicular(direction);
                end += side * 46;
            }

            Vector2 muzzle = _start + direction * 31;
            float flight = 0.19f + Vector2.Distance(muzzle, end) * 0.00055f;
            if (!_fired)
            {
                _fired = true;
                _effects.Muzzle(muzzle);
            }

            _actor.Position = _start - direction * (8 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(_elapsed / 0.21f)));
            if (_elapsed < flight)
            {
                _effects.Volley(muzzle, end, _elapsed / flight);
                return false;
            }

            bool sinking = _action.Hit && _action.HealthAfter == 0;
            if (!_landed)
            {
                _landed = true;
                _effects.Burst(end, _action.Hit, sinking);
                if (_action.Hit && !sinking)
                {
                    target.Display(_after.Ships[_action.Target], _after.Config);
                }
            }

            float sinceImpact = _elapsed - flight;
            _effects.Impact(end, _action, sinceImpact);
            if (sinking)
            {
                target.Sink(Mathf.Clamp01(sinceImpact / 0.88f));
            }

            return sinceImpact >= (sinking ? 0.92f : 0.66f);
        }
    }
}
