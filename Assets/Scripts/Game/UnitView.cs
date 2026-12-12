using FICraft.Simulation;
using UnityEngine;

namespace FICraft.Game
{
    public sealed class UnitView : MonoBehaviour
    {
        Unit _unit;
        Vector2 _offset;

        public void Initialize(Unit unit, Color color)
        {
            _unit = unit;
            _offset = Random.insideUnitCircle * 0.18f;

            PrimitiveFactory.CreateVisual(transform, unit.Definition.visual, color, "Mesh");
            UpdatePosition();
        }

        void Update()
        {
            if (_unit == null)
                return;

            UpdatePosition();
        }

        void UpdatePosition()
        {
            Vector2 position = _unit.Position + _offset;
            transform.position = new Vector3(position.x, 0f, position.y);
        }
    }
}
