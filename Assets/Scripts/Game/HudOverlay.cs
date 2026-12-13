using System;
using System.Collections.Generic;
using FICraft.Data;
using FICraft.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FICraft.Game
{
    public sealed class HudOverlay : MonoBehaviour
    {
        static readonly Color PanelColor = new Color(0.07f, 0.08f, 0.10f, 0.90f);
        static readonly Color ButtonColor = new Color(0.17f, 0.21f, 0.27f, 1f);
        static readonly Color SelectedButtonColor = new Color(0.22f, 0.45f, 0.68f, 1f);
        static readonly Color TextColor = new Color(0.92f, 0.94f, 0.97f, 1f);
        static readonly Color MutedTextColor = new Color(0.65f, 0.70f, 0.76f, 1f);

        MatchSimulation _simulation;
        MatchConfig _config;
        BuildController _build;
        MatchRunner _runner;

        TMP_FontAsset _font;
        RectTransform _root;
        Camera _camera;
        RectTransform _healthLayer;
        readonly List<HealthBar> _healthBars = new List<HealthBar>();

        TextMeshProUGUI _oreText;
        TextMeshProUGUI _unitsText;
        TextMeshProUGUI _baseText;
        TextMeshProUGUI _enemyBaseText;
        TextMeshProUGUI _speedText;
        readonly List<TextMeshProUGUI> _partTexts = new List<TextMeshProUGUI>();

        RectTransform _messagePanel;
        TextMeshProUGUI _messageText;

        RectTransform _buildingPanel;
        TextMeshProUGUI _buildingTitle;
        TextMeshProUGUI _buildingInfo;
        RectTransform _buildingRecipes;
        Building _shownBuilding;

        RectTransform _resultPanel;
        TextMeshProUGUI _resultTitle;
        MatchResult _shownResult = (MatchResult)(-1);

        float _refreshTimer;

        sealed class HealthBar
        {
            public RectTransform Root;
            public Image Fill;
        }

        public void Initialize(MatchSimulation simulation, MatchConfig config)
        {
            _simulation = simulation;
            _config = config;
            _camera = Camera.main;
            LoadFontAsset();

            EnsureEventSystem();
            BuildCanvas();
            BuildHealthBars();
            BuildInfoPanel();
            BuildMessagePanel();
            BuildSpeedPanel();
            BuildBuildingPanel();
            BuildResultPanel();
            RefreshInfo();
        }

        public void Bind(BuildController build, MatchRunner runner)
        {
            _build = build;
            _runner = runner;
            BuildPalette();
        }

        public void ShowBuilding(Building building)
        {
            _shownBuilding = building;

            if (building == null)
            {
                _buildingPanel.gameObject.SetActive(false);
                return;
            }

            RebuildBuildingPanel();
        }

        void Update()
        {
            if (_simulation == null)
                return;

            HandleHotkeys();

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer <= 0f)
            {
                _refreshTimer = 0.1f;
                RefreshInfo();
            }

            UpdateResult();
            UpdateHealthBars();
        }

        void HandleHotkeys()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || _runner == null)
                return;

            if (keyboard.spaceKey.wasPressedThisFrame)
                _runner.IsPaused = !_runner.IsPaused;

            if (keyboard.tabKey.wasPressedThisFrame)
                _runner.CycleSpeed();
        }

        void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                EventSystem.current.sendNavigationEvents = false;
                return;
            }

            var eventSystem = new GameObject(
                "EventSystem",
                typeof(EventSystem),
                typeof(InputSystemUIInputModule));

            var module = eventSystem.GetComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();

            var system = eventSystem.GetComponent<EventSystem>();
            system.sendNavigationEvents = false;
        }

        void BuildCanvas()
        {
            var canvasObject = new GameObject(
                "HUD",
                typeof(Canvas),
                typeof(CanvasScaler),
                typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            scaler.scaleFactor = 1f;

            _root = canvasObject.GetComponent<RectTransform>();
        }

        void BuildHealthBars()
        {
            _healthLayer = CreateRect(
                "HealthBars",
                _root,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero);
            _healthLayer.SetAsFirstSibling();

            for (int i = 0; i < 64; i++)
            {
                RectTransform root = CreateRect(
                    "Bar" + i,
                    _healthLayer,
                    Vector2.zero,
                    Vector2.zero,
                    new Vector2(0.5f, 0.5f),
                    Vector2.zero,
                    new Vector2(40f, 6f));

                var background = root.gameObject.AddComponent<Image>();
                background.color = new Color(0f, 0f, 0f, 0.78f);
                background.raycastTarget = false;

                RectTransform fillRect = CreateRect(
                    "Fill",
                    root,
                    new Vector2(0f, 0f),
                    new Vector2(0f, 1f),
                    new Vector2(0f, 0.5f),
                    new Vector2(1f, 0f),
                    new Vector2(38f, 4f));

                var fill = fillRect.gameObject.AddComponent<Image>();
                fill.color = Color.white;
                fill.raycastTarget = false;

                root.gameObject.SetActive(false);
                _healthBars.Add(new HealthBar { Root = root, Fill = fill });
            }
        }

        void UpdateHealthBars()
        {
            if (_healthBars.Count == 0 || _camera == null || _simulation == null)
                return;

            int index = 0;

            for (int i = 0; i < _simulation.Units.Count; i++)
            {
                Unit unit = _simulation.Units[i];
                if (!unit.IsAlive || unit.Hp >= unit.Definition.maxHp)
                    continue;

                PlaceBar(
                    ref index,
                    new Vector3(unit.Position.x, 0.75f, unit.Position.y),
                    unit.Hp / unit.Definition.maxHp,
                    36f,
                    5f,
                    PrimitiveFactory.TeamColor(unit.OwnerId));
            }

            for (int i = 0; i < _simulation.Buildings.Count; i++)
            {
                Building building = _simulation.Buildings[i];
                if (!building.IsAlive)
                    continue;

                bool selected = ReferenceEquals(building, _shownBuilding);
                if (building.Hp >= building.Definition.maxHp && !selected)
                    continue;

                float height = building.Definition.visual != null ? building.Definition.visual.size.y : 1f;
                float width = building.Definition.category == BuildingCategory.Base ? 90f : 64f;

                PlaceBar(
                    ref index,
                    new Vector3(building.Cell.x, height + 0.3f, building.Cell.y),
                    building.Hp / building.Definition.maxHp,
                    width,
                    7f,
                    PrimitiveFactory.TeamColor(building.OwnerId));
            }

            for (int i = index; i < _healthBars.Count; i++)
                _healthBars[i].Root.gameObject.SetActive(false);
        }

        void PlaceBar(ref int index, Vector3 worldPosition, float fraction, float width, float height, Color color)
        {
            if (index >= _healthBars.Count)
                return;

            Vector3 screen = _camera.WorldToScreenPoint(worldPosition);
            if (screen.z <= 0f
                || screen.x < -80f || screen.x > Screen.width + 80f
                || screen.y < -80f || screen.y > Screen.height + 80f)
            {
                return;
            }

            HealthBar bar = _healthBars[index++];
            bar.Root.gameObject.SetActive(true);
            bar.Root.position = screen;
            bar.Root.sizeDelta = new Vector2(width, height);
            bar.Fill.rectTransform.sizeDelta = new Vector2(
                Mathf.Max(0f, (width - 2f) * Mathf.Clamp01(fraction)),
                Mathf.Max(1f, height - 2f));
            bar.Fill.color = color;
        }

        void BuildInfoPanel()
        {
            RectTransform panel = CreatePanel(
                "InfoPanel",
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(20f, -20f),
                new Vector2(560f, 230f));

            _oreText = AddText(
                CreateTopRect(panel, "Ore", 12f, -10f, 520f, 28f),
                "Руда: 0",
                19,
                TextAlignmentOptions.MidlineLeft,
                TextColor);
            _oreText.fontStyle = FontStyles.Bold;

            _partTexts.Clear();
            if (_config.parts != null)
            {
                for (int i = 0; i < _config.parts.Length; i++)
                {
                    PartDefinition part = _config.parts[i];
                    Color color = part != null ? Color.Lerp(part.color, Color.white, 0.35f) : TextColor;
                    TextMeshProUGUI text = AddText(
                        CreateTopRect(panel, "Part" + i, 12f, -42f - i * 28f, 520f, 26f),
                        "Деталь: 0",
                        16,
                        TextAlignmentOptions.MidlineLeft,
                        color);
                    _partTexts.Add(text);
                }
            }

            _unitsText = AddText(
                CreateTopRect(panel, "Units", 12f, -134f, 520f, 24f),
                "Юниты: 0/30",
                16,
                TextAlignmentOptions.MidlineLeft,
                TextColor);

            _baseText = AddText(
                CreateTopRect(panel, "Base", 12f, -160f, 520f, 24f),
                "База: 0/0",
                15,
                TextAlignmentOptions.MidlineLeft,
                MutedTextColor);

            _enemyBaseText = AddText(
                CreateTopRect(panel, "EnemyBase", 12f, -186f, 520f, 24f),
                "База врага: 0/0",
                15,
                TextAlignmentOptions.MidlineLeft,
                MutedTextColor);
        }

        void BuildPalette()
        {
            RectTransform panel = CreatePanel(
                "BuildPalette",
                Vector2.zero,
                Vector2.zero,
                Vector2.zero,
                new Vector2(20f, 20f),
                new Vector2(620f, 160f));

            TextMeshProUGUI title = AddText(
                CreateTopRect(panel, "Title", 12f, -8f, 400f, 24f),
                "Постройки",
                17,
                TextAlignmentOptions.MidlineLeft,
                TextColor);
            title.fontStyle = FontStyles.Bold;

            BuildingDefinition[] definitions = _config.buildableBuildings;
            if (definitions != null)
            {
                for (int i = 0; i < definitions.Length; i++)
                {
                    BuildingDefinition definition = definitions[i];
                    if (definition == null)
                        continue;

                    BuildingDefinition captured = definition;
                    CreateButton(
                        panel,
                        "Build" + i,
                        $"{i + 1}. {definition.displayName}\n{definition.cost:0} руды · {definition.buildTime:0.#} с",
                        Vector2.zero,
                        new Vector2(12f + i * 198f, 34f),
                        new Vector2(188f, 96f),
                        ButtonColor,
                        () => _build?.Select(captured));
                }
            }

            AddText(
                CreateTopRect(panel, "Hint", 12f, 132f, 590f, 20f),
                "ЛКМ — поставить/выбрать · ПКМ/Esc — отмена",
                13,
                TextAlignmentOptions.MidlineLeft,
                MutedTextColor);
        }

        void BuildMessagePanel()
        {
            _messagePanel = CreatePanel(
                "MessagePanel",
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 192f),
                new Vector2(760f, 38f));

            RectTransform textRect = CreateRect(
                "Message",
                _messagePanel,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero);
            textRect.offsetMin = new Vector2(8f, 2f);
            textRect.offsetMax = new Vector2(-8f, -2f);

            _messageText = AddText(textRect, string.Empty, 15, TextAlignmentOptions.Center, TextColor);
            _messagePanel.gameObject.SetActive(false);
        }

        void BuildSpeedPanel()
        {
            RectTransform panel = CreatePanel(
                "SpeedPanel",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-20f, -20f),
                new Vector2(300f, 160f));

            _speedText = AddText(
                CreateTopRect(panel, "Speed", 12f, -8f, 270f, 26f),
                "1x",
                18,
                TextAlignmentOptions.MidlineLeft,
                TextColor);
            _speedText.fontStyle = FontStyles.Bold;

            AddText(
                CreateTopRect(panel, "Keys", 12f, -36f, 270f, 20f),
                "Space — пауза, Tab — скорость",
                12,
                TextAlignmentOptions.MidlineLeft,
                MutedTextColor);

            CreateButton(panel, "Pause", "Пауза", Vector2.zero, new Vector2(12f, 64f), new Vector2(84f, 38f), ButtonColor,
                () => { if (_runner != null) _runner.IsPaused = !_runner.IsPaused; });
            CreateButton(panel, "1x", "1x", Vector2.zero, new Vector2(102f, 64f), new Vector2(56f, 38f), ButtonColor,
                () => _runner?.SetSpeed(1f));
            CreateButton(panel, "2x", "2x", Vector2.zero, new Vector2(162f, 64f), new Vector2(56f, 38f), ButtonColor,
                () => _runner?.SetSpeed(2f));
            CreateButton(panel, "4x", "4x", Vector2.zero, new Vector2(222f, 64f), new Vector2(56f, 38f), ButtonColor,
                () => _runner?.SetSpeed(4f));

            CreateButton(panel, "Debug", "DEBUG: +5 врагов", Vector2.zero, new Vector2(12f, 18f), new Vector2(266f, 36f),
                new Color(0.35f, 0.22f, 0.18f, 1f),
                () => _simulation?.DebugSpawnUnits(1, 5));
        }

        void BuildBuildingPanel()
        {
            _buildingPanel = CreatePanel(
                "BuildingPanel",
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-20f, -200f),
                new Vector2(360f, 400f));

            _buildingTitle = AddText(
                CreateTopRect(_buildingPanel, "Title", 12f, -10f, 336f, 30f),
                "Здание",
                20,
                TextAlignmentOptions.MidlineLeft,
                TextColor);
            _buildingTitle.fontStyle = FontStyles.Bold;

            _buildingInfo = AddText(
                CreateTopRect(_buildingPanel, "Info", 12f, -42f, 336f, 50f),
                string.Empty,
                14,
                TextAlignmentOptions.TopLeft,
                MutedTextColor);

            _buildingRecipes = CreateRect(
                "Recipes",
                _buildingPanel,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(12f, -96f),
                new Vector2(336f, 290f));

            _buildingPanel.gameObject.SetActive(false);
        }

        void BuildResultPanel()
        {
            _resultPanel = CreatePanel(
                "ResultPanel",
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(520f, 220f));

            RectTransform titleRect = CreateRect(
                "Title",
                _resultPanel,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -30f),
                new Vector2(0f, 60f));

            _resultTitle = AddText(titleRect, string.Empty, 38, TextAlignmentOptions.Center, TextColor);
            _resultTitle.fontStyle = FontStyles.Bold;

            CreateButton(
                _resultPanel,
                "Restart",
                "Рестарт",
                new Vector2(0.5f, 0f),
                new Vector2(0f, 30f),
                new Vector2(200f, 48f),
                SelectedButtonColor,
                () => SceneManager.LoadScene(SceneManager.GetActiveScene().name),
                20);

            _resultPanel.gameObject.SetActive(false);
        }

        void RefreshInfo()
        {
            if (_simulation == null || _oreText == null)
                return;

            PlayerEconomy player = _simulation.Players[0];
            _oreText.text = $"Руда: {player.Ore:0}";

            if (_config.parts != null)
            {
                int count = Mathf.Min(_config.parts.Length, _partTexts.Count);
                for (int i = 0; i < count; i++)
                {
                    PartDefinition part = _config.parts[i];
                    if (part == null)
                        continue;
                    _partTexts[i].text = $"{part.displayName}: {player.GetPart(part):0}";
                }
            }

            _unitsText.text = $"Юниты: {player.TotalUnitSlots}/{_config.unitCap}";

            Building baseBuilding = _simulation.GetBase(0);
            _baseText.text = baseBuilding != null
                ? $"База: {baseBuilding.Hp:0}/{baseBuilding.Definition.maxHp:0}"
                : "База уничтожена";

            Building enemyBase = _simulation.GetBase(1);
            _enemyBaseText.text = enemyBase != null
                ? $"База врага: {enemyBase.Hp:0}/{enemyBase.Definition.maxHp:0}"
                : "База врага уничтожена";

            _speedText.text = _runner == null
                ? "-"
                : _runner.IsPaused ? "Пауза" : $"{_runner.SpeedMultiplier:0}x";

            string message = _build != null ? _build.CurrentMessage : string.Empty;
            bool showMessage = !string.IsNullOrEmpty(message);
            if (_messagePanel.gameObject.activeSelf != showMessage)
                _messagePanel.gameObject.SetActive(showMessage);
            if (showMessage)
                _messageText.text = message;

            if (_shownBuilding != null)
                RefreshBuildingInfo();
        }

        void RefreshBuildingInfo()
        {
            if (_shownBuilding == null || _buildingInfo == null)
                return;

            string info = $"HP: {_shownBuilding.Hp:0}/{_shownBuilding.Definition.maxHp:0}";
            ProductionDefinition production = _shownBuilding.Definition.production;

            if (_shownBuilding.Definition.isArmed && _shownBuilding.Definition.weapon != null)
            {
                WeaponDefinition weapon = _shownBuilding.Definition.weapon;
                info += $"\nУрон: {weapon.damage:0} · радиус: {weapon.range:0.#}";
            }
            else if (production != null && production.kind == ProductionKind.OreIncome)
            {
                info += $"\nДоход: {production.orePerSecond:0.#} руды/с";
            }

            _buildingInfo.text = info;
        }

        void RebuildBuildingPanel()
        {
            ClearChildren(_buildingRecipes);

            if (_shownBuilding == null || !_shownBuilding.IsAlive)
            {
                _buildingPanel.gameObject.SetActive(false);
                return;
            }

            _buildingPanel.gameObject.SetActive(true);
            _buildingTitle.text = _shownBuilding.Definition.displayName;
            RefreshBuildingInfo();

            ProductionDefinition production = _shownBuilding.Definition.production;
            if (production == null)
                return;

            Building building = _shownBuilding;

            if (production.kind == ProductionKind.Barracks && production.unitRecipes != null)
            {
                for (int i = 0; i < production.unitRecipes.Length; i++)
                {
                    UnitRecipe recipe = production.unitRecipes[i];
                    if (recipe == null || recipe.unit == null)
                        continue;

                    bool selected = i == building.SelectedProductionIndex;
                    string partName = recipe.part != null ? recipe.part.displayName : "?";
                    string label =
                        $"{(selected ? "▶ " : string.Empty)}{recipe.unit.displayName}\n{recipe.partCost:0} {partName} · {recipe.durationSeconds:0.#} c";
                    int index = i;
                    CreateButton(
                        _buildingRecipes,
                        "Recipe" + i,
                        label,
                        new Vector2(0f, 1f),
                        new Vector2(0f, -i * 70f),
                        new Vector2(336f, 64f),
                        selected ? SelectedButtonColor : ButtonColor,
                        () =>
                        {
                            _simulation.SelectProduction(0, building, index);
                            RebuildBuildingPanel();
                        });
                }
            }
            else if (production.kind == ProductionKind.Factory && production.factoryRecipes != null)
            {
                for (int i = 0; i < production.factoryRecipes.Length; i++)
                {
                    FactoryRecipe recipe = production.factoryRecipes[i];
                    if (recipe == null || recipe.outputPart == null)
                        continue;

                    bool selected = i == building.SelectedProductionIndex;
                    string label =
                        $"{(selected ? "▶ " : string.Empty)}{recipe.outputPart.displayName}\n{recipe.orePerSecond:0.#} руды/с";
                    int index = i;
                    CreateButton(
                        _buildingRecipes,
                        "Recipe" + i,
                        label,
                        new Vector2(0f, 1f),
                        new Vector2(0f, -i * 70f),
                        new Vector2(336f, 64f),
                        selected ? SelectedButtonColor : ButtonColor,
                        () =>
                        {
                            _simulation.SelectProduction(0, building, index);
                            RebuildBuildingPanel();
                        });
                }
            }
        }

        void UpdateResult()
        {
            bool over = _simulation.Result != MatchResult.InProgress;
            if (_resultPanel.gameObject.activeSelf != over)
                _resultPanel.gameObject.SetActive(over);

            if (!over)
                return;

            _resultPanel.SetAsLastSibling();

            if (_shownResult != _simulation.Result)
            {
                _shownResult = _simulation.Result;
                _resultTitle.text = _simulation.Result == MatchResult.PlayerWon ? "ПОБЕДА" : "ПОРАЖЕНИЕ";
            }
        }

        RectTransform CreatePanel(
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 position,
            Vector2 size)
        {
            RectTransform rect = CreateRect(name, _root, anchorMin, anchorMax, pivot, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = PanelColor;
            return rect;
        }

        RectTransform CreateTopRect(Transform parent, string name, float x, float y, float width, float height)
        {
            return CreateRect(
                name,
                parent,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(x, y),
                new Vector2(width, height));
        }

        static RectTransform CreateRect(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 position,
            Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        Button CreateButton(
            RectTransform parent,
            string name,
            string label,
            Vector2 anchor,
            Vector2 position,
            Vector2 size,
            Color color,
            Action onClick,
            int fontSize = 14)
        {
            RectTransform rect = CreateRect(name, parent, anchor, anchor, anchor, position, size);

            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            if (onClick != null)
                button.onClick.AddListener(() => onClick());

            RectTransform labelRect = CreateRect(
                "Label",
                rect,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero);
            labelRect.offsetMin = new Vector2(6f, 4f);
            labelRect.offsetMax = new Vector2(-6f, -4f);

            AddText(labelRect, label, fontSize, TextAlignmentOptions.Center, TextColor);
            return button;
        }

        TextMeshProUGUI AddText(RectTransform rect, string value, int fontSize, TextAlignmentOptions alignment, Color color)
        {
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = _font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = color;
            text.text = value;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.overflowMode = TextOverflowModes.Overflow;
            return text;
        }

        static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
        }

        void LoadFontAsset()
        {
            _font = Resources.Load<TMP_FontAsset>("FICraftUiFont");
            if (_font == null)
                _font = TMP_Settings.defaultFontAsset;

            if (_font != null)
            {
                _font.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                _font.isMultiAtlasTexturesEnabled = true;
            }
        }
    }
}
