using UnityEngine;

namespace FICraft.Simulation
{
    public static class MovementSystem
    {
        const float AvoidanceLookahead = 1.2f;
        const float WallMargin = 0.05f;

        public static void Tick(MatchSimulation match, float dt)
        {
            for (int i = 0; i < match.Units.Count; i++)
            {
                Unit unit = match.Units[i];
                if (!unit.IsAlive)
                    continue;

                Vector2 target;
                if (unit.TargetUnit != null && unit.TargetUnit.IsAlive)
                    target = unit.TargetUnit.Position;
                else if (unit.TargetBuilding != null && unit.TargetBuilding.IsAlive)
                    target = new Vector2(unit.TargetBuilding.Cell.x, unit.TargetBuilding.Cell.y);
                else
                    continue;

                float range = Mathf.Max(0.1f, unit.AttackRange);
                Vector2 delta = target - unit.Position;
                float distanceSq = delta.sqrMagnitude;
                if (distanceSq <= range * range || distanceSq < 0.000001f)
                    continue;

                Vector2 desired = delta / Mathf.Sqrt(distanceSq);
                Vector2 steer = SteerAroundBuildings(unit, target, desired, match);
                Move(unit, steer, dt, match);
            }
        }

        static Vector2 SteerAroundBuildings(Unit unit, Vector2 target, Vector2 desired, MatchSimulation match)
        {
            Vector2 from = unit.Position;
            Vector2 to = from + desired * AvoidanceLookahead;
            float threshold = 0.5f + unit.Definition.radius + WallMargin;

            for (int i = 0; i < match.Buildings.Count; i++)
            {
                Building building = match.Buildings[i];
                if (!building.IsAlive)
                    continue;

                var center = new Vector2(building.Cell.x, building.Cell.y);
                Vector2 closest = ClosestPointOnSegment(center, from, to);
                if ((closest - center).sqrMagnitude >= threshold * threshold)
                    continue;

                var perpendicular = new Vector2(-desired.y, desired.x);
                Vector2 left = (desired + perpendicular * 1.1f).normalized;
                Vector2 right = (desired - perpendicular * 1.1f).normalized;
                float leftScore = (from + left - target).sqrMagnitude;
                float rightScore = (from + right - target).sqrMagnitude;
                return leftScore <= rightScore ? left : right;
            }

            return desired;
        }

        static void Move(Unit unit, Vector2 direction, float dt, MatchSimulation match)
        {
            float speed = Mathf.Max(0.1f, unit.Definition.moveSpeed);
            float radius = unit.Definition.radius;
            Vector2 candidate = unit.Position + direction * speed * dt;

            for (int i = 0; i < match.Units.Count; i++)
            {
                Unit other = match.Units[i];
                if (ReferenceEquals(other, unit) || !other.IsAlive)
                    continue;

                Vector2 delta = candidate - other.Position;
                float minDistance = radius + other.Definition.radius;
                if (delta.sqrMagnitude >= minDistance * minDistance)
                    continue;

                if (delta.sqrMagnitude < 0.000001f)
                    delta = Vector2.right;
                candidate = other.Position + delta.normalized * minDistance;
            }

            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < match.Buildings.Count; i++)
                {
                    Building building = match.Buildings[i];
                    if (!building.IsAlive)
                        continue;

                    var center = new Vector2(building.Cell.x, building.Cell.y);
                    float half = 0.5f + radius;
                    Vector2 local = candidate - center;
                    if (Mathf.Abs(local.x) >= half || Mathf.Abs(local.y) >= half)
                        continue;

                    float penetrationX = half - Mathf.Abs(local.x);
                    float penetrationY = half - Mathf.Abs(local.y);

                    if (penetrationX < penetrationY)
                        candidate.x = center.x + Mathf.Sign(local.x == 0f ? 1f : local.x) * half;
                    else
                        candidate.y = center.y + Mathf.Sign(local.y == 0f ? 1f : local.y) * half;
                }
            }

            float max = match.Config.mapSize - 1;
            candidate.x = Mathf.Clamp(candidate.x, radius + 0.01f, max - radius - 0.01f);
            candidate.y = Mathf.Clamp(candidate.y, radius + 0.01f, max - radius - 0.01f);
            unit.Position = candidate;
        }

        static Vector2 ClosestPointOnSegment(Vector2 point, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lengthSq = ab.sqrMagnitude;
            if (lengthSq < 0.000001f)
                return a;

            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / lengthSq);
            return a + ab * t;
        }
    }
}
