using System;

namespace PetCursor
{
    /// <summary>The animations every pet has. Each one adapts to the pet's body and temperament:
    /// how it walks, sits and sleeps comes from its Species, and Moves.cs holds what only one pet does.</summary>
    static class Clips
    {
        const double D = U.Rad;
        static double S(double x) { return Math.Sin(x * U.Tau); }
        static double C(double x) { return Math.Cos(x * U.Tau); }

        public static readonly Clip Idle = Make("idle", "Idle", 24, 2.6, true, IdleFn, true);
        public static readonly Clip Walk = Make("walk", "Walk", 16, 0.62, true, WalkFn, false);
        public static readonly Clip Run = Make("run", "Run", 12, 0.40, true, RunFn, false);
        public static readonly Clip Sit = Make("sit", "Sit", 32, 3.0, true, SitFn, true);
        public static readonly Clip Loading = Make("loading", "Loading", 32, 2.4, true, LoadingFn, true);
        public static readonly Clip LieDown = Make("liedown", "Lie down", 24, 1.6, false, LieDownFn, true);
        public static readonly Clip Sleep = Make("sleep", "Sleep", 32, 3.4, true, SleepFn, true);
        public static readonly Clip WakeUp = Make("wakeup", "Wake up", 16, 1.5, false, WakeUpFn, true);
        public static readonly Clip PawL = Make("pawl", "Left paw", 16, 0.52, false, PawLFn, false);
        public static readonly Clip PawR = Make("pawr", "Right paw", 16, 0.52, false, PawRFn, false);
        public static readonly Clip PawBoth = Make("pawboth", "Both paws", 20, 0.95, false, PawBothFn, false);
        public static readonly Clip Dizzy = Make("dizzy", "Spin and fall", 40, 3.0, false, DizzyFn, true);
        public static readonly Clip Purr = Make("purr", "Purr and turn", 40, 2.6, false, PurrFn, false);
        public static readonly Clip Stretch = Make("stretch", "Stretch", 24, 1.7, false, StretchFn, true);
        public static readonly Clip Meow = Make("meow", "Meow", 28, 1.5, false, MeowFn, true);
        public static readonly Clip Roll = Make("roll", "Roll", 16, 0.8, true, RollFn, false);
        // new ones that are not in the original
        public static readonly Clip Trick = Make("trick", "Trick", 36, 2.8, false, delegate(double t, Species s, ref Pose p) { s.Trick(t, s, ref p); }, true);
        public static readonly Clip Drag = Make("drag", "Drag", 16, 0.62, true, DragFn, false);
        public static readonly Clip Dance = Make("dance", "Dance", 24, 1.0, true, DanceFn, true);
        public static readonly Clip Type = Make("type", "Type", 16, 0.42, true, TypeFn, true);
        public static readonly Clip Wave = Make("wave", "Wave", 28, 1.9, false, WaveFn, true);

        /// <summary>Order used by the Sprite sheet and Mechanism tabs.</summary>
        public static readonly Clip[] All = {
            Idle, Walk, Run, Sit, Loading, LieDown, Sleep, WakeUp, PawL, PawR, PawBoth, Dizzy, Purr, Stretch, Meow, Roll,
            Trick, Dance, Type, Wave };

        static Clip Make(string id, string name, int frames, double secs, bool loop, ClipFn fn, bool mirrors)
        {
            Clip c = new Clip(); c.Id = id; c.Name = name; c.Frames = frames; c.Seconds = secs; c.Loop = loop; c.Fn = fn; c.Mirrors = mirrors; return c;
        }

        // ------------------------------------------------------------------ building blocks

        /// <summary>Where a paw stands in the neutral pose. 0 front left, 1 front right, 2 hind left, 3 hind right.</summary>
        public static V3 RestPaw(Species s, int i)
        {
            double side = i % 2 == 0 ? -1 : 1, z = s.PawR * 0.86; return i < 2 ? new V3(s.FrontX, side * s.FrontY, z + s.FrontZ) : new V3(s.HindX, side * s.HindY, z);
        }

        /// <summary>Blend towards a pose given as real joint positions instead of offsets, so it comes out right on any body.
        /// Paws are given for the pet's right side and mirrored for the left.</summary>
        public static void Put(Species s, ref Pose p, double k, V3 hip, V3 chest, V3 head, V3 fore, V3 hind)
        {
            p.HipX += (hip.X - s.HipX) * k; p.HipY += hip.Y * k; p.HipZ += (hip.Z - s.HipZ) * k;
            p.ChestX += (chest.X - s.ChestX) * k; p.ChestY += chest.Y * k; p.ChestZ += (chest.Z - s.ChestZ) * k;
            p.HeadX += (head.X - chest.X - s.HeadX + s.ChestX) * k; p.HeadY += (head.Y - chest.Y) * k; p.HeadZ += (head.Z - chest.Z - s.HeadZ + s.ChestZ) * k;
            p.FL += (new V3(fore.X, -fore.Y, fore.Z) - RestPaw(s, 0)) * k; p.FR += (fore - RestPaw(s, 1)) * k;
            p.HL += (new V3(hind.X, -hind.Y, hind.Z) - RestPaw(s, 2)) * k; p.HR += (hind - RestPaw(s, 3)) * k;
        }
        /// <summary>Move one paw to a real position.</summary>
        public static V3 PawAt(Species s, int i, double x, double y, double z) { return new V3(x, y, z) - RestPaw(s, i); }

