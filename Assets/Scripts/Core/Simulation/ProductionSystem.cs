using System;
using FICraft.Data;

namespace FICraft.Simulation
{
    public static class ProductionSystem
    {
        public static void Tick(
            Building building,
            PlayerEconomy economy,
            int unitCap,
            Action<Building> spawnUnit,
            float dt)
        {
            if (!building.IsCompleted || !building.IsAlive || dt <= 0f)
                return;

            ProductionDefinition production = building.Definition.production;
            if (production == null || production.kind == ProductionKind.None)
                return;

            if (production.kind == ProductionKind.Continuous)
                TickContinuous(economy, production, dt);
            else
                TickBatch(building, economy, production, unitCap, spawnUnit, dt);
        }

        static void TickContinuous(PlayerEconomy economy, ProductionDefinition production, float dt)
        {
            if (production.input != ResourceKind.None && production.inputPerSecond > 0f)
            {
                float cost = production.inputPerSecond * dt;
                if (!economy.TrySpend(production.input, cost))
                    return;
            }

            if (production.output != ResourceKind.None && production.outputPerSecond > 0f)
                economy.Add(production.output, production.outputPerSecond * dt);
        }

        static void TickBatch(
            Building building,
            PlayerEconomy economy,
            ProductionDefinition production,
            int unitCap,
            Action<Building> spawnUnit,
            float dt)
        {
            if (!building.IsProducing)
            {
                if (production.output == ResourceKind.Unit && !economy.TryReserveUnitSlot(unitCap))
                    return;

                if (production.input != ResourceKind.None && !economy.TrySpend(production.input, production.batchInputAmount))
                {
                    if (production.output == ResourceKind.Unit)
                        economy.ReleaseUnitReservation();
                    return;
                }

                building.BeginProduction();
            }

            if (!building.AdvanceProduction(dt, production.batchDurationSeconds))
                return;

            if (production.output == ResourceKind.Unit)
            {
                if (spawnUnit != null)
                    spawnUnit(building);
                else
                    economy.ReleaseUnitReservation();
                return;
            }

            if (production.output != ResourceKind.None)
                economy.Add(production.output, production.batchOutputAmount);
        }
    }
}
