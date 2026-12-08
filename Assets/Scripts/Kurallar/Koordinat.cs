using System;

namespace Forecasters.Kurallar
{
    // Izgaradaki bir karenin konumu. X sütun (doğu yönünde artar), Z satır (kuzey yönünde artar).
    [Serializable]
    public struct Koordinat : IEquatable<Koordinat>
    {
        public int X;
        public int Z;

        public Koordinat(int x, int z)
        {
            X = x;
            Z = z;
        }

        // Çapraz adım da 1 kare sayılır (GDD 3.6, 3.10)
        public static int Chebyshev(Koordinat a, Koordinat b)
        {
            return Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Z - b.Z));
        }

        public static int Manhattan(Koordinat a, Koordinat b)
        {
            return Math.Abs(a.X - b.X) + Math.Abs(a.Z - b.Z);
        }

        public bool Equals(Koordinat other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is Koordinat k && Equals(k);
        public override int GetHashCode() => (X * 397) ^ Z;
        public static bool operator ==(Koordinat a, Koordinat b) => a.Equals(b);
        public static bool operator !=(Koordinat a, Koordinat b) => !a.Equals(b);
        public override string ToString() => $"({X},{Z})";
    }
}