        /// <summary>Foot path: planted and sliding back for `duty` of the cycle, then lifted forward.</summary>
        public static V3 Foot(double phase, double reach, double lift, double duty)
        {
            phase = U.Frac(phase); if (phase < duty) return new V3(U.Lerp(reach, -reach, phase / duty), 0, 0);
            double u = (phase - duty) / (1 - duty); return new V3(U.Lerp(-reach, reach, U.Smooth(u)), 0, lift * Math.Sin(Math.PI * u));
        }
        static double Long(Species s) { return s.ChestX - s.HipX; }

        /// <summary>The classic cat-and-dog sit.</summary>
        public static void SitBase(Species s, ref Pose p, double k)
        {
            double l = Long(s), cz = Math.Max(s.ChestZ + 4.5, s.HipR * 0.93 + l * 0.55); if (s.Biped) { Upright(s, ref p, k); return; }
            p.HipDrop += k; p.HipX += k * l * 0.28; p.HipPuff += k * s.Flab; p.ChestX -= k * l * 0.30; p.ChestZ += k * (cz - s.ChestZ); p.HeadX -= k * l * 0.22; p.HeadZ -= k * 0.5;
            p.FL += new V3(-l * 0.18 * k, s.FrontY * 0.22 * k, 0); p.FR += new V3(-l * 0.18 * k, -s.FrontY * 0.22 * k, 0);
            p.HL += new V3(l * 0.70 * k, -s.HipR * 0.25 * k, 0); p.HR += new V3(l * 0.70 * k, s.HipR * 0.25 * k, 0);
            p.TailLevel += k; p.TailY -= s.TailWrap * 0.50 * D * k; p.TailYC -= s.TailWrap * 0.18 * D * k;
        }

        // where hips, chest and head are when a pet sits up like a person
        public static double UpHipX(Species s) { return s.Hot - s.PawR * 1.3 - s.HipR * 0.98; }
        public static double UpChest(Species s) { return s.HipR * 0.93 + (s.HipR * 0.42 + s.ChestR * 0.80) * s.SitUp; }
        public static double UpHead(Species s) { return UpChest(s) + s.ChestR * 0.50 + s.HeadRz * 0.86; }

        /// <summary>Sitting up like a person: bottom on the floor, feet out in front, hands free.</summary>
        public static void Upright(Species s, ref Pose p, double k)
        {
            double hx = UpHipX(s), hz = s.HipR * 0.93, cz = UpChest(s), cx = hx - 0.5;
            Put(s, ref p, k, new V3(hx, 0, hz), new V3(cx, 0, cz), new V3(cx + 3.5, 0, UpHead(s)), new V3(cx + s.ChestR * 0.95 + 2, s.ChestR * 0.62, cz - s.ChestR * 0.35), new V3(hx + s.HipR * 0.98, s.HipR * 0.66, s.PawR * 1.02));
            p.ToeUp += k; p.MidX += 2.4 * k; p.TailLevel += k;
        }

        /// <summary>Lying on the tummy, front paws ahead.</summary>
        public static void LieBase(Species s, ref Pose p, double k)
        {
            double l = Long(s); if (s.Biped) { Put(s, ref p, k, new V3(-16, 0, s.HipR * 0.93), new V3(4, 0, s.ChestR * 0.95), new V3(13, 0, s.HeadRz * 1.1), new V3(20, 8, s.PawR), new V3(-34, 8, s.PawR)); p.ToeUp -= k; return; }
            p.HipDrop += k; p.ChestDrop += k; p.HipX += 2 * k; p.ChestX -= k; p.HipPuff += 0.06 * k; p.HeadZ -= 4 * k; p.HeadX += k;
            p.FL += new V3(9 * k, k, 0); p.FR += new V3(9 * k, -k, 0); p.HL += new V3(l * 0.44 * k, -s.HipR * 0.34 * k, 0); p.HR += new V3(l * 0.44 * k, s.HipR * 0.34 * k, 0);
            p.TailLevel += k; p.TailY -= s.TailWrap * 0.58 * D * k; p.TailYC -= s.TailWrap * 0.15 * D * k;
        }
        /// <summary>Like a loaf of bread: all paws tucked in.</summary>
        public static void Loaf(Species s, ref Pose p, double k)
        {
            LieBase(s, ref p, k); p.FL += new V3(-10.5 * k, 2 * k, 0); p.FR += new V3(-10.5 * k, -2 * k, 0); p.HL += new V3(-1 * k, 1.5 * k, 0); p.HR += new V3(-1 * k, -1.5 * k, 0); p.HeadZ += 1.5 * k; p.HipPuff += 0.05 * k;
        }
        /// <summary>Flat out with the hind legs kicked back.</summary>
        public static void Sploot(Species s, ref Pose p, double k)
        {
            LieBase(s, ref p, k); V3 r = new V3(s.HipX - s.HipR * 0.95, s.HipR * 0.78, s.PawR * 0.9);
            p.HL += (PawAt(s, 2, r.X, -r.Y, r.Z) - new V3(Long(s) * 0.44, -s.HipR * 0.34, 0)) * k; p.HR += (PawAt(s, 3, r.X, r.Y, r.Z) - new V3(Long(s) * 0.44, s.HipR * 0.34, 0)) * k; p.ToeUp -= k; p.ChestX += 2 * k;
        }
        /// <summary>However this pet likes to sit.</summary>
        public static void RestBase(Species s, ref Pose p, double k)
        {
            switch (s.Rest) { case RestKind.Upright: Upright(s, ref p, k); break; case RestKind.Loaf: Loaf(s, ref p, k); break; case RestKind.Sploot: Sploot(s, ref p, k); break; default: SitBase(s, ref p, k); break; }
        }
        /// <summary>Sitting with the front paws free to move: used for waving, typing and dancing.</summary>
        static void Hands(Species s, ref Pose p, double k) { if (s.Rest == RestKind.Upright || s.Biped) Upright(s, ref p, k); else SitBase(s, ref p, k); }

