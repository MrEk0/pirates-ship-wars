#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using PSW.Domain;

namespace PSW.Unity
{
    // Match summaries only. The observer never owns or reads the combat random stream.
    internal sealed class MatchMetrics
    {
        private sealed class ShipTotals
        {
            internal int Turns;
            internal int Swaps;
            internal int Defends;
            internal int Shots;
            internal int Hits;
            internal int Damage;
            internal int Kills;
            internal int Retreats;
            internal int Cover;
            internal int Armor;
            internal int Both;
        }

        private readonly ShipTotals[] _ships = new ShipTotals[Board.ShipCount];
        private readonly int[] _hitsByDefense = new int[4];
        private readonly int[] _damageByDefense = new int[4];
        private readonly int[] _savedByArmor = new int[2];
        private readonly List<double> _decisions = new List<double>();
        private readonly uint _seed;
        private readonly Team _initiative;
        private BattleSnapshot _before;
        private int _commands;
        private int _timeouts;
        private int _quietTurns;
        private int _currentTarget = -1;
        private bool _damageThisTurn;
        private Team? _firstKill;
        private string _reason;
        private int _stationaryTurns;
        private int _retreatOpportunities;
        private BattleSnapshot _turnStart;
        private bool _fired;
        private int _finalMisses;
        private int _finalDeclined;
        private int _finalNoTarget;
        private int _finalIdle;

        internal MatchMetrics(uint seed, BattleSnapshot initial)
        {
            _seed = seed;
            _initiative = initial.Team;
            _before = initial;
            _turnStart = initial;
            for (int id = 0; id < _ships.Length; id++)
            {
                _ships[id] = new ShipTotals();
            }
        }

        internal double Seconds { get; set; }
        internal int Commands => _commands;
        internal IReadOnlyList<double> Decisions => _decisions;

        internal void Decision(double milliseconds)
        {
            _decisions.Add(milliseconds);
        }

        internal void Record(CommandResult result)
        {
            BattleSnapshot after = result.Snapshot;
            BattleEvent first = result.Events[0];
            ShipTotals actor = _ships[first.Ship];
            _commands++;
            switch (first.Kind)
            {
                case BattleEventKind.QueueSwapped:
                    actor.Swaps++;
                    break;
                case BattleEventKind.ArmorChanged:
                    actor.Defends++;
                    break;
                case BattleEventKind.TimedOut:
                    _timeouts++;
                    break;
                case BattleEventKind.Surrendered:
                    _reason = "Surrender";
                    break;
                case BattleEventKind.AttackResolved:
                    AttackPreview preview = CombatRules.Preview(_before, first.Target);
                    _fired = true;
                    actor.Shots++;
                    actor.Hits += first.Hit ? 1 : 0;
                    actor.Damage += first.Damage;
                    actor.Cover += preview.Cover ? 1 : 0;
                    actor.Armor += preview.Armor ? 1 : 0;
                    actor.Both += preview.Armor && preview.Cover ? 1 : 0;
                    if (first.Hit)
                    {
                        int group = (preview.Cover ? 1 : 0) + (preview.Armor ? 2 : 0);
                        _hitsByDefense[group]++;
                        _damageByDefense[group] += first.Damage;
                        if (preview.Armor)
                        {
                            ShipSnapshot target = _before.Ships[first.Target];
                            AttackPreview withoutArmor = CombatRules.LineOfFire(_before.Config, _before.Active.Stats,
                                _before.Active.Cell, target.Cell, false);
                            _savedByArmor[preview.Cover ? 1 : 0] += Math.Min(target.Health, withoutArmor.Damage)
                                - first.Damage;
                        }
                    }

                    _damageThisTurn = first.Damage > 0;
                    if (first.HealthAfter == 0)
                    {
                        actor.Kills++;
                        _firstKill ??= _before.Team;
                    }
                    else if (after.Turn == _before.Turn && !after.Finished && after.Moves.Count > 0)
                    {
                        _currentTarget = first.Target;
                        _retreatOpportunities++;
                    }
                    break;
                case BattleEventKind.ShipMoved:
                    if (_currentTarget >= 0)
                    {
                        int target = _before.Ships[_currentTarget].Cell;
                        int destination = after.Ships[first.Ship].Cell;
                        if (Board.Distance(destination, target) > Board.Distance(_before.Active.Cell, target))
                        {
                            actor.Retreats++;
                        }
                    }
                    break;
            }

            if (after.Turn != _before.Turn || after.Finished)
            {
                RecordClosingTurns(after, first);
                _ships[_before.ActiveId].Turns++;
                _quietTurns += _damageThisTurn ? 0 : 1;
                _stationaryTurns += !_before.Moved && first.Kind != BattleEventKind.ShipMoved ? 1 : 0;
                _currentTarget = -1;
                _damageThisTurn = false;
            }

            if (after.Finished && _reason == null)
            {
                bool quiet = after.QuietPairs >= after.Config.QuietLimit;
                bool limit = after.Pairs >= after.Config.PairLimit;
                _reason = quiet && limit ? "BothLimits" : quiet ? "QuietLimit" : limit ? "PairLimit" : "Elimination";
            }

            _before = after;
        }

