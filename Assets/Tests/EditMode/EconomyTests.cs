using FICraft.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace FICraft.Tests
{
    public sealed class EconomyTests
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
        public void BaseGeneratesOreForBothPlayers()
        {
            PrototypeTestFixture.Advance(_match, 10f);

            Assert.That(_match.Players[0].Ore, Is.EqualTo(130f).Within(0.05f));
            Assert.That(_match.Players[1].Ore, Is.EqualTo(130f).Within(0.05f));
        }

        [Test]
        public void OreIsCapped()
        {
            _data.Economy.oreCap = 110f;
            var match = new MatchSimulation(_data.Config);

            PrototypeTestFixture.Advance(match, 10f);

            Assert.That(match.Players[0].Ore, Is.EqualTo(110f).Within(0.05f));
        }

        [Test]
        public void FactoryTurnsOreIntoParts()
        {
            Assert.That(_match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));

            PrototypeTestFixture.Advance(_match, 10f);

            Assert.That(_match.Players[0].Parts, Is.EqualTo(10f).Within(0.05f));
            Assert.That(_match.Players[0].Ore, Is.EqualTo(70f).Within(0.05f));
        }

        [Test]
        public void FactoryStallsWithoutOre()
        {
            _data.Economy.startingOre = 0f;
            _data.Base.production.outputPerSecond = 0f;
            _data.Factory.cost = 0f;
            var match = new MatchSimulation(_data.Config);

            Assert.That(match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            PrototypeTestFixture.Advance(match, 5f);

            Assert.That(match.Players[0].Parts, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void FactoryStopsWhenOreRunsOut()
        {
            _data.Economy.startingOre = 1f;
            _data.Base.production.outputPerSecond = 0f;
            _data.Factory.cost = 0f;
            var match = new MatchSimulation(_data.Config);

            Assert.That(match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            PrototypeTestFixture.Advance(match, 5f);

            Assert.That(match.Players[0].Parts, Is.EqualTo(1f).Within(0.01f));
            Assert.That(match.Players[0].Ore, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void BarracksConsumesPartsAndSpawnsUnit()
        {
            _data.Economy.startingParts = 10f;
            var match = new MatchSimulation(_data.Config);

            Assert.That(match.TryPlace(0, _data.Barracks, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            match.Tick(PrototypeTestFixture.Dt);

            Assert.That(match.Players[0].Parts, Is.EqualTo(8f).Within(0.001f));
            Assert.That(PrototypeTestFixture.LastBuilding(match).IsProducing, Is.True);

            PrototypeTestFixture.Advance(match, 3f);

            Assert.That(match.Players[0].Units, Is.EqualTo(1));
            Assert.That(match.Units.Count, Is.EqualTo(1));
        }

        [Test]
        public void BarracksWaitsWithoutParts()
        {
            _data.Economy.startingParts = 0f;
            var match = new MatchSimulation(_data.Config);

            Assert.That(match.TryPlace(0, _data.Barracks, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            PrototypeTestFixture.Advance(match, 4f);

            Assert.That(match.Players[0].Units, Is.EqualTo(0));
            Assert.That(match.Players[0].Parts, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void BarracksRespectUnitCap()
        {
            _data.Economy.startingParts = 10f;
            _data.Economy.startingOre = 500f;
            _data.Config.unitCap = 1;
            var match = new MatchSimulation(_data.Config);

            Assert.That(match.TryPlace(0, _data.Barracks, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            Assert.That(match.TryPlace(0, _data.Barracks, new Vector2Int(6, 6)), Is.EqualTo(PlacementResult.Success));

            PrototypeTestFixture.Advance(match, 6f);

            Assert.That(match.Players[0].Units, Is.EqualTo(1));
            Assert.That(match.Players[0].ReservedUnits, Is.EqualTo(0));
        }
    }
}
