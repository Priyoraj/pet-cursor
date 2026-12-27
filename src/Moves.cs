using System;

namespace PetCursor
{
    /// <summary>What makes each pet itself: one idle habit and one trick apiece, and the things some of them eat, hug or run in.</summary>
    static class Moves
    {
        const double D = U.Rad;
        static double S(double x) { return Math.Sin(x * U.Tau); }
        static double C(double x) { return Math.Cos(x * U.Tau); }

        // ================================================================== idle habits

        /// <summary>Midnight: motionless, except for the tail and one long, slow blink.</summary>
        public static void Cool(double t, Species s, ref Pose p)
        {
            Clips.Breathe(t, ref p, 0.7); p.TailY += 26 * D * S(t); p.TailYC += 5 * D * S(t - 0.22); p.TailC += 3.5 * D * S(2 * t - 0.3); p.Eye = 1 - U.Key(t, 0.30, 0, 0.40, 1, 0.46, 1, 0.58, 0); p.EarR += 0.5 * U.Bump(t, 0.72, 0.80);
        }
        /// <summary>Marmalade: sits down the moment nobody asks for anything, and thinks about food.</summary>
        public static void Lazy(double t, Species s, ref Pose p)
        {
            Clips.SitBase(s, ref p, 1); Clips.Breathe(t, ref p, 1.8); p.HipPuff += 0.04 * S(t); p.TailY += 9 * D * S(t); double lick = U.Bump(t, 0.55, 0.80); p.Tongue += lick; p.Mouth += 0.16 * lick; p.Roll += 5 * D * S(t + 0.2); p.Eye = 1 - U.Bump(t, 0.26, 0.36);
        }
        /// <summary>Latte: strikes a pose with one paw in the air.</summary>
        public static void Elegant(double t, Species s, ref Pose p)
        {
            Clips.Breathe(t, ref p, 0.6); p.FR += new V3(3, -1, 8.5 + 0.8 * S(t)); p.HeadZ += 2; p.Pitch -= 7 * D; p.Yaw += 15 * D * U.Key(t, 0, 0, 0.18, 1, 0.45, 1, 0.62, -0.7, 0.86, -0.7, 1, 0); p.TailP += 14 * D; p.TailC += 5 * D * S(t); p.TailYC += 3 * D * S(t - 0.2); p.Eye = 1 - U.Bump(t, 0.50, 0.58);
        }
        /// <summary>Biscuit: every part of the body is wagging.</summary>
        public static void Excited(double t, Species s, ref Pose p)
        {
            double w = S(6 * t); p.HipY += 2.6 * w; p.RootYaw += 4 * D * w; p.TailY += 44 * D * S(6 * t - 0.12); p.TailYC += 5 * D * S(6 * t - 0.25); p.ChestZ += 0.9 * Math.Abs(S(3 * t)); p.HeadZ += 1.3 * Math.Abs(S(3 * t)); p.Lift += 1.6 * U.Bump(U.Frac(t * 2), 0.1, 0.5); p.Tongue = 1; p.Mouth += 0.42 + 0.1 * S(8 * t); p.EarSwing += 6 * D * S(6 * t); p.Roll += 5 * D * S(t); p.Eye = 1 - U.Bump(t, 0.84, 0.90);
        }
        /// <summary>Waffle: stands to attention, with a bottom that has other plans.</summary>
        public static void Bossy(double t, Species s, ref Pose p)
        {
            double w = S(8 * t) * (U.Bump(t, 0.05, 0.45) + 0.7 * U.Bump(t, 0.62, 0.92)); Clips.Breathe(t, ref p, 0.8); p.HipY += 3.4 * w; p.HipZ += 0.5 * Math.Abs(w); p.TailY += 0.5 * w; p.EarL += 0.55 * U.Bump(t, 0.30, 0.40); p.EarR += 0.55 * U.Bump(t, 0.46, 0.56); p.HeadZ += 1.2; p.Pitch -= 4 * D; p.Yaw += 13 * D * U.Key(t, 0, 0, 0.5, 0, 0.58, 1, 0.76, 1, 0.84, -1, 0.95, -1, 1, 0); p.Eye = 1 - U.Bump(t, 0.90, 0.96);
        }
        /// <summary>Domino: cannot stand still, not even for this.</summary>
        public static void Restless(double t, Species s, ref Pose p)
        {
            double a = S(4 * t), l = 7; p.FL += new V3(1.5 * Math.Max(0, a), 0, l * Math.Max(0, a)); p.FR += new V3(1.5 * Math.Max(0, -a), 0, l * Math.Max(0, -a)); p.HL += new V3(0, 0, 3 * Math.Max(0, -a)); p.HR += new V3(0, 0, 3 * Math.Max(0, a)); p.ChestZ += 1.4 * Math.Abs(a); p.HeadZ += 1.6 * Math.Abs(a);
            p.Yaw += 26 * D * U.Key(t, 0, 0, 0.08, 1, 0.24, 1, 0.31, -0.8, 0.50, -0.8, 0.57, 0.4, 0.72, 0.4, 0.80, -0.3, 0.94, -0.3, 1, 0); p.TailY += 40 * D * S(8 * t); p.TailYC += 6 * D * S(8 * t - 0.2); p.EarSwing += 8 * D * S(4 * t); p.Tongue = 0.8; p.Mouth += 0.35;
        }
        /// <summary>Koda: tilts the head one way, then the other, to understand everything deeply.</summary>
        public static void Curious(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0, 0, 0.09, 1, 0.40, 1, 0.50, -1, 0.86, -1, 0.96, 0); Clips.Breathe(t, ref p, 1); p.Roll += 19 * D * k; p.HeadY += 1.5 * k; p.Yaw += 5 * D * k; p.EarL += 0.25 * Math.Max(0, k); p.EarR += 0.25 * Math.Max(0, -k); p.TailY += 8 * D * S(2 * t); p.ChestZ += 1; p.Eye = 1 - U.Bump(t, 0.43, 0.48);
        }
        /// <summary>Mochi: the nose never stops, the ears are on patrol.</summary>
        public static void Twitchy(double t, Species s, ref Pose p)
        {
            double up = U.Key(t, 0.44, 0, 0.50, 1, 0.80, 1, 0.92, 0); p.Sniff = S(13 * t) * (1 - 0.8 * U.Bump(t, 0.46, 0.60)); Clips.Breathe(3 * t, ref p, 0.6); p.EarL += 0.55 * U.Key(t, 0, 0, 0.14, 1, 0.34, 1, 0.44, 0); p.EarR += 0.55 * U.Key(t, 0.18, 0, 0.30, -0.7, 0.42, 0); p.ChestZ += 5 * up; p.ChestX -= 3 * up; p.HeadZ += 1.5 * up; p.FL += new V3(0, 0, 6 * up); p.FR += new V3(0, 0, 6 * up); p.EarOut -= 6 * D * up; p.Yaw += 20 * D * U.Key(t, 0.52, 0, 0.58, 1, 0.68, 1, 0.74, -1, 0.82, 0); p.Eye = 1.05 - U.Bump(t, 0.20, 0.25);
        }
        /// <summary>Cocoa: sways, nods off, jerks awake, repeats.</summary>
        public static void Sleepy(double t, Species s, ref Pose p)
        {
            double nod = U.Key(t, 0.05, 0, 0.52, 1, 0.58, 0); Clips.Breathe(t, ref p, 1.3); p.Pitch += 20 * D * nod; p.HeadZ -= 4 * nod; p.RootRoll += 3 * D * S(t); p.Roll += 5 * D * S(t + 0.1); p.Eye = U.Key(t, 0, 1, 0.42, 0.12, 0.54, 0, 0.59, 1.1, 0.7, 1); p.EarL += 1.1 * U.Bump(t, 0.60, 0.86); p.Lift += 2.2 * U.Bump(t, 0.56, 0.66); p.Mouth += 0.8 * U.Bump(t, 0.74, 0.97);
        }
        /// <summary>Bao, Peanut: sit up and eat.</summary>
        public static void Eating(double t, Species s, ref Pose p) { Clips.Upright(s, ref p, 1); Clips.Breathe(t, ref p, 1.2); Snack(t, s, ref p, 1); p.Eye = 1 - U.Bump(t, 0.62, 0.70); }

