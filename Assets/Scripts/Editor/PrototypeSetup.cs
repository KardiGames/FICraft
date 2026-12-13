using System;
using System.IO;
using FICraft.Data;
using FICraft.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FICraft.EditorTools
{
    public static class PrototypeSetup
    {
        const string DataFolder = "Assets/Settings/Prototype";
        const string ScenePath = "Assets/Scenes/SampleScene.unity";
        const string MatchConfigPath = DataFolder + "/MatchConfig.asset";

        [MenuItem("FICraft/Setup Prototype Scene")]
        public static void Setup()
        {
            EnsureFolder(DataFolder);
            TmpSetup.CreateUiFont();

            EconomyConfig economy = LoadOrCreate<EconomyConfig>(
                DataFolder + "/EconomyConfig.asset",
                asset =>
                {
                    asset.startingOre = 100f;
                    asset.oreCap = 9999f;
                    asset.partsCap = 9999f;
                });

            PartDefinition part1 = LoadOrCreate<PartDefinition>(
                DataFolder + "/Part1.asset",
                asset => ConfigurePart(asset, "Деталь1", new Color(0.95f, 0.55f, 0.20f)));

            PartDefinition part2 = LoadOrCreate<PartDefinition>(
                DataFolder + "/Part2.asset",
                asset => ConfigurePart(asset, "Деталь2", new Color(0.25f, 0.80f, 0.95f)));

            PartDefinition part3 = LoadOrCreate<PartDefinition>(
                DataFolder + "/Part3.asset",
                asset => ConfigurePart(asset, "Деталь3", new Color(0.70f, 0.40f, 0.95f)));

            UnitDefinition unit1 = LoadOrCreate<UnitDefinition>(
                DataFolder + "/Unit.asset",
                asset => ConfigureUnit(asset, "Юнит1"));

            UnitDefinition unit2 = LoadOrCreate<UnitDefinition>(
                DataFolder + "/Unit2.asset",
                asset => ConfigureUnit(asset, "Юнит2"));

            if (unit2.visual == null)
                unit2.visual = new VisualDefinition();
            unit2.visual.size = new Vector3(0.7f, 0.7f, 0.7f);
            unit2.visual.color = new Color(0.35f, 0.90f, 0.45f);

            BuildingDefinition baseBuilding = LoadOrCreate<BuildingDefinition>(
                DataFolder + "/BaseBuilding.asset",
                asset =>
                {
                    asset.displayName = "База";
                    asset.category = BuildingCategory.Base;
                    asset.cost = 0f;
                    asset.buildTime = 0f;
                    asset.maxHp = 1500f;
                    asset.visual = Visual(VisualShape.Cube, new Vector3(0.95f, 1f, 0.95f));
                });

            BuildingDefinition factory = LoadOrCreate<BuildingDefinition>(
                DataFolder + "/Factory.asset",
                asset =>
                {
                    asset.displayName = "Завод";
                    asset.category = BuildingCategory.Factory;
                    asset.cost = 50f;
                    asset.buildTime = 4f;
                    asset.maxHp = 300f;
                    asset.visual = Visual(VisualShape.Cylinder, new Vector3(0.8f, 0.9f, 0.8f));
                });

            BuildingDefinition barracks = LoadOrCreate<BuildingDefinition>(
                DataFolder + "/Barracks.asset",
                asset =>
                {
                    asset.displayName = "Бараки";
                    asset.category = BuildingCategory.Barracks;
                    asset.cost = 60f;
                    asset.buildTime = 3f;
                    asset.maxHp = 400f;
                    asset.visual = Visual(VisualShape.Cube, new Vector3(0.8f, 0.8f, 0.8f));
                });

            BuildingDefinition tower = LoadOrCreate<BuildingDefinition>(
                DataFolder + "/Tower.asset",
                asset =>
                {
                    asset.displayName = "Башня";
                    asset.category = BuildingCategory.Defense;
                    asset.cost = 40f;
                    asset.buildTime = 2f;
                    asset.maxHp = 130f;
                    asset.visual = Visual(VisualShape.Capsule, new Vector3(0.5f, 1.5f, 0.5f));
                });

            MatchConfig match = LoadOrCreate<MatchConfig>(
                MatchConfigPath,
                asset =>
                {
                    asset.mapSize = 25;
                    asset.playerBaseCell = new Vector2Int(5, 5);
                    asset.enemyBaseCell = new Vector2Int(19, 19);
                    asset.unitCap = 30;
                    asset.tickRate = 30f;
                });

            if (unit1.displayName == "Боец" || unit1.displayName == "Unit" || string.IsNullOrEmpty(unit1.displayName))
                unit1.displayName = "Юнит1";

            EnsureBaseProduction(baseBuilding);
            EnsureFactoryProduction(factory, part1, part2, part3);
            EnsureBarracksProduction(barracks, unit1, unit2, part1, part2);

            baseBuilding.isArmed = false;
            factory.isArmed = false;
            barracks.isArmed = false;
            tower.isArmed = true;
            if (tower.weapon == null)
                tower.weapon = new WeaponDefinition { damage = 20f, range = 4f, cooldownSeconds = 0.5f };

            if (match.economy == null) match.economy = economy;
            if (match.baseBuilding == null) match.baseBuilding = baseBuilding;
            if (match.unit == null) match.unit = unit1;
            if (match.buildableBuildings == null || match.buildableBuildings.Length == 0)
                match.buildableBuildings = new[] { factory, barracks, tower };
            if (match.parts == null || match.parts.Length == 0)
                match.parts = new[] { part1, part2, part3 };
            if (match.units == null || match.units.Length == 0)
                match.units = new[] { unit1, unit2 };

            EditorUtility.SetDirty(economy);
            EditorUtility.SetDirty(part1);
            EditorUtility.SetDirty(part2);
            EditorUtility.SetDirty(part3);
            EditorUtility.SetDirty(unit1);
            EditorUtility.SetDirty(unit2);
            EditorUtility.SetDirty(baseBuilding);
            EditorUtility.SetDirty(factory);
            EditorUtility.SetDirty(barracks);
            EditorUtility.SetDirty(tower);
            EditorUtility.SetDirty(match);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            ConfigureScene();
            AssetDatabase.SaveAssets();
            Validate();
        }

        static void EnsureBaseProduction(BuildingDefinition definition)
        {
            if (definition.production != null && definition.production.kind == ProductionKind.OreIncome)
                return;

            definition.production = new ProductionDefinition
            {
                kind = ProductionKind.OreIncome,
                orePerSecond = 3f
            };
        }

        static void EnsureFactoryProduction(
            BuildingDefinition definition,
            PartDefinition part1,
            PartDefinition part2,
            PartDefinition part3)
        {
            if (definition.production != null
                && definition.production.kind == ProductionKind.Factory
                && definition.production.factoryRecipes != null
                && definition.production.factoryRecipes.Length > 0)
            {
                return;
            }

            definition.production = new ProductionDefinition
            {
                kind = ProductionKind.Factory,
                factoryRecipes = new[]
                {
                    new FactoryRecipe { outputPart = part1, orePerSecond = 1f, partsPerSecond = 1f },
                    new FactoryRecipe { outputPart = part2, orePerSecond = 1f, partsPerSecond = 1f },
                    new FactoryRecipe { outputPart = part3, orePerSecond = 1f, partsPerSecond = 1f }
                }
            };
        }

        static void EnsureBarracksProduction(
            BuildingDefinition definition,
            UnitDefinition unit1,
            UnitDefinition unit2,
            PartDefinition part1,
            PartDefinition part2)
        {
            if (definition.production != null
                && definition.production.kind == ProductionKind.Barracks
                && definition.production.unitRecipes != null
                && definition.production.unitRecipes.Length > 0)
            {
                return;
            }

            definition.production = new ProductionDefinition
            {
                kind = ProductionKind.Barracks,
                unitRecipes = new[]
                {
                    new UnitRecipe { unit = unit1, part = part1, partCost = 2f, durationSeconds = 3f },
                    new UnitRecipe { unit = unit2, part = part2, partCost = 2f, durationSeconds = 3f }
                }
            };
        }

        static void ConfigurePart(PartDefinition part, string name, Color color)
        {
            part.displayName = name;
            part.color = color;
        }

        static void ConfigureUnit(UnitDefinition unit, string name)
        {
            unit.displayName = name;
            unit.maxHp = 80f;
            unit.moveSpeed = 1.5f;
            unit.radius = 0.3f;
            unit.weapon = new WeaponDefinition { damage = 8f, range = 2.5f, cooldownSeconds = 0.7f };
            unit.visual = Visual(VisualShape.Sphere, new Vector3(0.55f, 0.55f, 0.55f));
        }

        static void ConfigureScene()
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            MatchConfig match = AssetDatabase.LoadAssetAtPath<MatchConfig>(MatchConfigPath);
            if (match == null)
            {
                Debug.LogError("FICraft setup: MatchConfig asset not found at " + MatchConfigPath);
                return;
            }

            GameObject root = GameObject.Find("GameRoot");
            if (root == null)
                root = new GameObject("GameRoot");

            GameBootstrap bootstrap = root.GetComponent<GameBootstrap>();
            if (bootstrap == null)
                bootstrap = root.AddComponent<GameBootstrap>();

            var serialized = new SerializedObject(bootstrap);
            SerializedProperty configProperty = serialized.FindProperty("config");
            if (configProperty == null)
            {
                Debug.LogError("FICraft setup: GameBootstrap.config property not found.");
                return;
            }

            configProperty.objectReferenceValue = match;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bootstrap);

            Camera camera = Camera.main;
            if (camera != null)
                GameBootstrap.ConfigureCamera(camera, match.mapSize);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("FICraft setup: GameRoot and camera configured in SampleScene.");
        }

        static void Validate()
        {
            GameObject root = GameObject.Find("GameRoot");
            GameBootstrap bootstrap = root != null ? root.GetComponent<GameBootstrap>() : null;
            MatchConfig fresh = AssetDatabase.LoadAssetAtPath<MatchConfig>(MatchConfigPath);
            bool wired = false;

            if (bootstrap != null)
            {
                var serialized = new SerializedObject(bootstrap);
                SerializedProperty configProperty = serialized.FindProperty("config");
                UnityEngine.Object referenced = configProperty != null ? configProperty.objectReferenceValue : null;
                wired = referenced != null && AssetDatabase.GetAssetPath(referenced) == MatchConfigPath;
            }

            bool dataReady = fresh != null
                && fresh.economy != null
                && fresh.baseBuilding != null
                && fresh.unit != null
                && fresh.buildableBuildings != null
                && fresh.buildableBuildings.Length > 0
                && fresh.parts != null
                && fresh.parts.Length > 0
                && fresh.units != null
                && fresh.units.Length > 0;

            if (wired && dataReady)
                Debug.Log("FICraft setup OK: GameRoot wired, prototype data ready.");
            else
                Debug.LogError("FICraft setup FAILED: wired=" + wired + ", dataReady=" + dataReady + ".");
        }

        static T LoadOrCreate<T>(string path, Action<T> configure) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            asset = ScriptableObject.CreateInstance<T>();
            configure(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static VisualDefinition Visual(VisualShape shape, Vector3 size)
        {
            return new VisualDefinition
            {
                shape = shape,
                size = size,
                color = Color.white
            };
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = Path.GetDirectoryName(path);
            if (parent == null)
                return;

            parent = parent.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
