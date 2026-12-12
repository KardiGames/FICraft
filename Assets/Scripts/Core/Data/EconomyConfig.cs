using UnityEngine;

namespace FICraft.Data
{
    [CreateAssetMenu(menuName = "FICraft/Economy Config", fileName = "EconomyConfig", order = 2)]
    public sealed class EconomyConfig : ScriptableObject
    {
        public float startingOre = 100f;
        public float startingParts;
        public float oreCap = 9999f;
        public float partsCap = 9999f;
    }
}
