using FICraft.Data;
using FICraft.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FICraft.Game
{
    public sealed class BuildController : MonoBehaviour
    {
        MatchSimulation _simulation;
        MatchConfig _config;
        Camera _camera;

        BuildingDefinition _selected;
        GameObject _ghost;
        Material _ghostMaterial;
        GameObject _highlight;
        Material _highlightMaterial;

        string _message;
        float _messageUntil;

        public BuildingDefinition Selected => _selected;
        public string CurrentMessage => Time.time <= _messageUntil ? _message : string.Empty;

        public void Initialize(MatchSimulation simulation, MatchConfig config)
        {
            _simulation = simulation;
            _config = config;
            _camera = Camera.main;

            if (_camera == null)
                Debug.LogError("BuildController: no camera tagged MainCamera.", this);

            CreateHighlight();
        }

        public void Select(BuildingDefinition definition)
        {
            _selected = definition;
            RebuildGhost();

            if (definition == null)
                SetMessage(string.Empty);
            else
                SetMessage($"Выбрано: {definition.displayName}. ЛКМ — поставить, ПКМ/Esc — отмена.");
        }

        public void Cancel()
        {
            _selected = null;
            RebuildGhost();
            HideHelpers();
            SetMessage(string.Empty);
        }

        void Update()
        {
            HandleHotkeys();

            if (_selected == null || _camera == null)
            {
                HideHelpers();
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
                return;

            if (mouse.rightButton.wasPressedThisFrame || IsEscapePressed())
            {
                Cancel();
                return;
            }

            if (GridPointer.IsPointerOverUi())
            {
                HideHelpers();
                return;
            }

            if (!GridPointer.TryGetCell(_camera, _config.mapSize, mouse.position.ReadValue(), out Vector2Int cell))
            {
                HideHelpers();
                return;
            }

            PlacementResult check = _simulation.CheckPlacement(0, _selected, cell);
            bool valid = check == PlacementResult.Success;
            ShowHelpers(cell, valid);

            if (!mouse.leftButton.wasPressedThisFrame)
                return;

            PlacementResult placed = _simulation.TryPlace(0, _selected, cell);
            if (placed == PlacementResult.Success)
                SetMessage($"Построено: {_selected.displayName}");
            else
                SetMessage(Describe(placed));
        }

        void HandleHotkeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            BuildingDefinition[] definitions = _config.buildableBuildings;
            if (definitions == null)
                return;

            for (int i = 0; i < definitions.Length && i < 9; i++)
            {
                if (WasNumberPressed(keyboard, i + 1))
                {
                    Select(definitions[i]);
                    return;
                }
            }
        }

        static bool WasNumberPressed(Keyboard keyboard, int number)
        {
            switch (number)
            {
                case 1: return keyboard.digit1Key.wasPressedThisFrame;
                case 2: return keyboard.digit2Key.wasPressedThisFrame;
                case 3: return keyboard.digit3Key.wasPressedThisFrame;
                case 4: return keyboard.digit4Key.wasPressedThisFrame;
                case 5: return keyboard.digit5Key.wasPressedThisFrame;
                case 6: return keyboard.digit6Key.wasPressedThisFrame;
                case 7: return keyboard.digit7Key.wasPressedThisFrame;
                case 8: return keyboard.digit8Key.wasPressedThisFrame;
                case 9: return keyboard.digit9Key.wasPressedThisFrame;
                default: return false;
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
            _highlight.name = "CellHighlight";
            _highlight.transform.SetParent(transform, false);
            _highlight.transform.localScale = new Vector3(0.92f, 0.02f, 0.92f);

            Collider collider = _highlight.GetComponent<Collider>();
            if (collider != null)
                Destroy(collider);

            var renderer = _highlight.GetComponent<Renderer>();
            renderer.material = PrimitiveFactory.CreateUnlitMaterial(PrimitiveFactory.ValidColor);
            _highlightMaterial = renderer.material;
            _highlight.SetActive(false);
        }

        void RebuildGhost()
        {
            if (_ghost != null)
                Destroy(_ghost);

            _ghost = null;
            _ghostMaterial = null;

            if (_selected == null)
                return;

            _ghost = new GameObject("BuildGhost");
            _ghost.transform.SetParent(transform, false);
            PrimitiveFactory.CreateVisual(_ghost.transform, _selected.visual, PrimitiveFactory.ValidColor, "Mesh");

            var renderer = _ghost.GetComponentInChildren<Renderer>();
            if (renderer != null)
                _ghostMaterial = renderer.material;

            _ghost.SetActive(false);
        }

        void ShowHelpers(Vector2Int cell, bool valid)
        {
            Color color = valid ? PrimitiveFactory.ValidColor : PrimitiveFactory.InvalidColor;

            if (_highlight != null)
            {
                _highlight.SetActive(true);
                _highlight.transform.position = new Vector3(cell.x, 0.02f, cell.y);
                PrimitiveFactory.SetColor(_highlightMaterial, color);
            }

            if (_ghost != null)
            {
                _ghost.SetActive(true);
                _ghost.transform.position = new Vector3(cell.x, 0f, cell.y);
                PrimitiveFactory.SetColor(_ghostMaterial, color);
            }
        }

        void HideHelpers()
        {
            if (_highlight != null)
                _highlight.SetActive(false);
            if (_ghost != null)
                _ghost.SetActive(false);
        }

        void SetMessage(string message)
        {
            _message = message;
            _messageUntil = Time.time + 2.5f;
        }

        static string Describe(PlacementResult result)
        {
            switch (result)
            {
                case PlacementResult.Success:
                    return "Построено.";
                case PlacementResult.NotAdjacent:
                    return "Строить можно только рядом с достроенными зданиями.";
                case PlacementResult.Occupied:
                    return "Клетка занята.";
                case PlacementResult.OutOfBounds:
                    return "Вне карты.";
                case PlacementResult.NotEnoughOre:
                    return "Не хватает руды.";
                case PlacementResult.MatchOver:
                    return "Матч окончен.";
                default:
                    return "Нельзя построить здесь.";
            }
        }
    }
}