        /// <summary>Teddy: a toy that is trying very hard to stand still.</summary>
        public static void Plush(double t, Species s, ref Pose p)
        {
            p.RootRoll += 4.5 * D * S(t); p.Roll += 9 * D * S(t + 0.12); p.FL += new V3(2 * S(t), -1.5 * Math.Abs(S(t)), 1.5 * S(t)); p.FR += new V3(-2 * S(t), 1.5 * Math.Abs(S(t)), -1.5 * S(t)); p.HeadZ += 0.4 * S(2 * t);
        }
        /// <summary>Gumdrop: awake in theory.</summary>
        public static void Dozing(double t, Species s, ref Pose p)
        {
            Clips.Upright(s, ref p, 1); Clips.Breathe(t, ref p, 1.4); Snack(t, s, ref p, 1); p.Eye = U.Key(t, 0, 1, 0.40, 0.10, 0.62, 0, 0.70, 0.9, 0.82, 1); p.Pitch += 7 * D * U.Key(t, 0.2, 0, 0.6, 1, 0.68, 0); p.HeadZ -= 1.6 * U.Key(t, 0.2, 0, 0.6, 1, 0.68, 0);
        }
        /// <summary>Maple: head low, tail sweeping, checking whether anyone is looking.</summary>
        public static void Sly(double t, Species s, ref Pose p)
        {
            Clips.Breathe(t, ref p, 0.7); p.HeadZ -= 5; p.HeadX += 3; p.Yaw += 32 * D * U.Key(t, 0, 0, 0.10, 1, 0.36, 1, 0.48, -0.8, 0.80, -0.8, 0.92, 0); p.Roll += 4 * D * S(t); p.TailY += 24 * D * S(t); p.TailYC += 5 * D * S(t - 0.25); p.TailP += 6 * D * S(2 * t); p.ChestZ -= 1; p.EarL += 0.3 * U.Bump(t, 0.4, 0.5); p.Eye = 1 - U.Bump(t, 0.42, 0.47); p.FL += new V3(2.5, 0, 5 * U.Bump(t, 0.12, 0.34));
        }
        /// <summary>Truffle: nose to the ground, something smells wonderful.</summary>
        public static void Snuffle(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0, 0, 0.12, 1, 0.60, 1, 0.74, 0); p.HeadZ -= 13 * k; p.HeadX += 4 * k; p.Pitch += 20 * D * k; p.Yaw += 12 * D * S(2 * t) * k; p.Sniff = S(10 * t) * k; p.HeadZ += 0.8 * S(5 * t) * k; p.ChestZ -= 1.4 * k; p.TailY += 0.7 * S(4 * t); p.EarSwing += 8 * D * S(2 * t); p.Happy = U.Key(t, 0.76, 0, 0.80, 1, 0.95, 1, 1, 0); p.Lift += 2 * U.Bump(t, 0.76, 0.90);
        }

        // ================================================================== food and furniture

        /// <summary>Puts a pet's favourite thing in its hands. Does nothing for pets that keep all four paws on the floor.</summary>
        public static void Snack(double t, Species s, ref Pose p, double k)
        {
            if (s.Snack == PropKind.None) return; p.Prop = Math.Max(p.Prop, k); p.Item = s.Snack;
            double x = Clips.UpHipX(s) - 0.5 + s.ChestR, tz = Clips.UpHead(s);
            if (s.Snack == PropKind.Bamboo)
            {
                // a bite, then a good long chew
                double chew = S(7 * t) * U.Clamp01((t - 0.2) * 9) * U.Clamp01((0.97 - t) * 12), bite = U.Key(t, 0, 0, 0.09, 1, 0.17, 1, 0.27, 0), low = s.HeadRz * 1.42 - 8.5 * bite;
                Hold(s, ref p, k, x + 5, 8.5, tz - low, -10.5, tz - low - 5); p.Mouth += (0.20 + 0.16 * chew + 0.2 * bite) * k; p.Cheeks += (0.45 + 0.35 * chew) * k; p.HeadZ += (0.5 * chew - 2 * bite) * k; p.Pitch += (3 + 5 * bite) * D * k; p.Roll += 3 * D * S(t) * k;
            }
            else if (s.Snack == PropKind.Seed)
            {
                double nib = S(9 * t); Hold(s, ref p, k, x + 4, 3.6, tz - s.HeadRz * 1.02 + 0.7 * nib, -3.6, tz - s.HeadRz * 1.02 + 0.7 * nib); p.Mouth += (0.13 + 0.12 * nib) * k; p.Cheeks += (0.55 + 0.2 * nib) * k; p.Sniff += 0.6 * S(9 * t) * k; p.HeadZ += 0.5 * nib * k; p.Pitch += 3 * D * k;
            }
            else if (s.Snack == PropKind.Trunk) Hug(s, ref p, k, 0);
        }
        static void Hold(Species s, ref Pose p, double k, double x, double yr, double zr, double yl, double zl)
        {
            p.FR = V3.Lerp(p.FR, Clips.PawAt(s, 1, x, yr, zr), k); p.FL = V3.Lerp(p.FL, Clips.PawAt(s, 0, x, yl, zl), k);
        }
        /// <summary>Arms and legs around a tree trunk at its right side, cheek resting against the bark.</summary>
        static void Hug(Species s, ref Pose p, double k, double up)
        {
            double tx = s.Hot - 9, ty = s.HipR * 0.98, z = Clips.UpChest(s); p.PropY = ty; p.HipY += 2.5 * k; p.ChestY += 5 * k; p.HeadY += 0.5 * k; p.HeadX += 1.5 * k; p.Roll += 13 * D * k; p.Yaw -= 8 * D * k; p.ToeUp -= 0.5 * k; p.Lift += (3 + up) * k;
            p.FR = V3.Lerp(p.FR, Clips.PawAt(s, 1, tx + 5, ty + 5, z + 5), k); p.FL = V3.Lerp(p.FL, Clips.PawAt(s, 0, tx + 7.5, ty - 4, z - 3), k); p.HR = V3.Lerp(p.HR, Clips.PawAt(s, 3, tx + 5, ty + 2, 9), k); p.HL = V3.Lerp(p.HL, Clips.PawAt(s, 2, tx + 9, ty - 8, 6), k);
        }
        /// <summary>Peanut's idea of waiting: a run in the wheel.</summary>
        public static void Wheel(double t, Species s, ref Pose p)
        {
            double q = 5; p.Prop = 1; p.Item = PropKind.Wheel; p.HL = Clips.Foot(8 * t, q, 4, 0.5); p.FR = Clips.Foot(8 * t, q, 4, 0.5); p.HR = Clips.Foot(8 * t + 0.5, q, 4, 0.5); p.FL = Clips.Foot(8 * t + 0.5, q, 4, 0.5); p.Lift += 4 + 0.8 * C(16 * t); p.EarBack += 16 * D; p.HeadX += 2; p.HeadZ += 0.8 * C(16 * t); p.TailY += 0.2 * S(8 * t); p.Mouth += 0.2;
        }

        // ================================================================== tricks

        /// <summary>Midnight: crouch, wiggle, pounce.</summary>
        public static void Pounce(double t, Species s, ref Pose p)
        {
            double c = U.Key(t, 0, 0, 0.12, 1, 0.42, 1, 0.50, 0), air = U.Bump(t, 0.45, 0.75), land = U.Bump(t, 0.72, 0.92);
            p.ChestDrop += 0.66 * c + 0.4 * land; p.HeadZ -= 7 * c + 3 * land; p.HeadX += 3 * c; p.HipZ += 1.5 * c; p.HipY += 3 * S(10 * t) * c * U.Clamp01((t - 0.16) * 8); p.TailP -= 30 * D * c; p.TailYC += 6 * D * S(5 * t) * c; p.FL += new V3(5 * c, 0, 0); p.FR += new V3(5 * c, 0, 0);
            p.Lift += 34 * air; p.RootPitch += U.Key(t, 0.45, 0, 0.53, -26 * D, 0.67, 24 * D, 0.77, 0); p.FL += new V3(11 * air, 0, 4 * air); p.FR += new V3(11 * air, 0, 4 * air); p.HL += new V3(-12 * air, 0, 3 * air); p.HR += new V3(-12 * air, 0, 3 * air); p.Tap = U.Key(t, 0.72, 0, 0.76, 1, 0.94, 0); p.EarBack += 14 * D * air; p.Eye = 1.1;
        }
        /// <summary>Marmalade: the belly is presented for rubbing.</summary>
        public static void BellyRub(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0, 0, 0.18, 1, 0.84, 1, 1, 0), w = S(5 * t) * U.Bump(t, 0.2, 0.85); Clips.OnBack(s, ref p, k); p.RootYaw += 9 * D * w; p.Side += 1.5 * w; p.Roll += 9 * D * w; p.FL += new V3(-5 * k + 3 * w, 2 * k, 5 * k); p.FR += new V3(-5 * k - 3 * w, -2 * k, 5 * k); p.HL += new V3(5 * k - 2 * w, -3 * k, 3 * k); p.HR += new V3(5 * k + 2 * w, 3 * k, 3 * k); p.TailY += 14 * D * S(2 * t) * k; p.Happy = k; p.Blush = k; p.Hearts = k; p.Lift += 2.5 * U.Bump(t, 0.16, 0.26);
        }
        /// <summary>Latte: head toss, chin up, sparkle.</summary>
        public static void Diva(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0, 0, 0.14, 1, 0.86, 1, 1, 0); Clips.SitBase(s, ref p, k); p.Pitch -= 28 * D * U.Bump(t, 0.16, 0.46) + 9 * D * k; p.Roll += 20 * D * U.Key(t, 0.14, 0, 0.24, -1, 0.42, 1, 0.56, 0.5, 0.86, 0.5, 1, 0); p.Yaw += 24 * D * U.Key(t, 0.16, 0, 0.26, -1, 0.44, 0.7, 0.86, 0.7, 1, 0); p.HeadZ += 2 * k; p.EarBack += 16 * D * U.Bump(t, 0.2, 0.44); p.Happy = U.Key(t, 0.46, 0, 0.50, 1, 0.86, 1, 0.92, 0); p.FR += new V3(3, 0, 9) * U.Key(t, 0.44, 0, 0.56, 1, 0.84, 1, 0.94, 0); p.Sparkle = U.Key(t, 0.40, 0, 0.50, 1, 0.88, 1, 1, 0); p.Eye = 1 - U.Bump(t, 0.16, 0.46);
        }
        /// <summary>Biscuit: play bow, then two big happy jumps.</summary>
        public static void PlayBow(double t, Species s, ref Pose p)
        {
            double b = U.Key(t, 0, 0, 0.10, 1, 0.44, 1, 0.52, 0), j = U.Bump(t, 0.52, 0.74), j2 = U.Bump(t, 0.76, 0.96); Clips.Bow(s, ref p, b); p.TailY += 48 * D * S(10 * t); p.HipY += 3 * S(10 * t) * b; p.Lift += 20 * j + 13 * j2; p.RootPitch -= 9 * D * (j + j2); p.RootRoll += 7 * D * (j - j2);
            p.FL += new V3(5, -2, 9) * (j + j2); p.FR += new V3(5, 2, 9) * (j + j2); p.HL += new V3(-5, 0, 0) * (j + j2); p.HR += new V3(-5, 0, 0) * (j + j2); p.EarOut += 0.7 * (j + j2); p.EarSwing += 14 * D * S(3 * t); p.Tongue = 1; p.Mouth += 0.55; p.Happy = U.Key(t, 0.5, 0, 0.54, 1, 0.95, 1, 1, 0);
        }
        /// <summary>Waffle: turns around and shakes the famous fluffy bottom, checking over the shoulder that you are watching.</summary>
        public static void BumWiggle(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0, 0, 0.18, 1, 0.82, 1, 1, 0), w = S(9 * t) * U.Key(t, 0.18, 0, 0.24, 1, 0.76, 1, 0.82, 0); p.RootYaw -= 172 * D * k; p.HipY += 5.4 * w; p.HipZ += 1.8 * U.Key(t, 0.18, 0, 0.24, 1, 0.76, 1, 0.82, 0) + 0.8 * Math.Abs(w); p.ChestDrop += 0.28 * k; p.Yaw -= 62 * D * k; p.HeadY -= 6 * k; p.HeadZ += 2 * k; p.Happy = U.Key(t, 0.3, 0, 0.36, 1, 0.74, 1, 0.8, 0); p.Blush = k; double st = U.Bump(t, 0, 0.2) + U.Bump(t, 0.8, 1); p.HL = Clips.Foot(8 * t, 2.5 * st, 3 * st, 0.6); p.HR = Clips.Foot(8 * t + 0.5, 2.5 * st, 3 * st, 0.6); p.FL = Clips.Foot(8 * t + 0.5, 2.5 * st, 3 * st, 0.6); p.FR = Clips.Foot(8 * t, 2.5 * st, 3 * st, 0.6);
        }
        /// <summary>Domino: that tail is not going to catch itself.</summary>
        public static void TailChase(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0, 0, 0.08, 1, 0.68, 1, 0.78, 0); p.RootYaw += 3 * U.Tau * U.Key(t, 0.04, 0, 0.74, 1); p.MidY -= 7 * k; p.ChestY += 3 * k; p.HeadY += 11 * k; p.HeadX -= 7 * k; p.HeadZ -= 6 * k; p.Yaw += 74 * D * k; p.HipY += 3 * k; p.TailY += 62 * D * k; p.TailYC += 6 * D * k + 3 * D * S(6 * t) * k; double q = 9 * t; p.HL = Clips.Foot(q, 6 * k, 7 * k, 0.45); p.HR = Clips.Foot(q + 0.5, 6 * k, 7 * k, 0.45); p.FL = Clips.Foot(q + 0.5, 6 * k, 7 * k, 0.45); p.FR = Clips.Foot(q, 6 * k, 7 * k, 0.45); p.Lift += 2.4 * Math.Abs(S(q)) * k; p.Mouth += 0.4; p.Tongue = 0.9;
            double z = U.Key(t, 0.74, 0, 0.80, 1, 0.94, 1, 1, 0); p.Dizzy = z; p.Stars = z; p.RootRoll += 9 * D * S(4 * t) * z; p.Roll += 14 * D * S(4 * t + 0.2) * z;
        }
        /// <summary>Koda: a howl for the whole neighbourhood.</summary>
        public static void Howl(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0, 0, 0.18, 1, 0.86, 1, 1, 0), o = U.Key(t, 0.18, 0, 0.28, 1, 0.82, 0.9, 0.88, 0); Clips.SitBase(s, ref p, k); p.Pitch -= 50 * D * k; p.HeadX -= 7 * k; p.HeadZ += 1.5 * k + 0.5 * S(8 * t) * o; p.EarBack += 26 * D * k; p.Mouth += 0.62 * o; p.Eye = 1 - U.Key(t, 0.12, 0, 0.2, 1, 0.84, 1, 0.92, 0); p.Bubble = U.Key(t, 0.2, 0, 0.28, 1, 0.84, 1, 0.94, 0); p.ChestZ += 1.5 * o; p.Yaw += 6 * D * S(2 * t) * o;
        }
        /// <summary>Mochi: a binky, the jump bunnies do when life is simply too good.</summary>
        public static void Binky(double t, Species s, ref Pose p)
        {
            double c = U.Bump(t, 0.0, 0.20), a = U.Bump(t, 0.16, 0.56), c2 = U.Bump(t, 0.54, 0.68), b = U.Bump(t, 0.64, 0.88); p.HipZ -= 4 * (c + c2); p.ChestZ -= 3 * (c + c2); p.HeadZ -= 3 * (c + c2); p.Lift += 40 * a + 18 * b; p.RootYaw += U.Tau * U.Key(t, 0.20, 0, 0.52, 1); p.RootRoll += 30 * D * S((t - 0.16) / 0.4) * (a > 0 ? 1 : 0) - 24 * D * b; p.RootPitch += -10 * D * a;
            p.HL += new V3(-10, -5, 2) * a + new V3(-8, 3, 6) * b; p.HR += new V3(-10, 5, 2) * a + new V3(-8, -3, 6) * b; p.FL += new V3(4, -3, 6) * a; p.FR += new V3(4, 3, 6) * a; p.EarSwing += 30 * D * U.Key(t, 0.16, 0, 0.26, 1, 0.5, -0.5, 0.66, 0.9, 0.86, -0.4, 1, 0); p.EarOut += 0.3 * a; p.Happy = U.Key(t, 0.16, 0, 0.2, 1, 0.9, 1, 1, 0); p.Blush = p.Happy; p.Sparkle = 0.8 * a;
        }
        /// <summary>Cocoa: falls over sideways, fast asleep in mid-air. One eye checks whether it worked.</summary>
        public static void Flop(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0.10, 0, 0.22, 1, 0.84, 1, 0.97, 0); p.RootRoll += -10 * D * U.Bump(t, 0, 0.14); Clips.OnSide(s, ref p, k); p.Lift += 5 * U.Bump(t, 0.10, 0.22) + 2.4 * U.Bump(t, 0.22, 0.32); p.Eye = U.Key(t, 0, 1, 0.12, 0.3, 0.2, 0, 0.50, 0, 0.56, 0.8, 0.70, 0.8, 0.76, 0, 0.84, 0, 0.95, 1); p.HR += new V3(5 * U.Bump(t, 0.34, 0.48), 0, 0); p.EarL += 0.8 * U.Bump(t, 0.56, 0.70); p.Zzz = U.Key(t, 0.26, 0, 0.34, 1, 0.50, 1, 0.55, 0); p.Dizzy = 0;
        }
        /// <summary>Bao: a slow somersault, then arms up for the applause.</summary>
        public static void Somersault(double t, Species s, ref Pose p)
        {
            Pose a = p, b = p; Clips.Upright(s, ref a, 1); double up = U.Key(t, 0.68, 0, 0.78, 1, 0.92, 1, 1, 0); a.FL = V3.Lerp(a.FL, Clips.PawAt(s, 0, s.Hot - 20, -s.ChestR - 9, s.HeadZ * 1.5), up); a.FR = V3.Lerp(a.FR, Clips.PawAt(s, 1, s.Hot - 20, s.ChestR + 9, s.HeadZ * 1.5), up); Clips.Ball(s, ref b, 1); p = Pose.Lerp(a, b, U.Key(t, 0.04, 0, 0.18, 1, 0.56, 1, 0.68, 0));
            p.RootPitch = U.Tau * U.Key(t, 0.12, 0, 0.62, 1); p.Happy = U.Key(t, 0.04, 0, 0.12, 1, 0.95, 1, 1, 0); p.Sparkle = up; p.Bubble = up; p.Mouth += 0.5 * up; p.Lift += 3 * U.Bump(t, 0.6, 0.7);
        }
        /// <summary>Teddy: arms wide open, then a proper hug.</summary>
        public static void BigHug(double t, Species s, ref Pose p)
        {
            double o = U.Key(t, 0, 0, 0.18, 1, 0.40, 1, 0.52, 0), h = U.Key(t, 0.42, 0, 0.54, 1, 0.88, 1, 1, 0); V3 l0 = p.FL, r0 = p.FR; p.FL = V3.Lerp(V3.Lerp(l0, Clips.PawAt(s, 0, 9, -27, 41), o), Clips.PawAt(s, 0, 17, -3, 33), h); p.FR = V3.Lerp(V3.Lerp(r0, Clips.PawAt(s, 1, 9, 27, 41), o), Clips.PawAt(s, 1, 18, 4, 30), h);
            p.ChestX += 2 * h; p.HeadZ += 1.5 * o; p.Pitch += -8 * D * o + 8 * D * h; p.RootRoll += 7 * D * S(3 * t) * h; p.Roll += 8 * D * S(3 * t + 0.1) * h; p.Happy = h; p.Blush = Math.Max(o * 0.5, h); p.Hearts = h; p.Bubble = U.Key(t, 0.06, 0, 0.16, 1, 0.42, 1, 0.5, 0); p.Mouth += 0.35 * o;
        }
        /// <summary>Gumdrop: climbs a tree. Falls asleep. Slides back down.</summary>
        public static void TreeHug(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0, 0, 0.10, 1, 0.92, 1, 1, 0), climb = U.Key(t, 0.08, 0, 0.18, 0.33, 0.24, 0.33, 0.33, 0.67, 0.39, 0.67, 0.48, 1, 0.62, 1, 0.92, 0); Clips.Upright(s, ref p, 1); p.Prop = 1; p.Item = PropKind.Trunk; Hug(s, ref p, k, 26 * climb); double m = S(6.5 * t) * U.Bump(t, 0.06, 0.52); p.FL += new V3(0, 0, 5 * m); p.HR += new V3(0, 0, 4 * m); p.FR += new V3(0, 0, -5 * m); p.HL += new V3(0, 0, -4 * m);
            p.Eye = U.Key(t, 0, 1, 0.46, 1, 0.58, 0, 0.90, 0, 0.98, 1); p.Zzz = U.Key(t, 0.58, 0, 0.66, 1, 0.88, 1, 0.94, 0); p.Happy = 0;
        }
        /// <summary>Maple: the famous nose dive. Whatever was down there, the tail approves.</summary>
        public static void NoseDive(double t, Species s, ref Pose p)
        {
            double c = U.Key(t, 0, 0, 0.10, 1, 0.20, 1, 0.26, 0), a = U.Bump(t, 0.20, 0.50), h = U.Key(t, 0.40, 0, 0.46, 1, 0.76, 1, 0.84, 0), sh = U.Bump(t, 0.82, 1); p.ChestDrop += 0.5 * c; p.HeadZ -= 5 * c; p.HipY += 2.4 * S(12 * t) * c; p.Lift += 36 * a; p.RootPitch += U.Key(t, 0.20, 0, 0.28, -36 * D, 0.42, 64 * D, 0.76, 58 * D, 0.86, 0);
            p.HeadX += 7 * h; p.HeadZ -= 13 * h; p.Pitch += 12 * D * h; p.FL += new V3(4, -2, 9) * h; p.FR += new V3(4, 2, 9) * h; p.HL += new V3(-8, -1, 4 + 3 * S(6 * t)) * h; p.HR += new V3(-8, 1, 4 - 3 * S(6 * t)) * h; p.TailP += 26 * D * h; p.TailY += 34 * D * S(7 * t) * h; p.EarBack += 20 * D * (a + h); p.Eye = 1 - h; p.Tap = U.Key(t, 0.42, 0, 0.46, 1, 0.64, 0); p.Roll += 15 * D * S(8 * t) * sh; p.EarSwing += 12 * D * S(8 * t) * sh; p.Happy = U.Key(t, 0.88, 0, 0.92, 1, 1, 1);
        }
        /// <summary>Peanut: one seed, two seeds, all the seeds.</summary>
        public static void StuffCheeks(double t, Species s, ref Pose p)
        {
            Clips.Upright(s, ref p, 1); Snack(2 * t, s, ref p, 1); p.Prop = U.Key(t, 0, 1, 0.66, 1, 0.70, 0, 0.94, 0, 1, 1); p.Cheeks = U.Key(t, 0, 0.4, 0.12, 0.5, 0.18, 0.95, 0.34, 0.95, 0.40, 1.4, 0.56, 1.4, 0.64, 1.9, 0.88, 1.9, 0.98, 0.4); p.Happy = U.Key(t, 0.68, 0, 0.72, 1, 0.92, 1, 0.98, 0); p.Blush = p.Happy; p.Mouth *= 1 - p.Happy; p.Lift += 3 * U.Bump(U.Frac((t - 0.68) / 0.12), 0, 1) * (t > 0.68 && t < 0.92 ? 1 : 0); p.Roll += 5 * D * S(3 * t);
        }
        /// <summary>Truffle: a mud bath. The best thing in the world.</summary>
        public static void MudBath(double t, Species s, ref Pose p)
        {
            double k = U.Key(t, 0.12, 0, 0.24, 1, 0.78, 1, 0.90, 0), w = S(6 * t) * k; p.Prop = U.Key(t, 0, 0, 0.10, 1, 0.90, 1, 1, 0); p.Item = PropKind.Puddle; Clips.OnBack(s, ref p, k); p.Lift += 8 * U.Bump(t, 0.10, 0.24) + 1.5 * Math.Abs(w); p.RootYaw += 11 * D * w; p.Side += 1.8 * w; p.FL += new V3(4 * w, 0, 3 * w); p.FR += new V3(-4 * w, 0, -3 * w); p.HL += new V3(-4 * w, 0, 2 * w); p.HR += new V3(4 * w, 0, -2 * w); p.Happy = U.Key(t, 0.18, 0, 0.24, 1, 0.95, 1, 1, 0); p.Blush = k; p.Mouth += 0.45 * k; p.Tap = U.Key(t, 0.20, 0, 0.24, 1, 0.42, 0);
        }
    }
}
