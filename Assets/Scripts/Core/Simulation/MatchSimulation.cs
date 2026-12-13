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
        public event Action<Unit> UnitDestroyed;
        public event Action<Building> BuildingDestroyed;
        public event Action<Vector2, Vector2> ShotFired;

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

            TargetingSystem.Tick(this);
            MovementSystem.Tick(this, dt);
            CombatSystem.Tick(this, dt);

            RemoveDead();
            UpdateResult();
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

        public bool SelectProduction(int ownerId, Building building, int index)
        {
            if (building == null || !building.IsAlive || building.OwnerId != ownerId)
                return false;
            if (Result != MatchResult.InProgress)
                return false;

            ProductionDefinition production = building.Definition.production;
            if (production == null)
                return false;

            int count = 0;
            if (production.kind == ProductionKind.Factory && production.factoryRecipes != null)
                count = production.factoryRecipes.Length;
            else if (production.kind == ProductionKind.Barracks && production.unitRecipes != null)
                count = production.unitRecipes.Length;

            if (index < 0 || index >= count)
                return false;

            building.SelectProduction(index);
            return true;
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

        public Unit SpawnUnitAt(int ownerId, Vector2 position, UnitDefinition definition = null)
        {
            definition = definition != null ? definition : Config.unit;
            if (Result != MatchResult.InProgress || definition == null)
                return null;

            var unit = new Unit(definition, ownerId, position);
            _units.Add(unit);
            _players[ownerId].RegisterUnit();
            UnitSpawned?.Invoke(unit);
            return unit;
        }

        public void DebugSpawnUnits(int ownerId, int count)
        {
            if (Result != MatchResult.InProgress || count <= 0)
                return;

            Vector2 origin = BaseCenter(ownerId);
            Vector2 toward = BaseCenter(1 - ownerId) - origin;
            if (toward.sqrMagnitude < 0.0001f)
                toward = Vector2.up;
            else
                toward.Normalize();

            var side = new Vector2(-toward.y, toward.x);
            for (int i = 0; i < count; i++)
            {
                float offset = (i - (count - 1) * 0.5f) * 0.45f;
                SpawnUnitAt(ownerId, origin + toward * 1.2f + side * offset);
            }
        }

        internal void RaiseShot(Vector2 from, Vector2 to)
        {
            ShotFired?.Invoke(from, to);
        }

        void SpawnUnitFrom(Building producer, UnitDefinition definition)
        {
            PlayerEconomy economy = _players[producer.OwnerId];
            economy.ReleaseUnitReservation();

            if (definition == null)
                return;

            Vector2 origin = Grid.CellCenter(producer.Cell);
            Vector2 direction = EnemyBaseCenter(producer.OwnerId) - origin;
            if (direction.sqrMagnitude < 0.0001f)
                direction = Vector2.up;
            else
                direction.Normalize();

            float distance = 0.5f + definition.radius + 0.05f;
            SpawnUnitAt(producer.OwnerId, origin + direction * distance, definition);
        }

        void RemoveDead()
        {
            for (int i = _units.Count - 1; i >= 0; i--)
            {
                Unit unit = _units[i];
                if (unit.IsAlive)
                    continue;

                _units.RemoveAt(i);
                _players[unit.OwnerId].UnregisterUnit();
                UnitDestroyed?.Invoke(unit);
            }

            for (int i = _buildings.Count - 1; i >= 0; i--)
            {
                Building building = _buildings[i];
                if (building.IsAlive)
                    continue;

                if (building.IsProducing
                    && building.Definition.production != null
                    && building.Definition.production.kind == ProductionKind.Barracks)
                {
                    _players[building.OwnerId].ReleaseUnitReservation();
                }

                Grid.Release(building);
                _buildings.RemoveAt(i);
                BuildingDestroyed?.Invoke(building);
            }
        }

        void UpdateResult()
        {
            if (Result != MatchResult.InProgress)
                return;

            if (GetBase(1) == null)
                Result = MatchResult.PlayerWon;
            else if (GetBase(0) == null)
                Result = MatchResult.PlayerLost;
        }
    }
}
