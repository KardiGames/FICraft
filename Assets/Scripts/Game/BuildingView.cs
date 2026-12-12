using FICraft.Simulation;
using UnityEngine;

namespace FICraft.Game
{
    public sealed class BuildingView : MonoBehaviour
    {
        Building _building;
        Color _teamColor;
        Material _material;
        float _progress = -1f;

        public void Initialize(Building building, Color teamColor)
        {
            _building = building;
            _teamColor = teamColor;

            var renderer = GetComponentInChildren<Renderer>();
            if (renderer != null)
                _material = renderer.material;
        }

        void Update()
        {
            if (_building == null)
                return;

            float progress = 1f;
            if (!_building.IsCompleted)
            {
                float buildTime = _building.Definition.buildTime;
                progress = buildTime > 0.0001f
                    ? 1f - Mathf.Clamp01(_building.ConstructionRemaining / buildTime)
                    : 1f;
            }

            if (!Mathf.Approximately(progress, _progress))
            {
                _progress = progress;
                float scale = Mathf.Lerp(0.55f, 1f, progress);
                transform.localScale = new Vector3(scale, scale, scale);
            }

            Color color = _building.IsCompleted ? _teamColor : PrimitiveFactory.ConstructionColor;
            PrimitiveFactory.SetColor(_material, color);
        }
    }
}
