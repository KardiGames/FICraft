using UnityEngine;

namespace FICraft.Data
{
    [CreateAssetMenu(menuName = "FICraft/Match Config", fileName = "MatchConfig", order = 3)]
    public sealed class MatchConfig : ScriptableObject
    {
        public int mapSize = 25;
        public Vector2Int playerBaseCell = new Vector2Int(5, 5);
        public Vector2Int enemyBaseCell = new Vector2Int(19, 19);
        public int unitCap = 30;
        public float tickRate = 30f;
        public EconomyConfig economy;
        public BuildingDefinition baseBuilding;
        public BuildingDefinition[] buildableBuildings = new BuildingDefinition[0];
        public PartDefinition[] parts = new PartDefinition[0];
        public UnitDefinition[] units = new UnitDefinition[0];
        public UnitDefinition unit;
    }
}
