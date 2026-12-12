using System;
using System.Collections.Generic;
using FICraft.Data;
using UnityEngine;

namespace FICraft.Simulation
{
    public enum MatchResult
    {
        InProgress,
        PlayerWon,
        PlayerLost
    }

    public enum PlacementResult
    {
        Success,
        MatchOver,
        OutOfBounds,
        Occupied,
        NotAdjacent,
        NotEnoughOre
    }

    public sealed class MatchSimulation
    {
        readonly List<Building> _buildings = new List<Building>();
        readonly List<Unit> _units = new List<Unit>();
        readonly PlayerEconomy[] _players;

        public MatchConfig Config { get; }
        public GridMap Grid { get; }
        public IReadOnlyList<Building> Buildings => _buildings;
        public IReadOnlyList<Unit> Units => _units;
        public IReadOnlyList<PlayerEconomy> Players => _players;
        public MatchResult Result { get; private set; } = MatchResult.InProgress;

        public event Action<Building> BuildingPlaced;
        public event Action<Unit> UnitSpawned;

        public MatchSimulation(MatchConfig config)
        {
            Config = config ?? throw new ArgumentNullException(nameof(config));
            if (config.economy == null)
                throw new ArgumentException("MatchConfig.economy is not assigned.", nameof(config));
            if (config.baseBuilding == null)
                throw new ArgumentException("MatchConfig.baseBuilding is not assigned.", nameof(config));

            Grid = new GridMap(config.mapSize);
            _players = new[]
            {
                new PlayerEconomy(config.economy),
                new PlayerEconomy(config.economy)
            };

            SpawnBase(0, config.playerBaseCell);
            SpawnBase(1, config.enemyBaseCell);
        }

        void SpawnBase(int ownerId, Vector2Int cell)
        {
            if (!Grid.IsInside(cell))
                throw new ArgumentException("Base cell is outside the map: " + cell);
            if (!Grid.IsFree(cell))
                throw new ArgumentException("Base cell is already occupied: " + cell);

            var baseBuilding = new Building(Config.baseBuilding, ownerId, cell);
            Grid.Occupy(baseBuilding);
            _buildings.Add(baseBuilding);
            BuildingPlaced?.Invoke(baseBuilding);
        }

        public void Tick(float dt)
        {
            if (Result != MatchResult.InProgress || dt <= 0f)
                return;

            for (int i = 0; i < _buildings.Count; i++)
                _buildings[i].TickConstruction(dt);

            for (int i = 0; i < _buildings.Count; i++)
            {
                Building building = _buildings[i];
                if (!building.IsAlive)
                    continue;

                ProductionSystem.Tick(
                    building,
                    _players[building.OwnerId],
                    Config.unitCap,
                    SpawnUnitFrom,
                    dt);
            }
        }

        public PlacementResult CheckPlacement(int ownerId, BuildingDefinition definition, Vector2Int cell)
        {
            if (definition == null)
                throw new ArgumentNullException(nameof(definition));
            if (Result != MatchResult.InProgress)
                return PlacementResult.MatchOver;
            if (!Grid.IsInside(cell))
                return PlacementResult.OutOfBounds;
            if (!Grid.IsFree(cell))
                return PlacementResult.Occupied;
            if (!BuildRules.IsAdjacentToCompleted(cell, ownerId, _buildings))
                return PlacementResult.NotAdjacent;
            if (!_players[ownerId].CanAffordOre(definition.cost))
                return PlacementResult.NotEnoughOre;
            return PlacementResult.Success;
        }

        public PlacementResult TryPlace(int ownerId, BuildingDefinition definition, Vector2Int cell)
        {
            PlacementResult check = CheckPlacement(ownerId, definition, cell);
            if (check != PlacementResult.Success)
                return check;

            if (!_players[ownerId].TrySpendOre(definition.cost))
                return PlacementResult.NotEnoughOre;

            var building = new Building(definition, ownerId, cell);
            Grid.Occupy(building);
            _buildings.Add(building);
            BuildingPlaced?.Invoke(building);
            return PlacementResult.Success;
        }

        public Building GetBase(int ownerId)
        {
            for (int i = 0; i < _buildings.Count; i++)
            {
                Building building = _buildings[i];
                if (building.OwnerId == ownerId && building.Definition.category == BuildingCategory.Base)
                    return building;
            }

            return null;
        }

        public Vector2 BaseCenter(int ownerId)
        {
            Vector2Int cell = ownerId == 0 ? Config.playerBaseCell : Config.enemyBaseCell;
            return Grid.CellCenter(cell);
        }

        public Vector2 EnemyBaseCenter(int ownerId)
        {
            return BaseCenter(ownerId == 0 ? 1 : 0);
        }

        void SpawnUnitFrom(Building producer)
        {
            PlayerEconomy economy = _players[producer.OwnerId];
            economy.ReleaseUnitReservation();

            UnitDefinition definition = Config.unit;
            if (definition == null)
                return;

            Vector2 origin = Grid.CellCenter(producer.Cell);
            Vector2 direction = EnemyBaseCenter(producer.OwnerId) - origin;
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector2.up;
            else
                direction.Normalize();

            float distance = 0.5f + definition.radius + 0.05f;
            var unit = new Unit(definition, producer.OwnerId, origin + direction * distance);
            _units.Add(unit);
            economy.RegisterUnit();
            UnitSpawned?.Invoke(unit);
        }
    }
}
