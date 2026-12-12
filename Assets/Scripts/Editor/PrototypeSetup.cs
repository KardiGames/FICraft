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

            EconomyConfig economy = LoadOrCreate<EconomyConfig>(
                DataFolder + "/EconomyConfig.asset",
                asset =>
                {
                    asset.startingOre = 100f;
                    asset.startingParts = 0f;
                    asset.oreCap = 9999f;
                    asset.partsCap = 9999f;
                });

            BuildingDefinition baseBuilding = LoadOrCreate<BuildingDefinition>(
                DataFolder + "/BaseBuilding.asset",
                asset =>
                {
                    asset.displayName = "База";
                    asset.category = BuildingCategory.Base;
                    asset.cost = 0f;
                    asset.buildTime = 0f;
                    asset.maxHp = 1500f;
                    asset.production = new ProductionDefinition
                    {
                        kind = ProductionKind.Continuous,
                        input = ResourceKind.None,
                        output = ResourceKind.Ore,
                        outputPerSecond = 3f
                    };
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
                    asset.production = new ProductionDefinition
                    {
                        kind = ProductionKind.Continuous,
                        input = ResourceKind.Ore,
                        inputPerSecond = 1f,
                        output = ResourceKind.Parts,
                        outputPerSecond = 1f
                    };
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
                    asset.production = new ProductionDefinition
                    {
                        kind = ProductionKind.Batch,
                        input = ResourceKind.Parts,
                        batchInputAmount = 2f,
                        output = ResourceKind.Unit,
                        batchOutputAmount = 1f,
                        batchDurationSeconds = 3f
                    };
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
                    asset.maxHp = 500f;
                    asset.weapon = new WeaponDefinition { damage = 20f, range = 4f, cooldownSeconds = 0.5f };
                    asset.visual = Visual(VisualShape.Capsule, new Vector3(0.5f, 1.5f, 0.5f));
                });

            UnitDefinition unit = LoadOrCreate<UnitDefinition>(
                DataFolder + "/Unit.asset",
                asset =>
                {
                    asset.displayName = "Боец";
                    asset.maxHp = 80f;
                    asset.moveSpeed = 1.5f;
                    asset.radius = 0.3f;
                    asset.weapon = new WeaponDefinition { damage = 8f, range = 2.5f, cooldownSeconds = 0.7f };
                    asset.visual = Visual(VisualShape.Sphere, new Vector3(0.55f, 0.55f, 0.55f));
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

            bool dirty = false;
            if (match.economy == null) { match.economy = economy; dirty = true; }
            if (match.baseBuilding == null) { match.baseBuilding = baseBuilding; dirty = true; }
            if (match.unit == null) { match.unit = unit; dirty = true; }
            if (match.buildableBuildings == null || match.buildableBuildings.Length == 0)
            {
                match.buildableBuildings = new[] { factory, barracks, tower };
                dirty = true;
            }

            if (dirty)
            {
                EditorUtility.SetDirty(match);
                AssetDatabase.SaveAssets();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            ConfigureScene();
            AssetDatabase.SaveAssets();
            Validate();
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
                && fresh.buildableBuildings.Length > 0;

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
