using System;
using System.Windows;

namespace PetCursor
{
    /// <summary>The camera: a fixed three-quarter view from 20 degrees above, like the original.</summary>
    static class Cam
    {
        public const double Tilt = 20 * U.Rad;
        public static readonly double Sin = Math.Sin(Tilt), Cos = Math.Cos(Tilt);
        /// <summary>Direction from the pet towards the camera.</summary>
        public static readonly V3 View = new V3(0, Cos, Sin);
        public static Point P(V3 w) { return new Point(w.X, w.Y * Sin - w.Z * Cos); }
        public static Vector D(V3 w) { return new Vector(w.X, w.Y * Sin - w.Z * Cos); }
    }

    /// <summary>An ellipsoid placed in the world: used for heads, muzzles and anything that carries a face.</summary>
    struct Ball3
    {
        public V3 C, R; public M3 M;
        public Ball3(V3 c, M3 m, V3 r) { C = c; M = m; R = r; }
        public V3 At(double x, double y, double z) { return C + M.Mul(new V3(x, y, z)); }

        /// <summary>A flat drawing frame lying on the surface. Local +x is the viewer's right when the pet faces us, +y is down.</summary>
        public double Frame(double azDeg, double elDeg, out System.Windows.Media.Matrix m)
        {
            double a = azDeg * U.Rad, e = elDeg * U.Rad;
            V3 d = new V3(Math.Cos(e) * Math.Cos(a), Math.Cos(e) * Math.Sin(a), Math.Sin(e));
            V3 pos = new V3(d.X * R.X, d.Y * R.Y, d.Z * R.Z), n = new V3(d.X / R.X, d.Y / R.Y, d.Z / R.Z).Norm;
            V3 t1 = n.Cross(new V3(0, 0, 1)).Norm, t2 = (new V3(0, 0, -1) + n * n.Z).Norm;
            Point o = Cam.P(C + M.Mul(pos)); Vector u = Cam.D(M.Mul(t1)), v = Cam.D(M.Mul(t2));
            m = new System.Windows.Media.Matrix(u.X, u.Y, v.X, v.Y, o.X, o.Y);
            return M.Mul(n).Dot(Cam.View);
        }
        public V3 Surface(double azDeg, double elDeg)
        {
            double a = azDeg * U.Rad, e = elDeg * U.Rad;
            return C + M.Mul(new V3(R.X * Math.Cos(e) * Math.Cos(a), R.Y * Math.Cos(e) * Math.Sin(a), R.Z * Math.Sin(e)));
        }
    }

    /// <summary>Joint positions for one frame, in world space (origin = where the pointer tip is).</summary>
    sealed class Skel
    {
        public const int TailN = 10;
        public V3 Hip, Mid, Chest;
        public double HipR, MidR, ChestR;
        public Ball3 Head, Muz;
        public M3 R;                                   // orientation of the body
        public double Tall;                            // 0 = back level, 1 = sitting or standing upright
        M3 face; V3 hot;
        public M3 R0 { get { return face; } }          // the way it is heading, without tilt or spin
        /// <summary>A spot next to the pet that does not move when the pet does (for trees, wheels and puddles).</summary>
        public V3 Ground(double x, double y, double z) { return face.Mul(new V3(x, y, z) - hot); }
        public readonly V3[] Tail = new V3[TailN];
        public readonly double[] TailR = new double[TailN];
        public readonly V3[][] Leg = { new V3[4], new V3[4], new V3[4], new V3[4] };   // FL FR HL HR : joint, bend, paw, toe

