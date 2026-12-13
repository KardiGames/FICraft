using FICraft.Data;
using FICraft.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace FICraft.Tests
{
    public sealed class CombatTests
    {
        PrototypeData _data;
        MatchSimulation _match;

        [SetUp]
        public void SetUp()
        {
            _data = PrototypeTestFixture.Create();
            _match = new MatchSimulation(_data.Config);
        }

        [Test]
        public void UnitMovesTowardEnemyBase()
        {
            var match = new MatchSimulation(_data.Config);
            match.Players[0].AddPart(_data.Part1, 10f);

            Assert.That(match.TryPlace(0, _data.Barracks, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            PrototypeTestFixture.Advance(match, 3.1f);

            Assert.That(match.Units.Count, Is.EqualTo(1));
            Unit unit = match.Units[0];
            Vector2 start = unit.Position;
            float startDistanceSq = (match.EnemyBaseCenter(0) - start).sqrMagnitude;

            PrototypeTestFixture.Advance(match, 1.5f);

            float endDistanceSq = (match.EnemyBaseCenter(0) - unit.Position).sqrMagnitude;
            Assert.That(endDistanceSq, Is.LessThan(startDistanceSq - 0.5f));
        }

        [Test]
        public void UnitStopsAndFiresAtRange()
        {
            Unit enemy = _match.SpawnUnitAt(1, new Vector2(10f, 10f));
            Unit player = _match.SpawnUnitAt(0, new Vector2(12f, 10f));

            _match.Tick(PrototypeTestFixture.Dt);

            Assert.That(enemy.Hp, Is.EqualTo(72f).Within(0.01f));
            Assert.That(player.Position.x, Is.EqualTo(12f).Within(0.001f));
        }

        [Test]
        public void EnemyUnitTargetsTowerInRange()
        {
            Assert.That(_match.TryPlace(0, _data.Tower, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            Unit enemy = _match.SpawnUnitAt(1, new Vector2(8f, 5f));

            _match.Tick(PrototypeTestFixture.Dt);

            Assert.That(enemy.TargetBuilding, Is.Not.Null);
            Assert.That(enemy.TargetBuilding.Definition.category, Is.EqualTo(BuildingCategory.Defense));
        }

        [Test]
        public void UnitTargetsEnemyUnitOverBuilding()
        {
            Assert.That(_match.TryPlace(0, _data.Tower, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            Unit enemy = _match.SpawnUnitAt(1, new Vector2(7f, 5f));
            Unit player = _match.SpawnUnitAt(0, new Vector2(8f, 5f));

            _match.Tick(PrototypeTestFixture.Dt);

            Assert.That(enemy.TargetUnit, Is.EqualTo(player));
        }

        [Test]
        public void TowerKillsSmallGroup()
        {
            Assert.That(_match.TryPlace(0, _data.Tower, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            Building tower = PrototypeTestFixture.LastBuilding(_match);

            Unit first = _match.SpawnUnitAt(1, new Vector2(8f, 5f));
            Unit second = _match.SpawnUnitAt(1, new Vector2(8f, 6f));

            PrototypeTestFixture.Advance(_match, 6f);

            Assert.That(first.IsAlive, Is.False);
            Assert.That(second.IsAlive, Is.False);
            Assert.That(tower.IsAlive, Is.True);
            Assert.That(tower.Hp, Is.GreaterThan(0f));
        }

        [Test]
        public void TowerDiesWhileStoppingThreeUnits()
        {
            Assert.That(_match.TryPlace(0, _data.Tower, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            Building tower = PrototypeTestFixture.LastBuilding(_match);

            Unit first = _match.SpawnUnitAt(1, new Vector2(8f, 5f));
            Unit second = _match.SpawnUnitAt(1, new Vector2(8f, 6f));
            Unit third = _match.SpawnUnitAt(1, new Vector2(7f, 6f));

            PrototypeTestFixture.Advance(_match, 7f);

            int survivors = (first.IsAlive ? 1 : 0) + (second.IsAlive ? 1 : 0) + (third.IsAlive ? 1 : 0);
            Assert.That(tower.IsAlive, Is.False);
            Assert.That(survivors, Is.EqualTo(1));
        }

        [Test]
        public void DestroyedBarracksReleasesUnitReservation()
        {
            _data.Config.unitCap = 1;
            var match = new MatchSimulation(_data.Config);
            match.Players[0].AddPart(_data.Part1, 10f);

            Assert.That(match.TryPlace(0, _data.Barracks, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            match.Tick(PrototypeTestFixture.Dt);

            Assert.That(match.Players[0].ReservedUnits, Is.EqualTo(1));

            Building barracks = PrototypeTestFixture.LastBuilding(match);
            barracks.ApplyDamage(10000f);
            match.Tick(PrototypeTestFixture.Dt);

            Assert.That(match.Players[0].ReservedUnits, Is.EqualTo(0));
            Assert.That(match.Players[0].Units, Is.EqualTo(0));
            Assert.That(barracks.IsAlive, Is.False);
        }

        [Test]
        public void UnarmedBuildingDoesNotShoot()
        {
            Assert.That(_match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            Unit enemy = _match.SpawnUnitAt(1, new Vector2(8f, 5f));

            _match.Tick(PrototypeTestFixture.Dt);

            Assert.That(enemy.Hp, Is.EqualTo(80f).Within(0.001f));
        }

        [Test]
        public void DestroyingEnemyBaseWinsMatch()
        {
            Building enemyBase = _match.GetBase(1);
            Assert.That(enemyBase, Is.Not.Null);

            enemyBase.ApplyDamage(10000f);
            _match.Tick(PrototypeTestFixture.Dt);

            Assert.That(_match.Result, Is.EqualTo(MatchResult.PlayerWon));
            Assert.That(_match.GetBase(1), Is.Null);
        }

        [Test]
        public void DebugSpawnCreatesEnemyUnits()
        {
            _match.DebugSpawnUnits(1, 5);

            Assert.That(_match.Units.Count, Is.EqualTo(5));
            Assert.That(_match.Players[1].Units, Is.EqualTo(5));
        }
    }
}
