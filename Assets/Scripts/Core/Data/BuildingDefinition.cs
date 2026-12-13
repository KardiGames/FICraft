using System;
using UnityEngine;

namespace FICraft.Data
{
    public enum BuildingCategory
    {
        Base,
        Factory,
        Barracks,
        Defense
    }

    public enum ProductionKind
    {
        None,
        OreIncome,
        Factory,
        Barracks
    }

    public enum VisualShape
    {
        Cube,
        Cylinder,
        Capsule,
        Sphere
    }

    [Serializable]
    public sealed class FactoryRecipe
    {
        public PartDefinition outputPart;
        public float orePerSecond = 1f;
        public float partsPerSecond = 1f;
    }

    [Serializable]
    public sealed class UnitRecipe
    {
        public UnitDefinition unit;
        public PartDefinition part;
        public float partCost = 2f;
        public float durationSeconds = 3f;
    }

    [Serializable]
    public sealed class ProductionDefinition
    {
        public ProductionKind kind = ProductionKind.None;
        public float orePerSecond = 3f;
        public FactoryRecipe[] factoryRecipes = new FactoryRecipe[0];
        public UnitRecipe[] unitRecipes = new UnitRecipe[0];
    }

    [Serializable]
    public sealed class WeaponDefinition
    {
        public float damage = 8f;
        public float range = 2.5f;
        public float cooldownSeconds = 0.7f;
    }

    [Serializable]
    public sealed class VisualDefinition
    {
        public VisualShape shape = VisualShape.Cube;
        public Vector3 size = Vector3.one;
        public Color color = Color.white;
        public Vector3 offset = Vector3.zero;
    }

    [CreateAssetMenu(menuName = "FICraft/Building Definition", fileName = "BuildingDefinition", order = 0)]
    public sealed class BuildingDefinition : ScriptableObject
    {
        public string displayName = "Building";
        public BuildingCategory category = BuildingCategory.Factory;
        public float cost = 50f;
        public float buildTime = 3f;
        public float maxHp = 300f;
        public Vector2Int footprint = Vector2Int.one;
        public ProductionDefinition production = new ProductionDefinition();
        public bool isArmed;
        public WeaponDefinition weapon;
        public VisualDefinition visual = new VisualDefinition();
    }
}
