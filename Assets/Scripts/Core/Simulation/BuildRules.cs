using System.Collections.Generic;
using UnityEngine;

namespace FICraft.Simulation
{
    public static class BuildRules
    {
        public static bool IsAdjacentToCompleted(Vector2Int cell, int ownerId, IReadOnlyList<Building> buildings)
        {
            for (int i = 0; i < buildings.Count; i++)
            {
                Building building = buildings[i];
                if (building.OwnerId != ownerId || !building.IsCompleted || !building.IsAlive)
                    continue;

                int dx = Mathf.Abs(building.Cell.x - cell.x);
                int dy = Mathf.Abs(building.Cell.y - cell.y);
                if (dx <= 1 && dy <= 1 && (dx + dy) > 0)
                    return true;
            }

            return false;
        }
    }
}
