using System;
using FICraft.Data;
using UnityEngine;

namespace FICraft.Simulation
{
    public static class ProductionSystem
    {
        public static void Tick(
            Building building,
            PlayerEconomy economy,
            int unitCap,
            Action<Building, UnitDefinition> spawnUnit,
            float dt)
        {
            if (!building.IsCompleted || !building.IsAlive || dt <= 0f)
                return;

            ProductionDefinition production = building.Definition.production;
            if (production == null)
                return;

            switch (production.kind)
            {
                case ProductionKind.OreIncome:
                    economy.AddOre(production.orePerSecond * dt);
                    break;
                case ProductionKind.Factory:
                    TickFactory(building, economy, production, dt);
                    break;
                case ProductionKind.Barracks:
                    TickBarracks(building, economy, production, unitCap, spawnUnit, dt);
                    break;
            }
        }

        static void TickFactory(
            Building building,
            PlayerEconomy economy,
            ProductionDefinition production,
            float dt)
        {
            FactoryRecipe[] recipes = production.factoryRecipes;
            if (recipes == null || recipes.Length == 0)
                return;

            int index = Mathf.Clamp(building.SelectedProductionIndex, 0, recipes.Length - 1);
            FactoryRecipe recipe = recipes[index];
            if (recipe == null || recipe.outputPart == null)
                return;

            if (!economy.TrySpendOre(recipe.orePerSecond * dt))
                return;

            economy.AddPart(recipe.outputPart, recipe.partsPerSecond * dt);
        }

        static void TickBarracks(
            Building building,
            PlayerEconomy economy,
            ProductionDefinition production,
            int unitCap,
            Action<Building, UnitDefinition> spawnUnit,
            float dt)
        {
            UnitRecipe[] recipes = production.unitRecipes;
            if (recipes == null || recipes.Length == 0)
                return;

            if (!building.IsProducing)
            {
                int index = Mathf.Clamp(building.SelectedProductionIndex, 0, recipes.Length - 1);
                UnitRecipe recipe = recipes[index];
                if (recipe == null || recipe.unit == null || recipe.part == null)
                    return;

                if (!economy.TryReserveUnitSlot(unitCap))
                    return;

                if (!economy.TrySpendPart(recipe.part, recipe.partCost))
                {
                    economy.ReleaseUnitReservation();
                    return;
                }

                building.BeginProduction(index, recipe.unit, recipe.durationSeconds);
            }

            if (!building.AdvanceProduction(dt))
                return;

            UnitDefinition unit = building.TakeProducedUnit();
            if (spawnUnit != null && unit != null)
                spawnUnit(building, unit);
            else
                economy.ReleaseUnitReservation();
        }
    }
}
