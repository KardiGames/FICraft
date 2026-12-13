using FICraft.Data;
using FICraft.Simulation;
using UnityEngine;

namespace FICraft.Game
{
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] MatchConfig config;

        public MatchSimulation Simulation { get; private set; }
        public MatchConfig Config => config;

        void Awake()
        {
            if (config == null)
            {
                Debug.LogError("GameBootstrap: MatchConfig is not assigned.", this);
                enabled = false;
                return;
            }

            Simulation = new MatchSimulation(config);
            ConfigureCamera(Camera.main, config.mapSize);

            var world = gameObject.AddComponent<WorldView>();
            world.Initialize(Simulation, config);

            var runner = gameObject.AddComponent<MatchRunner>();
            runner.Initialize(Simulation, config.tickRate);

            var hud = gameObject.AddComponent<HudOverlay>();
            hud.Initialize(Simulation, config);

            var build = gameObject.AddComponent<BuildController>();
            build.Initialize(Simulation, config);

            var selection = gameObject.AddComponent<SelectionController>();
            selection.Initialize(Simulation, config, hud, build);

            hud.Bind(build, runner);
        }

        public static void ConfigureCamera(Camera camera, int mapSize)
        {
            if (camera == null)
                return;

            float center = (mapSize - 1) * 0.5f;
            var target = new Vector3(center, 0f, center);

            camera.orthographic = true;
            camera.orthographicSize = Mathf.Max(12f, mapSize * 0.62f);
            camera.transform.rotation = Quaternion.Euler(60f, 0f, 0f);
            camera.transform.position = target - camera.transform.forward * 30f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.06f, 0.08f);
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
        }
    }
}
