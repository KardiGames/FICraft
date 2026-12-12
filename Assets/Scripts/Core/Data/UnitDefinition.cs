using UnityEngine;

namespace FICraft.Data
{
    [CreateAssetMenu(menuName = "FICraft/Unit Definition", fileName = "UnitDefinition", order = 1)]
    public sealed class UnitDefinition : ScriptableObject
    {
        public string displayName = "Unit";
        public float maxHp = 80f;
        public float moveSpeed = 1.5f;
        public float radius = 0.3f;
        public WeaponDefinition weapon = new WeaponDefinition();
        public VisualDefinition visual = new VisualDefinition();
    }
}
