using FICraft.Data;
using FICraft.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FICraft.Game
{
    public sealed class SelectionController : MonoBehaviour
    {
        MatchSimulation _simulation;
        MatchConfig _config;
        HudOverlay _hud;
        BuildController _build;
        Camera _camera;
        Building _selected;
        GameObject _highlight;

        public Building SelectedBuilding => _selected;

        public void Initialize(MatchSimulation simulation, MatchConfig config, HudOverlay hud, BuildController build)
        {
            _simulation = simulation;
            _config = config;
            _hud = hud;
            _build = build;
            _camera = Camera.main;
            CreateHighlight();
        }

        void Update()
        {
            if (_selected != null && !_selected.IsAlive)
                Select(null);

            if (_build != null && _build.Selected != null)
            {
                if (_selected != null)
                    Select(null);
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
                return;

            if (mouse.rightButton.wasPressedThisFrame || IsEscapePressed())
            {
                Select(null);
                return;
            }

            if (!mouse.leftButton.wasPressedThisFrame || GridPointer.IsPointerOverUi())
                return;

            if (!GridPointer.TryGetCell(_camera, _config.mapSize, mouse.position.ReadValue(), out Vector2Int cell))
            {
                Select(null);
                return;
            }

            Building occupant = _simulation.Grid.GetOccupant(cell);
            if (occupant != null && occupant.OwnerId == 0 && occupant.IsAlive)
                Select(occupant);
            else
                Select(null);
        }

        void Select(Building building)
        {
            if (ReferenceEquals(_selected, building))
                return;

            _selected = building;

            if (_hud != null)
                _hud.ShowBuilding(building);

            if (_highlight != null)
            {
                _highlight.SetActive(building != null);
                if (building != null)
                    _highlight.transform.position = new Vector3(building.Cell.x, 0.02f, building.Cell.y);
            }
        }

        static bool IsEscapePressed()
        {
            Keyboard keyboard = Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
        }

        void CreateHighlight()
        {
            _highlight = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _highlight.name = "SelectionHighlight";
            _highlight.transform.SetParent(transform, false);
            _highlight.transform.localScale = new Vector3(0.98f, 0.02f, 0.98f);

            Collider collider = _highlight.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);

            var renderer = _highlight.GetComponent<Renderer>();
            renderer.material = PrimitiveFactory.CreateUnlitMaterial(new Color(1f, 0.85f, 0.25f));
            _highlight.SetActive(false);
        }
    }
}