        /// <summary>On its back, legs in the air.</summary>
        public static void OnBack(Species s, ref Pose p, double k)
        {
            p.RootRoll += Math.PI * k; double tall = s.HeadZ - s.ChestZ; if (s.Biped) { p.RootRoll -= Math.PI * k; p.RootPitch -= Math.PI / 2 * k; p.FL += new V3(5 * k, 2 * k, 4 * k); p.FR += new V3(5 * k, -2 * k, 4 * k); p.ToeUp += 0.2 * k; return; }
            p.HeadZ -= tall * k; p.HeadX += (s.ChestR + s.HeadRx * 0.55 - (s.HeadX - s.ChestX)) * k; p.Pitch -= 12 * D * k; p.TailLevel += k;
        }
        /// <summary>Flopped over on its side, belly towards us.</summary>
        public static void OnSide(Species s, ref Pose p, double k)
        {
            p.RootRoll += 80 * D * k; double tall = s.HeadZ - s.ChestZ; p.HeadZ -= tall * 0.72 * k; p.HeadX += (s.ChestR * 0.7 + s.HeadRx * 0.6 - (s.HeadX - s.ChestX)) * k; p.HeadY -= Math.Max(0, s.HeadRy - s.ChestR) * 0.9 * k; p.Roll -= 26 * D * k; p.TailLevel += k; p.TailY += 24 * D * k;
            p.FL += new V3(4 * k, 0, 0); p.FR += new V3(9 * k, 0, 0); p.HL += new V3(-2 * k, 0, 0); p.HR += new V3(3 * k, 0, 0);
        }
        /// <summary>However this pet likes to sleep.</summary>
        public static void NapBase(Species s, ref Pose p, double k)
        {
            double floor = s.HeadRz * 0.93, lie = s.ChestR * 0.93 + (s.HeadZ - s.ChestZ) - 4;       // head height on the floor, and where LieBase leaves it
            switch (s.Nap)
            {
                case NapKind.Back: OnBack(s, ref p, k); p.RootYaw += 34 * D * k; p.FL += new V3(-5 * k, 1 * k, 4 * k); p.FR += new V3(-3 * k, -1 * k, 5 * k); p.HL += new V3(3 * k, -3 * k, 3 * k); p.HR += new V3(5 * k, 3 * k, 4 * k); p.Roll += 10 * D * k; p.Mouth += 0.18 * k; break;
                case NapKind.Side: OnSide(s, ref p, k); break;
                case NapKind.Nod: Upright(s, ref p, k); p.Pitch += 20 * D * k; p.HeadZ -= 5.5 * k; p.HeadX += 3.5 * k; p.Roll -= 8 * D * k; p.FL += new V3(-2 * k, 1 * k, -7 * k); p.FR += new V3(-2 * k, -1 * k, -7 * k); break;
                case NapKind.Ball: Loaf(s, ref p, k); p.Puff += 0.08 * k; p.HeadZ += (floor * 1.05 - lie - 1.5) * k; p.HeadX -= 3 * k; p.Pitch += 16 * D * k; p.EarBack += 26 * D * k; break;
                case NapKind.Sploot: Sploot(s, ref p, k); p.HeadZ += (floor - lie) * k; p.HeadX += 6 * k; p.FL += new V3(4 * k, -3 * k, 0); p.FR += new V3(4 * k, 3 * k, 0); break;
                case NapKind.Loaf: Loaf(s, ref p, k); p.HeadZ += (floor - lie - 1.5) * k; p.HeadX += 2 * k; p.Pitch += 5 * D * k; p.EarBack += 30 * D * k; p.EarSwing += 16 * D * k; break;
                default:            // curled up, nose to tail
                    LieBase(s, ref p, k); double q = s.HipR;
                    p.HipX += 3 * k; p.HipY += 1.5 * k; p.ChestX -= 3 * k; p.ChestY -= q * 0.55 * k; p.MidY += q * 0.28 * k; p.HeadX -= (s.HeadX - s.ChestX) * 0.55 * k; p.HeadY -= q * 0.62 * k; p.HeadZ += (floor - lie) * k; p.Yaw -= 38 * D * k; p.Roll -= 10 * D * k; p.Pitch += 6 * D * k;
                    p.FL += new V3(-8 * k, -4 * k, 0); p.FR += new V3(-9 * k, -9 * k, 0); p.HL += new V3(3 * k, -3 * k, 0); p.RootYaw += 50 * D * k; p.Yaw -= 26 * D * k; p.TailY -= (96 - s.TailWrap * 0.58) * D * k; p.TailYC -= (17 - s.TailWrap * 0.15) * D * k; break;
            }
            p.Eye = U.Lerp(p.Eye, 0, k);
        }

        public static void Breathe(double t, ref Pose p, double amt)
        {
            p.ChestZ += 0.45 * amt * S(t); p.HipZ += 0.3 * amt * S(t - 0.06); p.HeadZ += 0.5 * amt * S(t - 0.1); p.Puff += 0.012 * amt * S(t);
        }

        // ------------------------------------------------------------------ moving about

        static void IdleFn(double t, Species s, ref Pose p) { s.Idle(t, s, ref p); }