        // Reset at the end of each pair with damage. Only export the terminal quiet streak.
        private void RecordClosingTurns(BattleSnapshot after, BattleEvent first)
        {
            if (_before.Turn % 2 == 0 && after.QuietPairs == 0)
            {
                _finalMisses = _finalDeclined = _finalNoTarget = _finalIdle = 0;
            }
            else if (!_damageThisTurn)
            {
                if (_fired)
                {
                    _finalMisses++;
                }
                else if (HasAttack(_turnStart))
                {
                    _finalDeclined++;
                }
                else
                {
                    _finalNoTarget++;
                }

                _finalIdle += !_before.Committed && first.Kind == BattleEventKind.TurnEnded ? 1 : 0;
            }

            _turnStart = after;
            _fired = false;
        }

        private static bool HasAttack(BattleSnapshot start)
        {
            for (int id = 0; id < Board.ShipCount; id++)
            {
                if (CombatRules.Preview(start, id).CanAttack)
                {
                    return true;
                }
            }

            for (int cell = 0; cell < Board.Size; cell++)
            {
                if (CombatRules.CanAttackAfterMove(start, cell))
                {
                    return true;
                }
            }

            if (!TurnRules.CanSwap(start))
            {
                return false;
            }

            BattleCommand swap = BattleCommand.Create(start, CommandKind.Swap, start.Fleet.Remaining[1]);
            return HasAttack(CommandProcessor.Forecast(start, swap));
        }

        internal static string Header
        {
            get
            {
                string header = "source,seed,mapVersion,first,result,end,firstKillBy,seconds,turns,pairs,commands,"
                    + "quietTurns,stationaryTurns,postAttackMoveOptions,timeouts,decisions,aiMeanMs,aiMaxMs,"
                    + "limitMisses,limitDeclined,limitNoTarget,limitIdle,"
                    + "clearHits,coverHits,armorHits,bothHits,clearDamage,coverDamage,armorDamage,bothDamage,"
                    + "armorSaved,bothSaved";
                for (int id = 0; id < Board.ShipCount; id++)
                {
                    string name = $"{(Team)(id / Board.FleetSize)}{Board.FleetSlot(id) + 1}";
                    foreach (string key in new[] { "Type", "Turns", "Swaps", "Defends", "Shots", "Hits", "Damage", "Kills",
                        "Retreats", "Cover", "Armor", "Both", "HpLeft" })
                    {
                        header += "," + name + key;
                    }
                }

                return header;
            }
        }

        internal string Csv(bool human)
        {
            if (!_before.Finished)
            {
                throw new InvalidOperationException("Only a finished match can be included.");
            }

            double sum = 0;
            double max = 0;
            foreach (double value in _decisions)
            {
                sum += value;
                max = Math.Max(value, max);
            }

            string duration = human ? Seconds.ToString("F3", CultureInfo.InvariantCulture) : "";
            string mean = _decisions.Count == 0 ? "" : (sum / _decisions.Count).ToString("F4", CultureInfo.InvariantCulture);
            string peak = _decisions.Count == 0 ? "" : max.ToString("F4", CultureInfo.InvariantCulture);
            string row = string.Join(",", human ? "HumanVsBot" : "BotVsBot", _seed, MapGenerator.Version, _initiative,
                _before.Result, _reason, _firstKill, duration, _before.Turn, _before.Pairs, _commands,
                _quietTurns, _stationaryTurns, _retreatOpportunities, _timeouts, _decisions.Count, mean, peak);
            if (_before.QuietPairs >= _before.Config.QuietLimit)
            {
                row += "," + string.Join(",", _finalMisses, _finalDeclined, _finalNoTarget, _finalIdle);
            }
            else
            {
                row += ",,,,";
            }

            row += "," + string.Join(",", _hitsByDefense) + "," + string.Join(",", _damageByDefense)
                + "," + string.Join(",", _savedByArmor);
            for (int i = 0; i < _ships.Length; i++)
            {
                ShipTotals ship = _ships[i];
                string type = _before.Ships[i].Stats.TypeId;
                row += "," + Uri.EscapeDataString(type);
                row += "," + string.Join(",", ship.Turns, ship.Swaps, ship.Defends, ship.Shots, ship.Hits, ship.Damage,
                    ship.Kills, ship.Retreats, ship.Cover, ship.Armor, ship.Both, _before.Ships[i].Health);
            }

            return row;
        }
    }
}
#endif