        public static Skel Build(Species s, Pose p, double heading, bool centre)
        {
            Skel k = new Skel();
            double puff = 1 + p.Puff;
            k.HipR = s.HipR * (puff + p.HipPuff); k.MidR = s.MidR * (puff + p.HipPuff * 0.5); k.ChestR = s.ChestR * puff;
            V3 hip = new V3(s.HipX + p.HipX, p.HipY, U.Lerp(s.HipZ, k.HipR * 0.93, U.Clamp01(p.HipDrop)) + p.HipZ);
            V3 chest = new V3(s.ChestX + p.ChestX, p.ChestY, U.Lerp(s.ChestZ, k.ChestR * 0.93, U.Clamp01(p.ChestDrop)) + p.ChestZ);
            V3 mid = (hip + chest) * 0.5 + new V3(p.MidX, p.MidY, s.MidZ + p.Arch);
            V3 head = chest + new V3(s.HeadX - s.ChestX + p.HeadX, p.HeadY, s.HeadZ - s.ChestZ + p.HeadZ);

            V3 ax = (chest - hip).Norm, ax0 = new V3(s.ChestX - s.HipX, 0, s.ChestZ - s.HipZ).Norm; bool arms = s.Biped || s.Rest == RestKind.Upright;
            k.Tall = U.Smooth((ax.Z - 0.35) / 0.5); double wide = arms ? k.Tall : 0;

            // ---- legs (solved in pet space, before the body is rotated)
            for (int i = 0; i < 4; i++)
            {
                bool front = i < 2; double side = (i % 2 == 0) ? -1 : 1;
                V3 at = front ? chest : hip, rest0 = front ? new V3(s.ChestX, 0, s.ChestZ) : new V3(s.HipX, 0, s.HipZ); double pz = s.PawR * 0.86;
                V3 restPaw = Clips.RestPaw(s, i), off = i == 0 ? p.FL : i == 1 ? p.FR : i == 2 ? p.HL : p.HR, joint = at + Joint(s, front, side, ax, wide), paw = restPaw + off;
                if (paw.Z < pz && p.RootRoll == 0 && p.RootPitch == 0) paw.Z = pz;
                double len = (rest0 + Joint(s, front, side, ax0, s.Biped ? 1 : 0) - restPaw).Len * 1.06;
                V3 d = paw - joint; double dist = d.Len, max = len * (arms ? 1.9 : 1.55);
                if (dist > max) { paw = joint + d * (max / dist); dist = max; d = paw - joint; }
                V3 bend;
                if (dist >= len * 0.999 || dist < 1e-6) bend = joint + d * 0.5;
                else
                {
                    double h = Math.Sqrt(Math.Max(0, len * len * 0.25 - dist * dist * 0.25));
                    V3 dir = front ? V3.Lerp(new V3(-1, side * 0.25, 0), new V3(-0.25, side * 0.8, -0.55), wide) : V3.Lerp(new V3(1, side * 0.55, 0.35), new V3(0.35, side * 0.75, 0.55), wide), un = d * (1 / dist);
                    V3 nn = (dir - un * dir.Dot(un)).Norm;
                    bend = joint + d * 0.5 + nn * h;
                }
                // toes point forward on the ground and follow the forearm in the air
                double air = U.Clamp01((paw.Z - pz) / 9);
                V3 toeDir = V3.Lerp(new V3(1, side * 0.08, 0), (paw - bend).Norm, air * 0.85).Norm;
                if (!front && p.ToeUp != 0) toeDir = V3.Lerp(toeDir, p.ToeUp > 0 ? new V3(0.25, side * 0.28, 1) : new V3(-1, side * 0.14, 0.06), Math.Min(1, Math.Abs(p.ToeUp))).Norm;
                k.Leg[i][0] = joint; k.Leg[i][1] = bend; k.Leg[i][2] = paw; k.Leg[i][3] = paw + toeDir * (front ? Math.Min(s.Toe, 3.4) : s.Toe);
            }

            // ---- tail
            BuildTail(k, s, p, hip);

            // ---- place the whole pet in the world
            double tilt = Math.Abs(U.Wrap(p.RootPitch)) + Math.Abs(U.Wrap(p.RootRoll));
            V3 piv = new V3((hip.X + chest.X) * 0.5 + 1, 0, 20 * U.Smooth(tilt / 0.9));
            M3 rr = M3.Pitch(p.RootPitch) * M3.Roll(p.RootRoll);
            M3 face = M3.Yaw(heading), spin = M3.Yaw(p.RootYaw), body = spin * rr;
            V3 hot = centre ? new V3((s.HipX + s.ChestX) * 0.5 + 1.5, 0, 0) : new V3(s.Hot, 0, 0); k.face = face; k.hot = hot;
            V3 post = new V3(p.Fwd, p.Side, p.Lift) - hot;

            // keep it resting on the ground however it is rotated
            double g = U.Smooth((tilt - 0.35) / 0.6);
            if (g > 0)
            {
                double lo = 1e9;
                lo = Math.Min(lo, (rr.Mul(hip - piv) + piv).Z - k.HipR); lo = Math.Min(lo, (rr.Mul(mid - piv) + piv).Z - k.MidR);
                lo = Math.Min(lo, (rr.Mul(chest - piv) + piv).Z - k.ChestR); lo = Math.Min(lo, (rr.Mul(head - piv) + piv).Z - (s.HeadRz + s.HeadRx) * 0.5);
                post.Z -= lo * g;
            }

            M3 r = face * body; k.R = r;
            V3 t = face.Mul(spin.Mul(piv - rr.Mul(piv)) + post);
            k.Hip = r.Mul(hip) + t; k.Mid = r.Mul(mid) + t; k.Chest = r.Mul(chest) + t;
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) k.Leg[i][j] = r.Mul(k.Leg[i][j]) + t;
            for (int i = 0; i < TailN; i++) k.Tail[i] = r.Mul(k.Tail[i]) + t;
            M3 hm = r * (M3.Yaw(p.Yaw) * M3.Pitch(p.Pitch) * M3.Roll(p.Roll));
            k.Head = new Ball3(r.Mul(head) + t, hm, new V3(s.HeadRx, s.HeadRy, s.HeadRz));
            if (s.MuzRx > 0) k.Muz = new Ball3(k.Head.At(s.MuzX, p.Sniff * 0.3, s.MuzZ + p.Sniff * 0.6), hm, new V3(s.MuzRx, s.MuzRy, s.MuzRz));
            return k;
        }