        static void WalkFn(double t, Species s, ref Pose p)
        {
            if (s.Gait == Gait.Hop) { Hop(t, s, ref p, 0.8); return; }
            if (s.Gait == Gait.Biped) { Stroll(t, s, ref p, 1); return; }
            double a = 6.5 * s.Stride, l = 5.5 * s.StepLift, n = s.Narrow;
            p.HL = Foot(t, a, l, 0.6) + new V3(0, n, 0); p.FL = Foot(t + 0.75, a, l, 0.6) + new V3(0, n, 0); p.HR = Foot(t + 0.5, a, l, 0.6) - new V3(0, n, 0); p.FR = Foot(t + 0.25, a, l, 0.6) - new V3(0, n, 0);
            p.ChestZ += 0.9 * s.Bounce * C(2 * t + 0.1); p.HipZ += 0.9 * s.Bounce * C(2 * t + 0.35); p.ChestY += 0.9 * S(t); p.HipY -= 0.9 * s.HipSway * S(t); p.RootRoll += 5 * D * s.Sway * S(t + 0.05);
            p.HeadZ += 0.8 * s.Bounce * C(2 * t - 0.05) - s.HeadLow; p.HeadX += s.HeadLow * 0.5; p.Pitch += 2.5 * D * s.Bounce * C(2 * t + 0.2); p.Roll -= 3 * D * s.Sway * S(t); p.Yaw += 4 * D * s.Sway * S(t + 0.1);
            p.TailY += (8 + 7 * s.Wag) * D * S(t * (s.Wag > 1.5 ? 2 : 1)); p.TailYC += 2.5 * D * S(t - 0.2); p.TailP += s.TailCarry * D; p.EarSwing += 7 * D * Math.Max(0.5, s.Bounce) * C(2 * t + 0.25);
            p.Tongue += s.Pants ? 0.7 : 0; p.Mouth += s.Pants ? 0.25 : 0;
            if (s.Drowsy) { p.Pitch += 9 * D * (0.5 + 0.5 * S(t)); p.Eye = 0.55; }
        }

        static void RunFn(double t, Species s, ref Pose p)
        {
            if (s.RunStyle == 1) { Ball(s, ref p, 1); p.RootPitch = U.Tau * t; p.Lift += 2 * Math.Abs(S(t)); return; }                 // too round to run
            if (s.RunStyle == 2) { Cling(t, s, ref p); return; }                                                                        // too sleepy to run
            if (s.Gait == Gait.Hop) { Hop(t, s, ref p, 1.25); return; }
            if (s.Gait == Gait.Biped) { Stroll(t, s, ref p, 1.7); return; }
            if (s.Gait == Gait.Scurry)
            {
                WalkFn(t, s, ref p); double q = 4.6 * s.Stride; p.HL = Foot(2 * t, q, 4, 0.5); p.FR = Foot(2 * t, q, 4, 0.5); p.HR = Foot(2 * t + 0.5, q, 4, 0.5); p.FL = Foot(2 * t + 0.5, q, 4, 0.5); p.EarBack += 22 * D; p.HeadX += 3; p.HeadZ -= 3; p.Lift += 0.8 + 0.8 * C(4 * t); return;
            }
            double a = 11 * s.Stride, l = 8 * s.StepLift, ext = C(t + 0.12);
            p.HL = Foot(t, a, l, 0.38); p.HR = Foot(t + 0.09, a, l, 0.38); p.FL = Foot(t + 0.5, a, l, 0.38); p.FR = Foot(t + 0.41, a, l, 0.38);
            p.ChestX += 1.5 + 2.4 * ext; p.HipX -= 2.4 * ext; p.Arch -= 1.6 * ext; p.Lift += (2.6 + 2.4 * C(2 * t + 0.1)) * Math.Min(1.6, s.Bounce + 0.3); p.RootPitch += 6 * D * S(t + 0.1);
            p.HeadX += 2.5; p.HeadZ += -4 + 1.2 * C(2 * t); p.Pitch += (-4 + 3 * S(t)) * D; p.EarBack += 24 * D; p.EarSwing += (16 + 12 * S(t)) * D;
            p.TailP += Math.Min(0, 24 * D - s.TailPitch) * 0.9; p.TailC -= 3 * D; p.TailY += 9 * D * S(t); p.TailP += 8 * D * S(t + 0.2); p.Tongue += s.Dog ? 1 : 0; p.Mouth += s.Dog ? 0.45 : 0;
        }

        /// <summary>Holding on to the pointer with both hands while the rest of the body flies behind.</summary>
        static void Cling(double t, Species s, ref Pose p)
        {
            double f = 2.0 * S(t), x = s.Hot - s.PawR;
            Put(s, ref p, 1, new V3(x - 42, 0, 30 + f), new V3(x - 16, 0, 22), new V3(x - 5, 0, 38), new V3(x, 3.6, 8), new V3(x - 62, 9, 34 + 2 * f)); p.HL += new V3(0, 0, 2.5 * S(t + 0.3)); p.HR += new V3(0, 0, -2.5 * S(t + 0.3)); p.ToeUp = -1; p.Eye = 0; p.EarBack += 30 * D; p.EarSwing += 14 * D; p.HeadZ += 0.8 * S(2 * t);
        }

        /// <summary>Two-legged toddling for the teddy bear.</summary>
        static void Stroll(double t, Species s, ref Pose p, double k)
        {
            p.HL = Foot(t, 6 * k, 5 * k, 0.55); p.HR = Foot(t + 0.5, 6 * k, 5 * k, 0.55); p.RootRoll += 8 * D * S(t + 0.05); p.Lift += 1.4 * k * Math.Abs(S(t)); p.Roll -= 6 * D * S(t); p.Yaw += 5 * D * S(t);
            if (k < 1.5) { p.FL += new V3(-8 * S(t), 0, 1.5 * Math.Abs(S(t))); p.FR += new V3(8 * S(t), 0, 1.5 * Math.Abs(S(t))); }
            else { p.FL += new V3(5, -5, 26 + 5 * S(2 * t)); p.FR += new V3(5, 5, 26 - 5 * S(2 * t)); p.ChestX += 4; p.HeadX += 3; p.Mouth += 0.4; p.Happy = 1; }          // arms up!
        }

