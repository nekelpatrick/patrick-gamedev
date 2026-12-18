using UnityEngine;

namespace TechDemo
{
    public sealed class FootingGrid
    {
        public const float CellSize = 0.5f;

        private readonly byte[] _cells;
        private readonly bool[] _locked;
        private readonly float _minX;
        private readonly float _minZ;

        public FootingGrid(Bounds area)
        {
            Columns = Mathf.Max(1, Mathf.CeilToInt(area.size.x / CellSize));
            Rows = Mathf.Max(1, Mathf.CeilToInt(area.size.z / CellSize));
            _minX = area.min.x;
            _minZ = area.min.z;
            _cells = new byte[Columns * Rows];
            _locked = new bool[Columns * Rows];
        }

        public int Columns { get; }

        public int Rows { get; }

        public float MinX => _minX;

        public float MinZ => _minZ;

        public byte StateAt(float x, float z)
        {
            var column = Mathf.FloorToInt((x - _minX) / CellSize);
            var row = Mathf.FloorToInt((z - _minZ) / CellSize);
            if (column < 0 || row < 0 || column >= Columns || row >= Rows)
            {
                return FootingMath.Open;
            }
            return _cells[row * Columns + column];
        }

        public byte StateOf(int column, int row)
        {
            return _cells[row * Columns + column];
        }

        public Vector2 CellCenter(int column, int row)
        {
            return new Vector2(_minX + (column + 0.5f) * CellSize, _minZ + (row + 0.5f) * CellSize);
        }

        public void Fill(float minZ, float maxZ, byte state)
        {
            var row0 = Mathf.Clamp(Mathf.FloorToInt((minZ - _minZ) / CellSize), 0, Rows - 1);
            var row1 = Mathf.Clamp(Mathf.CeilToInt((maxZ - _minZ) / CellSize) - 1, 0, Rows - 1);
            for (var row = row0; row <= row1; row++)
            {
                for (var column = 0; column < Columns; column++)
                {
                    Put(row * Columns + column, state, false);
                }
            }
        }

        public void Disc(Vector2 center, float radius, byte state, bool force)
        {
            var reach = radius + CellSize;
            var column0 = Mathf.Max(0, Mathf.FloorToInt((center.x - reach - _minX) / CellSize));
            var column1 = Mathf.Min(Columns - 1, Mathf.FloorToInt((center.x + reach - _minX) / CellSize));
            var row0 = Mathf.Max(0, Mathf.FloorToInt((center.y - reach - _minZ) / CellSize));
            var row1 = Mathf.Min(Rows - 1, Mathf.FloorToInt((center.y + reach - _minZ) / CellSize));
            var squared = radius * radius;
            for (var row = row0; row <= row1; row++)
            {
                var dz = _minZ + (row + 0.5f) * CellSize - center.y;
                for (var column = column0; column <= column1; column++)
                {
                    var dx = _minX + (column + 0.5f) * CellSize - center.x;
                    if (dx * dx + dz * dz <= squared)
                    {
                        Put(row * Columns + column, state, force);
                    }
                }
            }
        }

        public void Lock(Vector2 center, float radius)
        {
            Disc(center, radius, FootingMath.Open, true);
            var reach = radius + CellSize;
            var column0 = Mathf.Max(0, Mathf.FloorToInt((center.x - reach - _minX) / CellSize));
            var column1 = Mathf.Min(Columns - 1, Mathf.FloorToInt((center.x + reach - _minX) / CellSize));
            var row0 = Mathf.Max(0, Mathf.FloorToInt((center.y - reach - _minZ) / CellSize));
            var row1 = Mathf.Min(Rows - 1, Mathf.FloorToInt((center.y + reach - _minZ) / CellSize));
            var squared = radius * radius;
            for (var row = row0; row <= row1; row++)
            {
                var dz = _minZ + (row + 0.5f) * CellSize - center.y;
                for (var column = column0; column <= column1; column++)
                {
                    var dx = _minX + (column + 0.5f) * CellSize - center.x;
                    if (dx * dx + dz * dz <= squared)
                    {
                        _locked[row * Columns + column] = true;
                    }
                }
            }
        }

        public bool Locked(float x, float z)
        {
            var column = Mathf.FloorToInt((x - _minX) / CellSize);
            var row = Mathf.FloorToInt((z - _minZ) / CellSize);
            return column >= 0 && row >= 0 && column < Columns && row < Rows && _locked[row * Columns + column];
        }

        public int Count(byte state, float minZ, float maxZ)
        {
            var count = 0;
            for (var row = 0; row < Rows; row++)
            {
                var z = _minZ + (row + 0.5f) * CellSize;
                if (z < minZ || z >= maxZ)
                {
                    continue;
                }
                for (var column = 0; column < Columns; column++)
                {
                    if (_cells[row * Columns + column] == state)
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        private void Put(int index, byte state, bool force)
        {
            if (_locked[index])
            {
                return;
            }
            _cells[index] = force ? state : FootingMath.Stronger(_cells[index], state);
        }
    }
}
