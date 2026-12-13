using UnityEngine;

namespace FICraft.Simulation
{
    public static class CombatSystem
    {
        public static void Tick(MatchSimulation match, float dt)
        {
            for (int i = 0; i < match.Units.Count; i++)
            {
                Unit unit = match.Units[i];
                if (!unit.IsAlive)
                    continue;

                unit.TickCooldown(dt);
                if (!unit.HasWeapon || unit.CooldownRemaining > 0f)
                    continue;

                if (unit.TargetUnit != null && unit.TargetUnit.IsAlive)
                {
                    if (InRange(unit.Position, unit.TargetUnit.Position, unit.AttackRange))
                    {
                        unit.TargetUnit.ApplyDamage(unit.Definition.weapon.damage);
                        unit.CooldownRemaining = unit.Definition.weapon.cooldownSeconds;
                        match.RaiseShot(unit.Position, unit.TargetUnit.Position);
                        continue;
                    }
                }

                if (unit.TargetBuilding != null && unit.TargetBuilding.IsAlive)
                {
                    var targetPosition = new Vector2(unit.TargetBuilding.Cell.x, unit.TargetBuilding.Cell.y);
                    if (InRange(unit.Position, targetPosition, unit.AttackRange))
                    {
                        unit.TargetBuilding.ApplyDamage(unit.Definition.weapon.damage);
                        unit.CooldownRemaining = unit.Definition.weapon.cooldownSeconds;
                        match.RaiseShot(unit.Position, targetPosition);
                    }
                }
            }

            for (int i = 0; i < match.Buildings.Count; i++)
            {
                Building building = match.Buildings[i];
                if (!building.IsAlive || !building.IsCompleted || !building.HasWeapon)
                    continue;

                building.TickCooldown(dt);
                if (building.CooldownRemaining > 0f)
                    continue;

                Unit target = building.TargetUnit;
                if (target == null || !target.IsAlive)
                    continue;

                var origin = new Vector2(building.Cell.x, building.Cell.y);
                if (!InRange(origin, target.Position, building.AttackRange))
                    continue;

                target.ApplyDamage(building.Definition.weapon.damage);
                building.CooldownRemaining = building.Definition.weapon.cooldownSeconds;
                match.RaiseShot(origin, target.Position);
            }
        }

        static bool InRange(Vector2 from, Vector2 to, float range)
        {
            return (to - from).sqrMagnitude <= range * range;
        }
    }
}