        /// <summary>Bunny hop, used for both walking and running.</summary>
        static void Hop(double t, Species s, ref Pose p, double amt)
        {
            double air = U.Bump(t, 0.22, 0.80), crouch = U.Bump(t, -0.16, 0.24) + U.Bump(t, 0.82, 1.18); amt *= 0.55 + 0.45 * s.Bounce;
            p.Lift += 13 * amt * s.Bounce * air; p.RootPitch += amt * U.Key(t, 0, 0, 0.22, -15 * D, 0.5, 0, 0.74, 13 * D, 0.92, 0, 1, 0); p.HipZ -= 3.0 * crouch; p.ChestZ -= 2.4 * crouch;
            double hx = U.Key(t, 0, 5, 0.26, -9, 0.42, -10, 0.80, 8, 1, 5) * amt, fx = U.Key(t, 0, -3, 0.2, 0, 0.5, 9, 0.76, 8, 1, -3) * amt, hz = 4 * U.Bump(t, 0.3, 0.7), fz = 5 * U.Bump(t, 0.12, 0.7);
            p.HL = p.HR = new V3(hx, 0, hz); p.FL = p.FR = new V3(fx, 0, fz); p.EarSwing += amt * U.Key(t, 0, 6 * D, 0.3, 40 * D, 0.55, 14 * D, 0.8, -16 * D, 1, 6 * D); p.EarOut += s.Ear == EarKind.Lop ? 0.55 * air * amt : 0; p.HeadZ += amt * (-1.5 * crouch + 1.0 * air);
        }

        // ------------------------------------------------------------------ resting

        static void SitFn(double t, Species s, ref Pose p)
        {
            RestBase(s, ref p, 1); Breathe(t, ref p, 1);
            p.TailYC += (s.Wag > 1.5 ? 6 * S(4 * t) : 3 * S(t)) * D; p.TailY += s.Wag > 1.5 ? 14 * D * S(4 * t - 0.1) : 0;
            p.Yaw += 9 * D * U.Key(t, 0, 0, 0.25, 0, 0.35, 1, 0.55, 1, 0.65, -0.6, 0.85, -0.6, 0.95, 0, 1, 0); p.Eye = 1 - U.Bump(t, 0.28, 0.33) - U.Bump(t, 0.88, 0.93); p.EarR += 0.4 * U.Bump(t, 0.45, 0.5);
            Moves.Snack(t, s, ref p, 1);
        }

        static void LoadingFn(double t, Species s, ref Pose p)
        {
            p.Spinner = 1; if (s.LoadProp == PropKind.Wheel) { Moves.Wheel(t, s, ref p); return; }
            RestBase(s, ref p, 1); Breathe(t, ref p, 1); p.Roll += 9 * D * S(t); p.HeadZ += 0.8 * C(2 * t); p.Pitch -= 5 * D; p.TailYC += 5 * D * S(2 * t);
            if (s.Rest == RestKind.Upright) Moves.Snack(t, s, ref p, 1); else p.FR += new V3(1, 0, 3.6 * Math.Max(0, S(4 * t)));        // impatient toe tapping
            p.Eye = 1 - U.Bump(t, 0.45, 0.51);
        }

        static void LieDownFn(double t, Species s, ref Pose p)
        {
            Pose a = p, b = p; double sit = U.Key(t, 0, 0, 0.32, 1); RestBase(s, ref a, sit); NapBase(s, ref b, 1); b.Eye = 0; p = Pose.Lerp(a, b, U.Key(t, 0.46, 0, 0.96, 1));
            p.Mouth += 0.85 * U.Bump(t, 0.28, 0.6); p.Pitch -= 10 * D * U.Bump(t, 0.28, 0.6); p.Eye = U.Key(t, 0, 1, 0.3, 0.8, 0.42, 0.1, 0.56, 0.5, 0.8, 0.3, 0.95, 0);      // yawn
        }

        static void SleepFn(double t, Species s, ref Pose p)
        {
            NapBase(s, ref p, 1); p.Puff += 0.028 * S(t); if (s.Nap != NapKind.Back && s.Nap != NapKind.Side) { p.HipZ += 0.5 * S(t); p.ChestZ += 0.5 * S(t); p.HeadZ += 0.35 * S(t - 0.08); }
            if (s.Nap == NapKind.Nod) { p.Pitch += 5 * D * S(t); p.HeadZ -= 1.2 * S(t); }
            if (s.Nap == NapKind.Side || s.Nap == NapKind.Back) { double tw = S(9 * t) * U.Bump(t, 0.55, 0.85); p.FR += new V3(2.4 * tw, 0, 0); p.HL += new V3(-2.4 * tw, 0, 0); }       // dreaming of running
            p.EarL += 0.3 * U.Bump(t, 0.7, 0.76); p.Eye = 0; p.Zzz = 1;
        }

