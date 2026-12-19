using System.Collections.Generic;
using PSW.Domain;
using UnityEngine;

namespace PSW.Unity
{
    internal static class ShipFactory
    {
        internal static ShipView[] Spawn(Transform parent, IReadOnlyList<ShipView> prefabs, BattleSnapshot initial)
        {
            var views = new ShipView[initial.Ships.Count];
            foreach (ShipSnapshot ship in initial.Ships)
            {
                ShipView prefab = prefabs[Board.FleetSlot(ship.Id)];
                ShipView view = Object.Instantiate(prefab, parent, false);
                view.name = $"Ship {ship.Id}";
                view.Heading = ship.Team == Team.A ? 90 : -90;
                view.Position = BattleOcean.Center(ship.Cell);
                views[ship.Id] = view;
            }

            return views;
        }

        internal static void Despawn(ShipView[] views)
        {
            foreach (ShipView view in views)
            {
                view.gameObject.SetActive(false);
                Object.Destroy(view.gameObject);
            }
        }
    }
}
