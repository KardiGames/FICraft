using System;
using FICraft.Data;
using UnityEngine;

namespace FICraft.Simulation
{
    public sealed class PlayerEconomy
    {
        const float Epsilon = 0.0001f;

        readonly EconomyConfig _config;

        public float Ore { get; private set; }
        public float Parts { get; private set; }
        public int Units { get; private set; }
        public int ReservedUnits { get; private set; }
        public int TotalUnitSlots => Units + ReservedUnits;
        public float OreCap => _config.oreCap;
        public float PartsCap => _config.partsCap;

        public PlayerEconomy(EconomyConfig config)
        {
            _config = config ?? throw new ArgumentNullException(nameof(config));
            Ore = Mathf.Clamp(config.startingOre, 0f, config.oreCap);
            Parts = Mathf.Clamp(config.startingParts, 0f, config.partsCap);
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

        public bool CanAffordParts(float amount)
        {
            return Parts + Epsilon >= amount;
        }

        public bool TrySpendParts(float amount)
        {
            if (!CanAffordParts(amount))
                return false;

            Parts = Mathf.Max(0f, Parts - amount);
            return true;
        }

        public void AddOre(float amount)
        {
            if (amount > 0f)
                Ore = Mathf.Min(OreCap, Ore + amount);
        }

        public void AddParts(float amount)
        {
            if (amount > 0f)
                Parts = Mathf.Min(PartsCap, Parts + amount);
        }

        public bool TrySpend(ResourceKind resource, float amount)
        {
            switch (resource)
            {
                case ResourceKind.Ore:
                    return TrySpendOre(amount);
                case ResourceKind.Parts:
                    return TrySpendParts(amount);
                default:
                    return true;
            }
        }

        public void Add(ResourceKind resource, float amount)
        {
            switch (resource)
            {
                case ResourceKind.Ore:
                    AddOre(amount);
                    break;
                case ResourceKind.Parts:
                    AddParts(amount);
                    break;
            }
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
