using System.Collections.Generic;
using FICraft.Data;
using FICraft.Simulation;
using UnityEngine;

namespace FICraft.Game
{
    public sealed class WorldView : MonoBehaviour
    {
        MatchSimulation _simulation;
        MatchConfig _config;
        TracerPool _tracers;
        readonly Dictionary<Building, BuildingView> _buildingViews = new Dictionary<Building, BuildingView>();
        readonly Dictionary<Unit, UnitView> _unitViews = new Dictionary<Unit, UnitView>();

        public void Initialize(MatchSimulation simulation, MatchConfig config)
        {
            _simulation = simulation;
            _config = config;

            BuildGround();

            var tracers = new GameObject("Tracers");
            tracers.transform.SetParent(transform, false);
            _tracers = tracers.AddComponent<TracerPool>();
            _tracers.Initialize(64);

            for (int i = 0; i < simulation.Buildings.Count; i++)
                CreateBuildingView(simulation.Buildings[i]);
            for (int i = 0; i < simulation.Units.Count; i++)
                CreateUnitView(simulation.Units[i]);

            simulation.BuildingPlaced += CreateBuildingView;
            simulation.UnitSpawned += CreateUnitView;
            simulation.BuildingDestroyed += OnBuildingDestroyed;
            simulation.UnitDestroyed += OnUnitDestroyed;
            simulation.ShotFired += _tracers.Show;
        }

        void OnDestroy()
        {
            if (_simulation == null)
                return;

            _simulation.BuildingPlaced -= CreateBuildingView;
            _simulation.UnitSpawned -= CreateUnitView;
            _simulation.BuildingDestroyed -= OnBuildingDestroyed;
            _simulation.UnitDestroyed -= OnUnitDestroyed;
            _simulation.ShotFired -= _tracers.Show;
        }

        void BuildGround()
        {
            int size = _config.mapSize;
            float center = (size - 1) * 0.5f;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(transform, false);
            ground.transform.position = new Vector3(center, 0f, center);
            ground.transform.localScale = new Vector3(size * 0.1f, 1f, size * 0.1f);

            Collider groundCollider = ground.GetComponent<Collider>();
            if (groundCollider != null)
                Destroy(groundCollider);

            ground.GetComponent<Renderer>().material =
                PrimitiveFactory.CreateLitMaterial(new Color(0.10f, 0.11f, 0.13f));

            var grid = new GameObject("Grid");
            grid.transform.SetParent(transform, false);

            var mesh = new Mesh { name = "GridMesh" };
            var vertices = new List<Vector3>();
            var indices = new List<int>();
            float min = -0.5f;
            float max = size - 0.5f;

            for (int i = 0; i <= size; i++)
            {
                float line = i - 0.5f;
                vertices.Add(new Vector3(line, 0.01f, min));
                vertices.Add(new Vector3(line, 0.01f, max));
                vertices.Add(new Vector3(min, 0.01f, line));
                vertices.Add(new Vector3(max, 0.01f, line));
            }

            for (int i = 0; i < vertices.Count; i++)
                indices.Add(i);

            mesh.SetVertices(vertices);
            mesh.SetIndices(indices.ToArray(), MeshTopology.Lines, 0);
            mesh.RecalculateBounds();

            grid.AddComponent<MeshFilter>().sharedMesh = mesh;
            grid.AddComponent<MeshRenderer>().material =
                PrimitiveFactory.CreateUnlitMaterial(new Color(0.24f, 0.27f, 0.32f));
        }

        void OnBuildingDestroyed(Building building)
        {
            if (_buildingViews.TryGetValue(building, out BuildingView view))
            {
                _buildingViews.Remove(building);
                if (view != null)
                    Destroy(view.gameObject);
            }
        }

        void OnUnitDestroyed(Unit unit)
        {
            if (_unitViews.TryGetValue(unit, out UnitView view))
            {
                _unitViews.Remove(unit);
                if (view != null)
                    Destroy(view.gameObject);
            }
        }

        void CreateBuildingView(Building building)
        {
            if (_buildingViews.ContainsKey(building))
                return;

            var root = new GameObject($"Building_{building.Definition.displayName}_{building.Cell.x}_{building.Cell.y}");
            root.transform.SetParent(transform, false);
            root.transform.position = new Vector3(building.Cell.x, 0f, building.Cell.y);

            PrimitiveFactory.CreateVisual(
                root.transform,
                building.Definition.visual,
                PrimitiveFactory.TeamColor(building.OwnerId),
                "Mesh");

            var view = root.AddComponent<BuildingView>();
            view.Initialize(building, PrimitiveFactory.TeamColor(building.OwnerId));
            _buildingViews.Add(building, view);
        }

        void CreateUnitView(Unit unit)
        {
            if (_unitViews.ContainsKey(unit))
                return;

            var root = new GameObject($"Unit_{unit.OwnerId}");
            root.transform.SetParent(transform, false);

            var view = root.AddComponent<UnitView>();
            Color teamColor = PrimitiveFactory.TeamColor(unit.OwnerId);
            Color visualColor = unit.Definition.visual != null ? unit.Definition.visual.color : Color.white;
            Color color = visualColor == Color.white ? teamColor : Color.Lerp(teamColor, visualColor, 0.5f);
            view.Initialize(unit, color);
            _unitViews.Add(unit, view);
        }
    }
}
