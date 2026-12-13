using FICraft.Data;
using UnityEngine;

namespace FICraft.Simulation
{
    public sealed class Building
    {
        public BuildingDefinition Definition { get; }
        public int OwnerId { get; }
        public Vector2Int Cell { get; }
        public float Hp { get; private set; }
        public bool IsAlive => Hp > 0f;
        public bool IsCompleted { get; private set; }
        public float ConstructionRemaining { get; private set; }
        public bool IsProducing { get; private set; }
        public float ProductionElapsed { get; private set; }
        public Unit TargetUnit { get; set; }
        public float CooldownRemaining { get; set; }

        public bool HasWeapon => Definition.weapon != null;
        public float AttackRange => HasWeapon ? Definition.weapon.range : 0f;

        public Building(BuildingDefinition definition, int ownerId, Vector2Int cell)
        {
            Definition = definition;
            OwnerId = ownerId;
            Cell = cell;
            Hp = definition.maxHp;
            ConstructionRemaining = Mathf.Max(0f, definition.buildTime);
            IsCompleted = ConstructionRemaining <= 0f;
        }

        public void TickConstruction(float dt)
        {
            if (IsCompleted || dt <= 0f)
                return;

            ConstructionRemaining -= dt;
            if (ConstructionRemaining <= 0.0001f)
            {
                ConstructionRemaining = 0f;
                IsCompleted = true;
            }
        }

        public void BeginProduction()
        {
            IsProducing = true;
            ProductionElapsed = 0f;
        }

        public bool AdvanceProduction(float dt, float duration)
        {
            ProductionElapsed += dt;
            if (ProductionElapsed + 0.0001f < duration)
                return false;

            IsProducing = false;
            ProductionElapsed = 0f;
            return true;
        }

        public void ApplyDamage(float amount)
        {
            if (amount <= 0f)
                return;

            Hp = Mathf.Max(0f, Hp - amount);
        }

        public void TickCooldown(float dt)
        {
            if (CooldownRemaining > 0f)
                CooldownRemaining = Mathf.Max(0f, CooldownRemaining - dt);
        }
    }
}