        static void WakeUpFn(double t, Species s, ref Pose p)
        {
            Pose a = p, b = p; NapBase(s, ref a, 1); a.Eye = 0; Bow(s, ref b, U.Key(t, 0.14, 0, 0.42, 1, 0.66, 1, 0.92, 0)); p = Pose.Lerp(a, b, U.Key(t, 0.08, 0, 0.36, 1));
            p.Eye = U.Key(t, 0, 0, 0.16, 0.25, 0.3, 0.8, 0.42, 0.1, 0.62, 0.1, 0.78, 1); p.Mouth += 0.9 * U.Key(t, 0.36, 0, 0.48, 1, 0.6, 1, 0.7, 0); p.Roll += 6 * D * S(3 * t) * U.Bump(t, 0.78, 1); p.Zzz = U.Key(t, 0, 1, 0.12, 0);
        }

        /// <summary>Chest down, bottom up. (The teddy bear reaches for the sky instead.)</summary>
        public static void Bow(Species s, ref Pose p, double k)
        {
            if (s.Biped) { p.FL += new V3(-2 * k, -4 * k, 40 * k); p.FR += new V3(-2 * k, 4 * k, 40 * k); p.ChestZ += 2.5 * k; p.HeadZ += 1.5 * k; p.Pitch -= 14 * D * k; return; }
            p.ChestDrop += 0.82 * k; p.ChestX += 1.5 * k; p.HipZ += 2.2 * k; p.HipX -= k; p.FL += new V3(14 * k, 0.5 * k, 0); p.FR += new V3(14 * k, -0.5 * k, 0); p.HL += new V3(-2.5 * k, 0, 0); p.HR += new V3(-2.5 * k, 0, 0);
            p.HeadX += 2 * k; p.HeadZ -= 5 * k; p.Pitch -= 7 * D * k; p.EarBack += 16 * D * k; p.TailP += 14 * D * k;
        }

        static void StretchFn(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0, 0, 0.3, 1, 0.72, 1, 1, 0); Bow(s, ref p, k); p.HeadZ += 0.3 * S(5 * t) * k; p.TailY += 8 * D * S(2 * t) * k; p.HipY += 0.8 * S(2 * t) * k; p.Eye = U.Key(t, 0, 1, 0.3, 1, 0.42, 0.05, 0.62, 0.05, 0.75, 1);
        }

        // ------------------------------------------------------------------ clicks

        static void PawOne(double t, Species s, ref Pose p, int side)
        {
            double up = U.Key(t, 0, 0, 0.26, 1, 0.34, 1, 0.5, 0), hit = U.Key(t, 0.34, 0, 0.5, 1, 0.66, 1, 1, 0), g = s.PawK; int paw = side > 0 ? 1 : 0;
            p.Tap = U.Key(t, 0.44, 0, 0.5, 1, 0.92, 0); p.Roll += side * (5 * up - 4 * hit) * D * g; p.Pitch += (-6 * up + 9 * hit) * D * g; p.TailY += side * 12 * D * up; p.TailP += 6 * D * up;
            if (s.Rest == RestKind.Upright || s.Biped)
            {
                // sits (or stands) and slaps the floor with one hand
                if (!s.Biped) Upright(s, ref p, 1); V3 v = paw == 0 ? p.FL : p.FR, hi = PawAt(s, paw, s.Hot - 4, side * s.ChestR * 0.85, s.HeadZ * (s.Biped ? 0.95 : 1.1)), lo = PawAt(s, paw, s.Hot + 2, side * 5, s.PawR * 0.9);
                v = V3.Lerp(V3.Lerp(v, hi, up), lo, hit); if (paw == 0) p.FL = v; else p.FR = v; p.ChestX += 7 * hit - 2 * up; p.ChestZ -= 6 * hit; p.HeadX += 3 * hit; p.HeadZ -= 3 * hit; return;
            }
            V3 o = new V3(5 * up + 6.5 * hit, -side * 1.5 * hit, (21 * up) * g + 1.2 * hit); if (side > 0) p.FR = o; else p.FL = o;
            p.ChestZ += (2.2 * up - 1.6 * hit) * g; p.ChestY -= side * 1.6 * up; p.HipX -= 1.0 * up; p.ChestX += -1.2 * up + 1.4 * hit; p.HeadZ += (1.0 * up - 2.0 * hit) * g; p.HeadX += -1.0 * up + 1.4 * hit;
        }
        static void PawLFn(double t, Species s, ref Pose p) { PawOne(t, s, ref p, -1); }
        static void PawRFn(double t, Species s, ref Pose p) { PawOne(t, s, ref p, 1); }

        static void PawBothFn(double t, Species s, ref Pose p)
        {
            double up = U.Key(t, 0, 0, 0.28, 1, 0.52, 1, 0.64, 0), hit = U.Key(t, 0.52, 0, 0.64, 1, 0.76, 1, 1, 0), wig = 1.6 * S(4 * t) * up; p.Tap = U.Key(t, 0.58, 0, 0.64, 1, 0.98, 0); p.Pitch += (-7 * up + 9 * hit) * D; p.EarOut += 6 * D * up; p.TailP -= 12 * D * up; p.Lift += 1.6 * U.Bump(t, 0.5, 0.64);
            if (s.Rest == RestKind.Upright || s.Biped)
            {
                if (!s.Biped) Upright(s, ref p, 1); double x = s.Hot;
                p.FL = V3.Lerp(V3.Lerp(p.FL, PawAt(s, 0, x - 8, -s.ChestR - 5, s.HeadZ * 1.15 + wig), up), PawAt(s, 0, x + 2, -6, s.PawR * 0.9), hit); p.FR = V3.Lerp(V3.Lerp(p.FR, PawAt(s, 1, x - 8, s.ChestR + 5, s.HeadZ * 1.15 - wig), up), PawAt(s, 1, x + 2, 6, s.PawR * 0.9), hit);
                p.ChestX += 7 * hit - 2 * up; p.ChestZ -= 6 * hit; p.HeadX += 3 * hit; p.HeadZ -= 3 * hit; return;
            }
            double l = Long(s) / 25; p.HipDrop += 0.42 * up; p.HipX += 5 * up; p.HipPuff += 0.08 * up; p.ChestX += -11 * l * up + 1.5 * hit; p.ChestZ += 15 * up - 3.5 * hit; p.HeadX += -6 * up + 1.5 * hit; p.HeadZ += -1 * up - 2.5 * hit;
            p.FL = new V3(-3 * up + 6 * hit, -10 * up, (36 + wig) * up); p.FR = new V3(-3 * up + 6 * hit, 10 * up, (36 - wig) * up); p.HL += new V3(6 * up, -2 * up, 0); p.HR += new V3(6 * up, 2 * up, 0);
        }

