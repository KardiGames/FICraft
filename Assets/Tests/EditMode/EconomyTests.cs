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
        public void FactoryTurnsOreIntoDefaultPart()
        {
            Assert.That(_match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));

            PrototypeTestFixture.Advance(_match, 10f);

            Assert.That(_match.Players[0].GetPart(_data.Part1), Is.EqualTo(10f).Within(0.05f));
            Assert.That(_match.Players[0].GetPart(_data.Part2), Is.EqualTo(0f).Within(0.001f));
            Assert.That(_match.Players[0].Ore, Is.EqualTo(70f).Within(0.05f));
        }

        [Test]
        public void FactorySwitchesOutputPart()
        {
            Assert.That(_match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            Assert.That(
                _match.SelectProduction(0, PrototypeTestFixture.LastBuilding(_match), 1),
                Is.True);

            PrototypeTestFixture.Advance(_match, 1f);

            Assert.That(_match.Players[0].GetPart(_data.Part1), Is.EqualTo(0f).Within(0.001f));
            Assert.That(_match.Players[0].GetPart(_data.Part2), Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void PartCapIsPerType()
        {
            _data.Economy.partsCap = 5f;
            var match = new MatchSimulation(_data.Config);

            Assert.That(match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            PrototypeTestFixture.Advance(match, 10f);

            Assert.That(match.Players[0].GetPart(_data.Part1), Is.EqualTo(5f).Within(0.001f));
        }

        [Test]
        public void FactoryStallsWithoutOre()
        {
            _data.Economy.startingOre = 0f;
            _data.Base.production.orePerSecond = 0f;
            _data.Factory.cost = 0f;
            var match = new MatchSimulation(_data.Config);

            Assert.That(match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            PrototypeTestFixture.Advance(match, 5f);

            Assert.That(match.Players[0].GetPart(_data.Part1), Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void FactoryStopsWhenOreRunsOut()
        {
            _data.Economy.startingOre = 1f;
            _data.Base.production.orePerSecond = 0f;
            _data.Factory.cost = 0f;
            var match = new MatchSimulation(_data.Config);

            Assert.That(match.TryPlace(0, _data.Factory, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            PrototypeTestFixture.Advance(match, 5f);

            Assert.That(match.Players[0].GetPart(_data.Part1), Is.EqualTo(1f).Within(0.01f));
            Assert.That(match.Players[0].Ore, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void BarracksConsumesPartsAndSpawnsUnit()
        {
            _match.Players[0].AddPart(_data.Part1, 10f);

            Assert.That(_match.TryPlace(0, _data.Barracks, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            _match.Tick(PrototypeTestFixture.Dt);

            Assert.That(_match.Players[0].GetPart(_data.Part1), Is.EqualTo(8f).Within(0.001f));
            Assert.That(PrototypeTestFixture.LastBuilding(_match).IsProducing, Is.True);

            PrototypeTestFixture.Advance(_match, 3f);

            Assert.That(_match.Players[0].Units, Is.EqualTo(1));
            Assert.That(_match.Units.Count, Is.EqualTo(1));
            Assert.That(_match.Units[0].Definition, Is.EqualTo(_data.Unit1));
        }

        [Test]
        public void BarracksSwitchesUnitType()
        {
            _match.Players[0].AddPart(_data.Part2, 10f);

            Assert.That(_match.TryPlace(0, _data.Barracks, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            Assert.That(
                _match.SelectProduction(0, PrototypeTestFixture.LastBuilding(_match), 1),
                Is.True);

            _match.Tick(PrototypeTestFixture.Dt);
            Assert.That(_match.Players[0].GetPart(_data.Part2), Is.EqualTo(8f).Within(0.001f));

            PrototypeTestFixture.Advance(_match, 3f);

            Assert.That(_match.Units.Count, Is.EqualTo(1));
            Assert.That(_match.Units[0].Definition, Is.EqualTo(_data.Unit2));
        }

        [Test]
        public void BarracksKeepsStartedUnitAfterSelectionChanges()
        {
            _match.Players[0].AddPart(_data.Part1, 10f);
            _match.Players[0].AddPart(_data.Part2, 10f);

            Assert.That(_match.TryPlace(0, _data.Barracks, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            Building barracks = PrototypeTestFixture.LastBuilding(_match);

            _match.Tick(PrototypeTestFixture.Dt);
            Assert.That(barracks.IsProducing, Is.True);

            Assert.That(_match.SelectProduction(0, barracks, 1), Is.True);
            PrototypeTestFixture.Advance(_match, 3f);

            Assert.That(_match.Units.Count, Is.EqualTo(1));
            Assert.That(_match.Units[0].Definition, Is.EqualTo(_data.Unit1));

            PrototypeTestFixture.Advance(_match, 3f);

            Assert.That(_match.Units.Count, Is.EqualTo(2));
            Assert.That(_match.Units[1].Definition, Is.EqualTo(_data.Unit2));
        }

        [Test]
        public void BarracksWaitsWithoutParts()
        {
            Assert.That(_match.TryPlace(0, _data.Barracks, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            PrototypeTestFixture.Advance(_match, 4f);

            Assert.That(_match.Players[0].Units, Is.EqualTo(0));
            Assert.That(_match.Players[0].GetPart(_data.Part1), Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void BarracksRespectUnitCap()
        {
            _data.Economy.startingOre = 500f;
            _data.Config.unitCap = 1;
            var match = new MatchSimulation(_data.Config);
            match.Players[0].AddPart(_data.Part1, 10f);

            Assert.That(match.TryPlace(0, _data.Barracks, new Vector2Int(6, 5)), Is.EqualTo(PlacementResult.Success));
            Assert.That(match.TryPlace(0, _data.Barracks, new Vector2Int(6, 6)), Is.EqualTo(PlacementResult.Success));

            PrototypeTestFixture.Advance(match, 6f);

            Assert.That(match.Players[0].Units, Is.EqualTo(1));
            Assert.That(match.Players[0].ReservedUnits, Is.EqualTo(0));
        }
    }
}
