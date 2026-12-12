using FICraft.Data;
using FICraft.Simulation;
using UnityEngine;

namespace FICraft.Game
{
    public sealed class HudOverlay : MonoBehaviour
    {
        MatchSimulation _simulation;
        BuildController _build;
        MatchConfig _config;
        Rect _infoRect;
        Rect _paletteRect;

        public void Initialize(MatchSimulation simulation, BuildController build, MatchConfig config)
        {
            _simulation = simulation;
            _build = build;
            _config = config;

            _infoRect = new Rect(10f, 10f, 700f, 70f);
            _paletteRect = new Rect(10f, Screen.height - 130f, 30f + config.buildableBuildings.Length * 170f, 120f);
        }

        public bool IsPointerOverHud(Vector2 screenPosition)
        {
            var guiPoint = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
            return _infoRect.Contains(guiPoint) || _paletteRect.Contains(guiPoint);
        }

        void OnGUI()
        {
            if (_simulation == null || _config == null)
                return;

            DrawInfo();
            DrawPalette();
            DrawMessage();
        }

        void DrawInfo()
        {
            PlayerEconomy player = _simulation.Players[0];
            Building baseBuilding = _simulation.GetBase(0);

            string resources =
                $"Руда: {player.Ore:0}    Детали: {player.Parts:0}    Юниты: {player.TotalUnitSlots}/{_config.unitCap}";
            string baseInfo = baseBuilding != null
                ? $"База: {baseBuilding.Hp:0}/{baseBuilding.Definition.maxHp:0}"
                : "База уничтожена";

            _infoRect = new Rect(10f, 10f, 700f, 70f);
            GUI.Box(_infoRect, resources + "\n" + baseInfo);
        }

        void DrawPalette()
        {
            BuildingDefinition[] definitions = _config.buildableBuildings;
            _paletteRect = new Rect(10f, Screen.height - 130f, 30f + definitions.Length * 170f, 120f);
            GUI.Box(_paletteRect, "Постройки");

            for (int i = 0; i < definitions.Length; i++)
            {
                BuildingDefinition definition = definitions[i];
                var buttonRect = new Rect(
                    _paletteRect.x + 10f + i * 170f,
                    _paletteRect.y + 28f,
                    160f,
                    44f);

                string label =
                    $"{i + 1}. {definition.displayName}\n{definition.cost:0} руды, {definition.buildTime:0.#} с";

                if (GUI.Button(buttonRect, label))
                    _build.Select(definition);
            }

            GUI.Label(
                new Rect(_paletteRect.x + 10f, _paletteRect.y + 78f, _paletteRect.width - 20f, 30f),
                "ЛКМ — поставить, ПКМ/Esc — отмена");
        }

        void DrawMessage()
        {
            string message = _build != null ? _build.CurrentMessage : string.Empty;
            if (string.IsNullOrEmpty(message))
                return;

            var rect = new Rect(Screen.width * 0.5f - 320f, Screen.height - 200f, 640f, 40f);
            GUI.Box(rect, message);
        }
    }
}
