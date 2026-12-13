using UnityEngine;

namespace FICraft.Simulation
{
    public static class TargetingSystem
    {
        public static void Tick(MatchSimulation match)
        {
            for (int i = 0; i < match.Units.Count; i++)
            {
                Unit unit = match.Units[i];
                if (!unit.IsAlive)
                    continue;

                unit.ClearTarget();
                float range = unit.AttackRange;
                float rangeSq = range * range;

                Unit unitInRange = FindNearestUnit(match, unit, rangeSq);
                if (unitInRange != null)
                {
                    unit.TargetUnit = unitInRange;
                    continue;
                }

                Building buildingInRange = FindNearestBuilding(match, unit, rangeSq);
                if (buildingInRange != null)
                {
                    unit.TargetBuilding = buildingInRange;
                    continue;
                }

                Unit nearestUnit = FindNearestUnit(match, unit, float.MaxValue);
                if (nearestUnit != null)
                {
                    unit.TargetUnit = nearestUnit;
                    continue;
                }

                Building nearestBuilding = FindNearestBuilding(match, unit, float.MaxValue);
                if (nearestBuilding != null)
                {
                    unit.TargetBuilding = nearestBuilding;
                    continue;
                }

                unit.TargetBuilding = match.GetBase(1 - unit.OwnerId);
            }

            for (int i = 0; i < match.Buildings.Count; i++)
            {
                Building building = match.Buildings[i];
                if (!building.IsAlive)
                    continue;

                building.TargetUnit = null;
                if (!building.HasWeapon || !building.IsCompleted)
                    continue;

                float range = building.AttackRange;
                building.TargetUnit = FindNearestUnitAt(
                    match,
                    building.OwnerId,
                    new Vector2(building.Cell.x, building.Cell.y),
                    range * range);
            }
        }

        static Unit FindNearestUnit(MatchSimulation match, Unit seeker, float maxDistanceSq)
        {
            return FindNearestUnitAt(match, seeker.OwnerId, seeker.Position, maxDistanceSq);
        }

        static Unit FindNearestUnitAt(MatchSimulation match, int ownerId, Vector2 position, float maxDistanceSq)
        {
            Unit best = null;
            float bestDistanceSq = maxDistanceSq;

            for (int i = 0; i < match.Units.Count; i++)
            {
                Unit candidate = match.Units[i];
                if (!candidate.IsAlive || candidate.OwnerId == ownerId)
                    continue;

                float distanceSq = (candidate.Position - position).sqrMagnitude;
                if (distanceSq >= bestDistanceSq)
                    continue;

                bestDistanceSq = distanceSq;
                best = candidate;
            }

            return best;
        }

        static Building FindNearestBuilding(MatchSimulation match, Unit seeker, float maxDistanceSq)
        {
            Building best = null;
            float bestDistanceSq = maxDistanceSq;

            for (int i = 0; i < match.Buildings.Count; i++)
            {
                Building candidate = match.Buildings[i];
                if (!candidate.IsAlive || candidate.OwnerId == seeker.OwnerId)
                    continue;

                var position = new Vector2(candidate.Cell.x, candidate.Cell.y);
                float distanceSq = (position - seeker.Position).sqrMagnitude;
                if (distanceSq >= bestDistanceSq)
                    continue;

                bestDistanceSq = distanceSq;
                best = candidate;
            }

            return best;
        }
    }
}