        /// <summary>Where a leg leaves the body. Arms sit wider and higher once a pet sits up.</summary>
        static V3 Joint(Species s, bool front, double side, V3 ax, double wide)
        {
            double br = front ? s.ChestR : s.HipR; V3 up = new V3(-ax.Z, 0, ax.X).Norm;
            return ax * (front ? 1.5 + br * (s.Biped ? 0.26 : -0.10) * wide : -0.5 - br * 0.34 * wide) + new V3(0, side * br * U.Lerp(0.52, front ? 0.80 : 0.58, wide), 0) - up * (br * 0.27);
        }

        static void BuildTail(Skel k, Species s, Pose p, V3 hip)
        {
            double lvl = U.Clamp01(p.TailLevel);
            double drop = Math.Max(U.Clamp01(p.HipDrop), k.Tall);
            V3 b = hip + new V3(-k.HipR * U.Lerp(0.78, 0.72, drop), 0, k.HipR * U.Lerp(0.42, -0.42, drop));
            if (s.Tail == TailKind.Puff || s.Tail == TailKind.Stub)
            {
                double low = U.Lerp(0.12, -0.35, drop), outw = s.Tail == TailKind.Puff ? 1.02 : 0.95;
                V3 c = hip + new V3(-k.HipR * outw, Math.Sin(p.TailY) * 2.2, k.HipR * low);
                if (c.Z < s.TailR) c.Z = s.TailR;
                for (int i = 0; i < TailN; i++) { k.Tail[i] = c; k.TailR[i] = s.TailR; }
                return;
            }
            double pitch = U.Lerp(s.TailPitch + p.TailP, 0, lvl), curl = U.Lerp(s.TailCurl + p.TailC, 0, lvl), yaw = p.TailY, seg = s.TailLen / (TailN - 1);
            V3 q = b;
            for (int i = 0; i < TailN; i++)
            {
                double u = i / (double)(TailN - 1), r;
                switch (s.Tail)
                {
                    case TailKind.Plume: r = s.TailR * U.Key(u, 0, 0.72, 0.5, 1.22, 0.75, 1.1, 1, 0.42); break;
                    case TailKind.Curl: r = s.TailR * U.Key(u, 0, 0.75, 0.45, 1.18, 0.8, 1.05, 1, 0.6); break;
                    case TailKind.Bushy: r = s.TailR * U.Key(u, 0, 0.36, 0.42, 0.98, 0.68, 1.0, 1, 0.24); break;
                    case TailKind.Pig: r = s.TailR * (1 - 0.35 * u); break;
                    default: r = s.TailR * (1 - 0.16 * u); break;
                }
                V3 at = q;
                if (s.Tail == TailKind.Pig)
                {
                    double a = u * U.Tau * 1.45 + p.TailY * 2;         // a proper corkscrew
                    at = b + new V3(-u * 11 - 1, Math.Sin(a) * 4.6 * Math.Min(1, u * 3), 4.6 - Math.Cos(a) * 4.6 * Math.Min(1, u * 3));
                }
                if (at.Z < r) at.Z = r;
                k.Tail[i] = at; k.TailR[i] = r;
                q += new V3(-Math.Cos(pitch) * Math.Cos(yaw), Math.Cos(pitch) * Math.Sin(yaw), Math.Sin(pitch)) * seg;
                pitch += curl; yaw += p.TailYC;
            }
        }
    }
}
