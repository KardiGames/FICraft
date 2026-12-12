using System;
using System.Collections.Generic;
using UnityEngine;

namespace FICraft.Simulation
{
    public sealed class GridMap
    {
        readonly Dictionary<Vector2Int, Building> _occupants = new Dictionary<Vector2Int, Building>();

        public int Size { get; }

        public GridMap(int size)
        {
            if (size <= 0)
                throw new ArgumentOutOfRangeException(nameof(size), "Map size must be positive.");

            Size = size;
        }

        public bool IsInside(Vector2Int cell)
        {
            return cell.x >= 0 && cell.y >= 0 && cell.x < Size && cell.y < Size;
        }

        public bool IsFree(Vector2Int cell)
        {
            return IsInside(cell) && !_occupants.ContainsKey(cell);
        }

        public Building GetOccupant(Vector2Int cell)
        {
            return _occupants.TryGetValue(cell, out Building building) ? building : null;
        }

        public void Occupy(Building building)
        {
            _occupants[building.Cell] = building;
        }

        public void Release(Building building)
        {
            if (_occupants.TryGetValue(building.Cell, out Building occupant) && ReferenceEquals(occupant, building))
                _occupants.Remove(building.Cell);
        }

        public Vector2 CellCenter(Vector2Int cell)
        {
            return new Vector2(cell.x, cell.y);
        }
    }
}
