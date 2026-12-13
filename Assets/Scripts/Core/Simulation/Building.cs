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
        public int SelectedProductionIndex { get; private set; }
        public int ActiveProductionIndex { get; private set; } = -1;
        public UnitDefinition ActiveUnit { get; private set; }
        public float ActiveDurationSeconds { get; private set; }
        public Unit TargetUnit { get; set; }
        public float CooldownRemaining { get; set; }

        public bool HasWeapon => Definition.isArmed && Definition.weapon != null;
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

        public void SelectProduction(int index)
        {
            if (index >= 0)
                SelectedProductionIndex = index;
        }

        public void BeginProduction(int index, UnitDefinition unit, float duration)
        {
            ActiveProductionIndex = index;
            ActiveUnit = unit;
            ActiveDurationSeconds = Mathf.Max(0f, duration);
            IsProducing = true;
            ProductionElapsed = 0f;
        }

        public bool AdvanceProduction(float dt)
        {
            ProductionElapsed += dt;
            if (ProductionElapsed + 0.0001f < ActiveDurationSeconds)
                return false;

            IsProducing = false;
            ProductionElapsed = 0f;
            return true;
        }

        public UnitDefinition TakeProducedUnit()
        {
            UnitDefinition unit = ActiveUnit;
            ActiveUnit = null;
            ActiveProductionIndex = -1;
            ActiveDurationSeconds = 0f;
            return unit;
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
