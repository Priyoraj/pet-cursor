using System;

namespace PetCursor
{
    /// <summary>3D vector. Pet space: X = forward, Y = the pet's right side, Z = up.
    /// World space: X = screen right, Y = towards the viewer, Z = up.</summary>
    struct V3
    {
        public double X, Y, Z;
        public V3(double x, double y, double z) { X = x; Y = y; Z = z; }
        public static V3 operator +(V3 a, V3 b) { return new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static V3 operator *(V3 a, double k) { return new V3(a.X * k, a.Y * k, a.Z * k); }
        public double Dot(V3 b) { return X * b.X + Y * b.Y + Z * b.Z; }
        public double Len { get { return Math.Sqrt(X * X + Y * Y + Z * Z); } }
        public V3 Norm { get { double l = Len; return l < 1e-9 ? new V3(0, 0, 1) : new V3(X / l, Y / l, Z / l); } }
        public static V3 Lerp(V3 a, V3 b, double t)
        {
            return new V3(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t);
        }
        public V3 Cross(V3 b) { return new V3(Y * b.Z - Z * b.Y, Z * b.X - X * b.Z, X * b.Y - Y * b.X); }
    }

    /// <summary>3x3 rotation matrix.</summary>
    struct M3
    {
        double a, b, c, d, e, f, g, h, i;
        public M3(double a, double b, double c, double d, double e, double f, double g, double h, double i)
        {
            this.a = a; this.b = b; this.c = c; this.d = d; this.e = e; this.f = f; this.g = g; this.h = h; this.i = i;
        }
        public V3 Mul(V3 v)
        {
            return new V3(a * v.X + b * v.Y + c * v.Z, d * v.X + e * v.Y + f * v.Z, g * v.X + h * v.Y + i * v.Z);
        }
        /// <summary>Multiply by the transpose (the inverse, for a rotation).</summary>
        public V3 Inv(V3 v)
        {
            return new V3(a * v.X + d * v.Y + g * v.Z, b * v.X + e * v.Y + h * v.Z, c * v.X + f * v.Y + i * v.Z);
        }
        public static M3 operator *(M3 m, M3 n)
        {
            return new M3(
                m.a * n.a + m.b * n.d + m.c * n.g, m.a * n.b + m.b * n.e + m.c * n.h, m.a * n.c + m.b * n.f + m.c * n.i,
                m.d * n.a + m.e * n.d + m.f * n.g, m.d * n.b + m.e * n.e + m.f * n.h, m.d * n.c + m.e * n.f + m.f * n.i,
                m.g * n.a + m.h * n.d + m.i * n.g, m.g * n.b + m.h * n.e + m.i * n.h, m.g * n.c + m.h * n.f + m.i * n.i);
        }
        /// <summary>Rotation whose local axes point along the three given (unit) directions.</summary>
        public static M3 Axes(V3 x, V3 y, V3 z) { return new M3(x.X, y.X, z.X, x.Y, y.Y, z.Y, x.Z, y.Z, z.Z); }
        public static readonly M3 Id = new M3(1, 0, 0, 0, 1, 0, 0, 0, 1);
        /// <summary>Turn around the vertical axis. 0 = facing screen right, 90 deg = facing the viewer.</summary>
        public static M3 Yaw(double q) { double s = Math.Sin(q), k = Math.Cos(q); return new M3(k, -s, 0, s, k, 0, 0, 0, 1); }
        /// <summary>Positive = nose down.</summary>
        public static M3 Pitch(double q) { double s = Math.Sin(q), k = Math.Cos(q); return new M3(k, 0, s, 0, 1, 0, -s, 0, k); }
        /// <summary>Positive = leaning to the pet's right.</summary>
        public static M3 Roll(double q) { double s = Math.Sin(q), k = Math.Cos(q); return new M3(1, 0, 0, 0, k, s, 0, -s, k); }
    }

    static class U
    {
        public const double Rad = Math.PI / 180;
        public const double Tau = Math.PI * 2;

        public static double Clamp(double v, double lo, double hi) { return v < lo ? lo : v > hi ? hi : v; }
        public static double Clamp01(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
        public static double Lerp(double a, double b, double t) { return a + (b - a) * t; }
        public static double Smooth(double t) { t = Clamp01(t); return t * t * (3 - 2 * t); }
        public static double Frac(double v) { return v - Math.Floor(v); }

        /// <summary>Wrap an angle to (-pi, pi].</summary>
        public static double Wrap(double a)
        {
            a = a % Tau;
            if (a > Math.PI) a -= Tau; else if (a <= -Math.PI) a += Tau;
            return a;
        }

        /// <summary>Smooth keyframes: Key(t, t0,v0, t1,v1, ...).</summary>
        public static double Key(double t, params double[] kv)
        {
            int n = kv.Length / 2;
            if (t <= kv[0]) return kv[1];
            for (int i = 0; i < n - 1; i++)
            {
                double t0 = kv[i * 2], t1 = kv[i * 2 + 2];
                if (t <= t1) return Lerp(kv[i * 2 + 1], kv[i * 2 + 3], Smooth((t - t0) / Math.Max(1e-9, t1 - t0)));
            }
            return kv[n * 2 - 1];
        }

        /// <summary>0 outside [a,b], a smooth hump of height 1 inside.</summary>
        public static double Bump(double t, double a, double b)
        {
            if (t <= a || t >= b) return 0;
            double s = Math.Sin(Math.PI * (t - a) / (b - a));
            return s * s;
        }

        /// <summary>Frame-rate independent approach towards a target.</summary>
        public static double Approach(double v, double target, double rate, double dt)
        {
            return target + (v - target) * Math.Exp(-rate * dt);
        }

        public static double ApproachAngle(double v, double target, double rate, double dt)
        {
            double d = Wrap(target - v);
            return Wrap(v + d * (1 - Math.Exp(-rate * dt)));
        }
    }
}
