using FICraft.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace FICraft.Tests
{
    public sealed class BuildRulesTests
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
        public void CheckPlacementDoesNotSpendOre()
        {
            Assert.That(
                _match.CheckPlacement(0, _data.Factory, new Vector2Int(6, 5)),
                Is.EqualTo(PlacementResult.Success));
            Assert.That(_match.Players[0].Ore, Is.EqualTo(100f).Within(0.001f));
        }

        [Test]
        public void PlacementRequiresAdjacencyToCompletedBuilding()
        {
            Assert.That(
                _match.TryPlace(0, _data.Factory, new Vector2Int(10, 10)),
                Is.EqualTo(PlacementResult.NotAdjacent));
            Assert.That(
                _match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)),
                Is.EqualTo(PlacementResult.Success));
        }

        [Test]
        public void DiagonalNeighbourCountsAsAdjacent()
        {
            Assert.That(
                _match.TryPlace(0, _data.Factory, new Vector2Int(6, 6)),
                Is.EqualTo(PlacementResult.Success));
        }

        [Test]
        public void PlacementRejectsOccupiedCell()
        {
            Assert.That(
                _match.TryPlace(0, _data.Factory, new Vector2Int(5, 5)),
                Is.EqualTo(PlacementResult.Occupied));
        }

        [Test]
        public void PlacementRejectsCellOutsideMap()
        {
            Assert.That(
                _match.TryPlace(0, _data.Factory, new Vector2Int(-1, 5)),
                Is.EqualTo(PlacementResult.OutOfBounds));
        }

        [Test]
        public void PlacementChargesOre()
        {
            Assert.That(_match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));

            Assert.That(_match.Players[0].Ore, Is.EqualTo(50f).Within(0.001f));
        }

        [Test]
        public void PlacementFailsWithoutOre()
        {
            _data.Economy.startingOre = 10f;
            var match = new MatchSimulation(_data.Config);
            int buildingsBefore = match.Buildings.Count;

            Assert.That(
                match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)),
                Is.EqualTo(PlacementResult.NotEnoughOre));
            Assert.That(match.Buildings.Count, Is.EqualTo(buildingsBefore));
        }

        [Test]
        public void ConstructionDoesNotExtendBuildNetwork()
        {
            _data.Factory.buildTime = 4f;

            Assert.That(_match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            Assert.That(
                _match.TryPlace(0, _data.Factory, new Vector2Int(7, 5)),
                Is.EqualTo(PlacementResult.NotAdjacent));

            PrototypeTestFixture.Advance(_match, 4f);

            Assert.That(
                _match.TryPlace(0, _data.Factory, new Vector2Int(7, 5)),
                Is.EqualTo(PlacementResult.Success));
        }

        [Test]
        public void CannotBuildNextToEnemyBase()
        {
            Assert.That(
                _match.TryPlace(0, _data.Factory, new Vector2Int(18, 18)),
                Is.EqualTo(PlacementResult.NotAdjacent));
        }
    }
}
