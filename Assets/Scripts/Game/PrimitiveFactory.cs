using FICraft.Data;
using UnityEngine;

namespace FICraft.Game
{
    public static class PrimitiveFactory
    {
        public static readonly Color PlayerColor = new Color(0.16f, 0.55f, 0.95f);
        public static readonly Color EnemyColor = new Color(0.90f, 0.28f, 0.22f);
        public static readonly Color ConstructionColor = new Color(0.55f, 0.55f, 0.55f);
        public static readonly Color ValidColor = new Color(0.20f, 0.85f, 0.40f);
        public static readonly Color InvalidColor = new Color(0.90f, 0.20f, 0.20f);

        public static Color TeamColor(int ownerId)
        {
            return ownerId == 0 ? PlayerColor : EnemyColor;
        }

        public static GameObject CreateVisual(Transform parent, VisualDefinition definition, Color color, string name)
        {
            PrimitiveType primitive = ToPrimitive(definition.shape);
            GameObject visual = GameObject.CreatePrimitive(primitive);
            visual.name = name;
            visual.transform.SetParent(parent, false);

            Collider collider = visual.GetComponent<Collider>();
            if (collider != null)
                Object.Destroy(collider);

            Vector3 size = definition.size;
            if (size.x <= 0f || size.y <= 0f || size.z <= 0f)
                size = Vector3.one;

            Vector3 scale = size;
            if (primitive == PrimitiveType.Cylinder || primitive == PrimitiveType.Capsule)
                scale = new Vector3(size.x, size.y * 0.5f, size.z);

            visual.transform.localScale = scale;
            visual.transform.localPosition = definition.offset + Vector3.up * (size.y * 0.5f);

            var renderer = visual.GetComponent<Renderer>();
            renderer.material = CreateLitMaterial(color);
            return visual;
        }

        public static Material CreateLitMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader);
            SetColor(material, color);
            return material;
        }

        public static Material CreateUnlitMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");

            var material = new Material(shader);
            SetColor(material, color);
            return material;
        }

        public static void SetColor(Material material, Color color)
        {
            if (material == null)
                return;

            if (material.HasProperty("_BaseColor"))
                material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Color"))
                material.SetColor("_Color", color);
        }

        static PrimitiveType ToPrimitive(VisualShape shape)
        {
            switch (shape)
            {
                case VisualShape.Cylinder:
                    return PrimitiveType.Cylinder;
                case VisualShape.Capsule:
                    return PrimitiveType.Capsule;
                case VisualShape.Sphere:
                    return PrimitiveType.Sphere;
                default:
                    return PrimitiveType.Cube;
            }
        }
    }
}