        // ------------------------------------------------------------------ feelings

        static void DizzyFn(double t, Species s, ref Pose p)
        {
            double spin = U.Bump(t, 0, 0.32), wob = U.Bump(t, 0.26, 0.40), back = U.Key(t, 0.36, 0, 0.47, 1, 0.80, 1, 0.92, 0), tw = S(10 * t) * U.Bump(t, 0.50, 0.80); p.RootYaw = 2 * U.Tau * U.Key(t, 0, 0, 0.30, 1);
            p.HL = Foot(6 * t, 3 * spin, 4 * spin, 0.5); p.HR = Foot(6 * t + 0.5, 3 * spin, 4 * spin, 0.5); if (!s.Biped) { p.FR = Foot(6 * t, 3 * spin, 4 * spin, 0.5); p.FL = Foot(6 * t + 0.5, 3 * spin, 4 * spin, 0.5); }
            p.RootRoll = 14 * D * S(9 * t) * wob; OnBack(s, ref p, back); p.Lift += 7 * U.Bump(t, 0.36, 0.47) + 1.8 * U.Bump(t, 0.47, 0.54); p.Roll += 8 * D * S(3 * t) * back;
            p.FL += new V3((4 + 2 * tw) * back, 0, 1.5 * tw * back); p.FR += new V3((-1 - 2 * tw) * back, 0, -1.5 * tw * back); p.HL += new V3((2 - 2 * tw) * back, 0, 0); p.HR += new V3((-3 + 2 * tw) * back, 0, 0); p.TailYC += 4 * D * tw * back;
            p.Dizzy = U.Key(t, 0.10, 0, 0.22, 1, 0.84, 1, 0.92, 0); p.Stars = U.Key(t, 0.44, 0, 0.52, 1, 0.80, 1, 0.92, 0); p.Mouth += 0.35 * back; p.Tongue += 0.7 * back; p.Roll += 8 * D * S(5 * t) * U.Bump(t, 0.9, 1);
        }

        static void PurrFn(double t, Species s, ref Pose p)
        {
            p.RootYaw = U.Tau * U.Key(t, 0.05, 0, 0.92, 1); double k = U.Key(t, 0, 0, 0.1, 1, 0.88, 1, 1, 0), st = 5 * t, a = 2.5 * k, l = 3.5 * k;
            p.HL = Foot(st, a, l, 0.6); p.HR = Foot(st + 0.5, a, l, 0.6); if (s.Biped) { p.FL += new V3(9, 9, 12) * k; p.FR += new V3(9, -9, 12) * k; } else { p.FL = Foot(st + 0.75, a, l, 0.6); p.FR = Foot(st + 0.25, a, l, 0.6); }
            p.Side += 0.45 * S(22 * t) * k; p.Happy = k; p.Blush = k; p.Hearts = k; p.Shake = k;                                    // the purr itself
            p.HeadZ += 1.2 * k + 0.6 * S(4 * t) * k; p.Roll += 8 * D * S(2 * t) * k; p.Pitch -= 5 * D * k; p.TailP += 12 * D * k; p.TailY += 10 * D * S(3 * t) * k * (s.Wag > 1.5 ? 2 : 1); p.EarOut += 5 * D * k; if (s.Gait == Gait.Hop) p.Lift += 5 * Math.Abs(S(3 * t)) * k;
        }

