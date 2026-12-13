using UnityEngine;

namespace FICraft.Data
{
    [CreateAssetMenu(menuName = "FICraft/Part Definition", fileName = "PartDefinition", order = 4)]
    public sealed class PartDefinition : ScriptableObject
    {
        public string displayName = "Деталь";
        public Color color = Color.white;
    }
}
