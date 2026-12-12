using FICraft.Data;
using UnityEngine;

namespace FICraft.Simulation
{
    public sealed class Unit
    {
        public UnitDefinition Definition { get; }
        public int OwnerId { get; }
        public Vector2 Position { get; set; }
        public float Hp { get; private set; }
        public bool IsAlive => Hp > 0f;

        public Unit(UnitDefinition definition, int ownerId, Vector2 position)
        {
            Definition = definition;
            OwnerId = ownerId;
            Position = position;
            Hp = definition.maxHp;
        }

        public void ApplyDamage(float amount)
        {
            if (amount <= 0f)
                return;

            Hp = Mathf.Max(0f, Hp - amount);
        }
    }
}