        static void MeowFn(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0, 0, 0.16, 1, 0.80, 1, 1, 0), open = U.Key(t, 0.06, 0, 0.2, 1, 0.34, 0.8, 0.5, 1, 0.74, 0.9, 0.86, 0); if (s.Rest == RestKind.Upright) Upright(s, ref p, 1);
            p.Pitch -= s.CallPitch * D * k; p.HeadZ += 1.8 * k + 0.5 * S(4 * t) * k; p.HeadX -= 0.8 * k * s.CallPitch / 13; p.ChestZ += 0.8 * k; p.Mouth += open; p.Happy = U.Key(t, 0.08, 0, 0.2, 1, 0.8, 1, 0.9, 0);
            p.EarBack += 9 * D * k; p.EarOut += 9 * D * k; p.TailY += 8 * D * S(2 * t) * (1 + s.Wag); p.Bubble = U.Key(t, 0.04, 0, 0.16, 1, 0.84, 1, 0.96, 0); p.Lift += s.Bounce > 1.4 ? 4 * Math.Abs(S(1.5 * t)) * k : 0;
        }

        static void RollFn(double t, Species s, ref Pose p) { Ball(s, ref p, 1); p.RootPitch = U.Tau * t; }

        /// <summary>Curl up into a ball (the root rotation then rolls it).</summary>
        public static void Ball(Species s, ref Pose p, double k)
        {
            double m = (s.HipX + s.ChestX) / 2, r = (s.HipR + s.MidR + s.ChestR) / 3, z = Math.Max(20, r * 1.25), h = r / 13;
            p.HipX += (m - 4 * h - s.HipX) * k; p.ChestX += (m + 5 * h - s.ChestX) * k; p.HipZ += (z - s.HipZ) * k; p.ChestZ += (z - s.ChestZ) * k; p.Puff += Math.Max(0.1, 0.34 - (r - 13) * 0.03) * k;
            p.HeadX += (m + 6 * h - (m + 5 * h + s.HeadX - s.ChestX)) * k; p.HeadZ += (z + 4 - (z + s.HeadZ - s.ChestZ)) * k; p.Pitch += 26 * D * k;
            p.FL += (PawAt(s, 0, m + 6, -s.FrontY * 0.8, z - 7)) * k; p.FR += (PawAt(s, 1, m + 6, s.FrontY * 0.8, z - 7)) * k; p.HL += (PawAt(s, 2, m + 2, -s.HindY * 0.9, z - 9)) * k; p.HR += (PawAt(s, 3, m + 2, s.HindY * 0.9, z - 9)) * k;
            p.EarBack += 34 * D * k; p.EarSwing += 20 * D * k; p.TailP += (-95 * D - s.TailPitch) * k; p.TailC += (-13 * D - s.TailCurl) * k; p.Eye = U.Lerp(p.Eye, 0, k); p.Happy = U.Lerp(p.Happy, 1, k);
        }

        static void DragFn(double t, Species s, ref Pose p)
        {
            if (s.RunStyle == 2) { Cling(t, s, ref p); return; }
            if (s.Biped) { Stroll(t, s, ref p, 1); p.FL = PawAt(s, 0, s.Hot + 1, -4, 9); p.FR = PawAt(s, 1, s.Hot + 1, 4, 9); p.ChestX += 8; p.ChestZ -= 8; p.HeadX += 3; p.HeadZ -= 2; return; }
            p.ChestDrop += 0.55; p.ChestX += 1; p.HipZ += 1.5; p.FL = new V3(6.5, 2.2, 0.6 * Math.Max(0, S(2 * t))); p.FR = new V3(6.5, -2.2, 0.6 * Math.Max(0, -S(2 * t))); p.HL = Foot(t, 6, 5, 0.6); p.HR = Foot(t + 0.5, 6, 5, 0.6);
            p.HipY += 1.2 * S(t); p.HeadX += 1; p.HeadZ += -3.5 + 0.5 * C(2 * t); p.Pitch += 4 * D; p.Roll += 2.5 * D * S(t); p.EarBack += 14 * D; p.TailP += 10 * D; p.TailY += 12 * D * S(t);
        }

        // ------------------------------------------------------------------ company

        static void DanceFn(double t, Species s, ref Pose p)
        {
            // two beats per loop
            bool up = s.Rest == RestKind.Upright || s.Biped; if (!s.Biped) Hands(s, ref p, up ? 1 : 0.8); double b = Math.Abs(S(t)), sw = S(t), h = up ? 0.75 : 1;
            p.ChestZ += 3.2 * b - 0.5; p.HipZ += 1.2 * b; p.HeadZ += 1.6 * b; p.Lift += (s.Biped ? 4 : 1.2) * b; p.ChestY += 2.4 * sw; p.HeadY += 1.8 * sw; p.Roll += 12 * D * sw; p.RootRoll += (s.Biped ? 9 : 5) * D * sw;
            p.FL += new V3(3, -4 * Math.Max(0, -sw), 22 * h * Math.Max(0, -sw)); p.FR += new V3(3, 4 * Math.Max(0, sw), 22 * h * Math.Max(0, sw)); p.Happy = 1; p.Blush = 0.7; p.Notes = 1; p.TailY += 24 * D * S(t + 0.1); p.EarSwing += 10 * D * S(2 * t); p.EarOut += 4 * D * b;
        }

        static void TypeFn(double t, Species s, ref Pose p)
        {
            Hands(s, ref p, 1); double a = Math.Max(0, S(t)), b = Math.Max(0, -S(t)), x = s.Hot + 1.5;
            p.FL = PawAt(s, 0, x, -4.6, 5.4 + 5 * a); p.FR = PawAt(s, 1, x, 4.6, 5.4 + 5 * b); p.ChestX += 2.5; p.ChestZ -= 1.5; p.Pitch += 11 * D; p.HeadZ += -2 + 0.7 * C(2 * t); p.Roll += 3 * D * S(t); p.Tongue += s.Dog ? 0.6 : 0; p.TailYC += 4 * D * S(t); p.Prop = 1; p.Item = PropKind.Laptop;
        }

        static void WaveFn(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0, 0, 0.16, 1, 0.84, 1, 1, 0), w = S(3.5 * t) * U.Bump(t, 0.1, 0.9); if (!s.Biped) Hands(s, ref p, k); double z = s.Biped ? s.HeadZ + 4 : s.Rest == RestKind.Upright ? UpHead(s) + 1 : s.ChestZ + 14;
            p.FR = V3.Lerp(p.FR, PawAt(s, 1, s.ChestX - (s.Biped ? 0 : 3) + s.ChestR * 0.8, s.ChestR + 5 + 4.5 * w, z + 1.5 * w), k); p.ChestY -= 1.5 * k; p.Roll += (-6 + 3 * w) * D * k; p.HeadZ += 0.8 * k;
            p.Happy = U.Key(t, 0.1, 0, 0.22, 1, 0.8, 1, 0.92, 0); p.Blush = k; p.Bubble = U.Key(t, 0.08, 0, 0.2, 1, 0.82, 1, 0.94, 0);
        }
    }
}
