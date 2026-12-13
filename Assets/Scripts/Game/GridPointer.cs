using UnityEngine;
using UnityEngine.EventSystems;

namespace FICraft.Game
{
    public static class GridPointer
    {
        public static bool TryGetCell(Camera camera, int mapSize, Vector2 screenPosition, out Vector2Int cell)
        {
            cell = default;
            if (camera == null)
                return false;

            Ray ray = camera.ScreenPointToRay(screenPosition);
            var ground = new Plane(Vector3.up, Vector3.zero);
            if (!ground.Raycast(ray, out float distance))
                return false;

            Vector3 point = ray.GetPoint(distance);
            int x = Mathf.RoundToInt(point.x);
            int z = Mathf.RoundToInt(point.z);
            if (x < 0 || z < 0 || x >= mapSize || z >= mapSize)
                return false;

            cell = new Vector2Int(x, z);
            return true;
        }

        public static bool IsPointerOverUi()
        {
            return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        }
    }
}
