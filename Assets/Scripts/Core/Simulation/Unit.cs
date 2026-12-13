using FICraft.Data;
using UnityEngine;

namespace FICraft.Simulation
{
    public sealed class Unit
    {
        public UnitDefinition Definition { get; }
        public int OwnerId { get; }
        public Vector2 Position { get; set; }
        public float Hp { get; private set; }
        public bool IsAlive => Hp > 0f;
        public Unit TargetUnit { get; set; }
        public Building TargetBuilding { get; set; }
        public float CooldownRemaining { get; set; }

        public bool HasWeapon => Definition.weapon != null;
        public float AttackRange => HasWeapon ? Definition.weapon.range : 0f;

        public Unit(UnitDefinition definition, int ownerId, Vector2 position)
        {
            Definition = definition;
            OwnerId = ownerId;
            Position = position;
            Hp = definition.maxHp;
        }

        public void ClearTarget()
        {
            TargetUnit = null;
            TargetBuilding = null;
        }

        public Vector2 TargetPosition()
        {
            if (TargetUnit != null)
                return TargetUnit.Position;
            if (TargetBuilding != null)
                return new Vector2(TargetBuilding.Cell.x, TargetBuilding.Cell.y);
            return Position;
        }

        public void TickCooldown(float dt)
        {
            if (CooldownRemaining > 0f)
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - dt);
        }

        public void ApplyDamage(float amount)
        {
            if (amount <= 0f)
                return;

            Hp = Mathf.Max(0f, Hp - amount);
        }
    }
}
