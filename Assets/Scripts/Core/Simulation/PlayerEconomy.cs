using System;
using System.Collections.Generic;
using FICraft.Data;
using UnityEngine;

namespace FICraft.Simulation
{
    public sealed class PlayerEconomy
    {
        const float Epsilon = 0.0001f;

        readonly EconomyConfig _config;
        readonly Dictionary<PartDefinition, float> _parts = new Dictionary<PartDefinition, float>();

        public float Ore { get; private set; }
        public int Units { get; private set; }
        public int ReservedUnits { get; private set; }
        public int TotalUnitSlots => Units + ReservedUnits;
        public float OreCap => _config.oreCap;
        public float PartsCap => _config.partsCap;

        public PlayerEconomy(EconomyConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            Ore = Mathf.Clamp(config.startingOre, 0f, config.oreCap);
        }

        public float GetPart(PartDefinition part)
        {
            if (part == null)
                return 0f;

            return _parts.TryGetValue(part, out float amount) ? amount : 0f;
        }

        public void AddPart(PartDefinition part, float amount)
        {
            if (part == null || amount <= 0f)
                return;

            _parts[part] = Mathf.Min(PartsCap, GetPart(part) + amount);
        }

        public bool CanAffordPart(PartDefinition part, float amount)
        {
            return GetPart(part) + Epsilon >= amount;
        }

        public bool TrySpendPart(PartDefinition part, float amount)
        {
            if (part == null || !CanAffordPart(part, amount))
                return false;

            _parts[part] = Mathf.Max(0f, GetPart(part) - amount);
            return true;
        }

        public bool CanAffordOre(float amount)
        {
            return Ore + Epsilon >= amount;
        }

        public bool TrySpendOre(float amount)
        {
            if (!CanAffordOre(amount))
                return false;

            Ore = Mathf.Max(0f, Ore - amount);
            return true;
        }

        public void AddOre(float amount)
        {
            if (amount > 0f)
                Ore = Mathf.Min(OreCap, Ore + amount);
        }

        public bool TryReserveUnitSlot(int unitCap)
        {
            if (TotalUnitSlots >= unitCap)
                return false;

            ReservedUnits++;
            return true;
        }

        public void ReleaseUnitReservation()
        {
            if (ReservedUnits > 0)
                ReservedUnits--;
        }

        public void RegisterUnit()
        {
            Units++;
        }

        public void UnregisterUnit()
        {
            if (Units > 0)
                Units--;
        }
    }
}
