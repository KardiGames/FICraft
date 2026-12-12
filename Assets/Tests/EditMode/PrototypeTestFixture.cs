using FICraft.Data;
using FICraft.Simulation;
using UnityEngine;

namespace FICraft.Tests
{
    internal sealed class PrototypeData
    {
        public BuildingDefinition Base;
        public BuildingDefinition Factory;
        public BuildingDefinition Barracks;
        public BuildingDefinition Tower;
        public UnitDefinition Unit;
        public EconomyConfig Economy;
        public MatchConfig Config;
    }

    internal static class PrototypeTestFixture
    {
        public const float Dt = 1f / 30f;

        public static PrototypeData Create()
        {
            BuildingDefinition baseBuilding = CreateBuilding("Base", BuildingCategory.Base, 0f, 0f, 1500f);
            baseBuilding.production = new ProductionDefinition
            {
                kind = ProductionKind.Continuous,
                output = ResourceKind.Ore,
                outputPerSecond = 3f
            };

            BuildingDefinition factory = CreateBuilding("Factory", BuildingCategory.Factory, 50f, 0f, 300f);
            factory.production = new ProductionDefinition
            {
                kind = ProductionKind.Continuous,
                input = ResourceKind.Ore,
                inputPerSecond = 1f,
                output = ResourceKind.Parts,
                outputPerSecond = 1f
            };

            BuildingDefinition barracks = CreateBuilding("Barracks", BuildingCategory.Barracks, 60f, 0f, 400f);
            barracks.production = new ProductionDefinition
            {
                kind = ProductionKind.Batch,
                input = ResourceKind.Parts,
                batchInputAmount = 2f,
                output = ResourceKind.Unit,
                batchOutputAmount = 1f,
                batchDurationSeconds = 3f
            };

            BuildingDefinition tower = CreateBuilding("Tower", BuildingCategory.Defense, 40f, 0f, 500f);
            tower.weapon = new WeaponDefinition { damage = 20f, range = 4f, cooldownSeconds = 0.5f };

            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.displayName = "Unit";
            unit.maxHp = 80f;
            unit.moveSpeed = 1.5f;
            unit.radius = 0.3f;
            unit.weapon = new WeaponDefinition { damage = 8f, range = 2.5f, cooldownSeconds = 0.7f };

            var economy = ScriptableObject.CreateInstance<EconomyConfig>();
            economy.startingOre = 100f;
            economy.startingParts = 0f;
            economy.oreCap = 9999f;
            economy.partsCap = 9999f;

            var config = ScriptableObject.CreateInstance<MatchConfig>();
            config.mapSize = 25;
            config.playerBaseCell = new Vector2Int(5, 5);
            config.enemyBaseCell = new Vector2Int(19, 19);
            config.unitCap = 30;
            config.tickRate = 30f;
            config.economy = economy;
            config.baseBuilding = baseBuilding;
            config.buildableBuildings = new[] { factory, barracks, tower };
            config.unit = unit;

            return new PrototypeData
            {
                Base = baseBuilding,
                Factory = factory,
                Barracks = barracks,
                Tower = tower,
                Unit = unit,
                Economy = economy,
                Config = config
            };
        }

        static BuildingDefinition CreateBuilding(string name, BuildingCategory category, float cost, float buildTime, float maxHp)
        {
            var definition = ScriptableObject.CreateInstance<BuildingDefinition>();
            definition.displayName = name;
            definition.category = category;
            definition.cost = cost;
            definition.buildTime = buildTime;
            definition.maxHp = maxHp;
            return definition;
        }

        public static void Advance(MatchSimulation match, float seconds)
        {
            int steps = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < steps; i++)
                match.Tick(Dt);
        }

        public static Building LastBuilding(MatchSimulation match)
        {
            return match.Buildings[match.Buildings.Count - 1];
        }
    }
}
