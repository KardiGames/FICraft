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
        public PartDefinition Part1;
        public PartDefinition Part2;
        public PartDefinition Part3;
        public UnitDefinition Unit1;
        public UnitDefinition Unit2;
        public EconomyConfig Economy;
        public MatchConfig Config;
    }

    internal static class PrototypeTestFixture
    {
        public const float Dt = 1f / 30f;

        public static PrototypeData Create()
        {
            PartDefinition part1 = CreatePart("Деталь1", new Color(0.95f, 0.55f, 0.20f));
            PartDefinition part2 = CreatePart("Деталь2", new Color(0.25f, 0.80f, 0.95f));
            PartDefinition part3 = CreatePart("Деталь3", new Color(0.70f, 0.40f, 0.95f));

            UnitDefinition unit1 = CreateUnit("Юнит1", 0.55f, Color.white);
            UnitDefinition unit2 = CreateUnit("Юнит2", 0.7f, new Color(0.35f, 0.90f, 0.45f));

            BuildingDefinition baseBuilding = CreateBuilding("Base", BuildingCategory.Base, 0f, 0f, 1500f);
            baseBuilding.production = new ProductionDefinition
            {
                kind = ProductionKind.OreIncome,
                orePerSecond = 3f
            };

            var factory = CreateBuilding("Factory", BuildingCategory.Factory, 50f, 0f, 300f);
            factory.production = new ProductionDefinition
            {
                kind = ProductionKind.Factory,
                factoryRecipes = new[]
                {
                    new FactoryRecipe { outputPart = part1, orePerSecond = 1f, partsPerSecond = 1f },
                    new FactoryRecipe { outputPart = part2, orePerSecond = 1f, partsPerSecond = 1f },
                    new FactoryRecipe { outputPart = part3, orePerSecond = 1f, partsPerSecond = 1f }
                }
            };

            var barracks = CreateBuilding("Barracks", BuildingCategory.Barracks, 60f, 0f, 400f);
            barracks.production = new ProductionDefinition
            {
                kind = ProductionKind.Barracks,
                unitRecipes = new[]
                {
                    new UnitRecipe { unit = unit1, part = part1, partCost = 2f, durationSeconds = 3f },
                    new UnitRecipe { unit = unit2, part = part2, partCost = 2f, durationSeconds = 3f }
                }
            };

            BuildingDefinition tower = CreateBuilding("Tower", BuildingCategory.Defense, 40f, 0f, 130f);
            tower.isArmed = true;
            tower.weapon = new WeaponDefinition { damage = 20f, range = 4f, cooldownSeconds = 0.5f };

            var economy = ScriptableObject.CreateInstance<EconomyConfig>();
            economy.startingOre = 100f;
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
            config.parts = new[] { part1, part2, part3 };
            config.units = new[] { unit1, unit2 };
            config.unit = unit1;

            return new PrototypeData
            {
                Base = baseBuilding,
                Factory = factory,
                Barracks = barracks,
                Tower = tower,
                Part1 = part1,
                Part2 = part2,
                Part3 = part3,
                Unit1 = unit1,
                Unit2 = unit2,
                Economy = economy,
                Config = config
            };
        }

        static PartDefinition CreatePart(string name, Color color)
        {
            var part = ScriptableObject.CreateInstance<PartDefinition>();
            part.displayName = name;
            part.color = color;
            return part;
        }

        static UnitDefinition CreateUnit(string name, float size, Color color)
        {
            var unit = ScriptableObject.CreateInstance<UnitDefinition>();
            unit.displayName = name;
            unit.maxHp = 80f;
            unit.moveSpeed = 1.5f;
            unit.radius = 0.3f;
            unit.weapon = new WeaponDefinition { damage = 8f, range = 2.5f, cooldownSeconds = 0.7f };
            unit.visual = new VisualDefinition
            {
                shape = VisualShape.Sphere,
                size = new Vector3(size, size, size),
                color = color
            };
            return unit;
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
