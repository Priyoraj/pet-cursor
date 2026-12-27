using System;

namespace PetCursor
{
    /// <summary>Everything that can move, as offsets from the species' neutral standing pose.
    /// All numbers blend linearly, which is what makes every transition smooth.</summary>
    struct Pose
    {
        // whole body
        public double Lift, Fwd, Side, RootYaw, RootPitch, RootRoll;
        // torso (Drop: 0 = standing height, 1 = resting on the ground)
        public double HipDrop, HipX, HipY, HipZ, ChestDrop, ChestX, ChestY, ChestZ, Arch, MidX, MidY, Puff, HipPuff;
        // head
        public double HeadX, HeadY, HeadZ, Yaw, Pitch, Roll;
        // ears and tail (radians)
        public double EarBack, EarOut, EarL, EarR, EarSwing;
        public double TailP, TailC, TailY, TailYC, TailLevel;
        // paws, as offsets from where they normally stand. ToeUp: 1 = soles towards us, -1 = kicked out behind
        public V3 FL, FR, HL, HR; public double ToeUp;
        // face. Sniff wiggles the nose, Cheeks fills them with food
        public double Eye, Happy, Dizzy, Mouth, Tongue, Blush, Sniff, Cheeks;
        // effects, 0..1
        public double Hearts, Zzz, Stars, Shake, Spinner, Bubble, Tap, Notes, Startle, Sparkle, Prop;
        public PropKind Item;                   // what the pet is using (Prop = how much of it is there)
        public double PropY;                    // how far to its right side the prop stands

        public static Pose Stand() { Pose p = new Pose(); p.Eye = 1; return p; }

        public static Pose Lerp(Pose a, Pose b, double t)
        {
            if (t <= 0) return a;
            if (t >= 1) return b;
            Pose r = new Pose();
            r.Lift = L(a.Lift, b.Lift, t); r.Fwd = L(a.Fwd, b.Fwd, t); r.Side = L(a.Side, b.Side, t);
            r.RootYaw = L(a.RootYaw, b.RootYaw, t); r.RootPitch = L(a.RootPitch, b.RootPitch, t); r.RootRoll = L(a.RootRoll, b.RootRoll, t);
            r.HipDrop = L(a.HipDrop, b.HipDrop, t); r.HipX = L(a.HipX, b.HipX, t); r.HipY = L(a.HipY, b.HipY, t); r.HipZ = L(a.HipZ, b.HipZ, t);
            r.ChestDrop = L(a.ChestDrop, b.ChestDrop, t); r.ChestX = L(a.ChestX, b.ChestX, t); r.ChestY = L(a.ChestY, b.ChestY, t); r.ChestZ = L(a.ChestZ, b.ChestZ, t);
            r.Arch = L(a.Arch, b.Arch, t); r.MidX = L(a.MidX, b.MidX, t); r.MidY = L(a.MidY, b.MidY, t); r.Puff = L(a.Puff, b.Puff, t); r.HipPuff = L(a.HipPuff, b.HipPuff, t);
            r.HeadX = L(a.HeadX, b.HeadX, t); r.HeadY = L(a.HeadY, b.HeadY, t); r.HeadZ = L(a.HeadZ, b.HeadZ, t);
            r.Yaw = L(a.Yaw, b.Yaw, t); r.Pitch = L(a.Pitch, b.Pitch, t); r.Roll = L(a.Roll, b.Roll, t);
            r.EarBack = L(a.EarBack, b.EarBack, t); r.EarOut = L(a.EarOut, b.EarOut, t); r.EarL = L(a.EarL, b.EarL, t); r.EarR = L(a.EarR, b.EarR, t); r.EarSwing = L(a.EarSwing, b.EarSwing, t);
            r.TailP = L(a.TailP, b.TailP, t); r.TailC = L(a.TailC, b.TailC, t); r.TailY = L(a.TailY, b.TailY, t); r.TailYC = L(a.TailYC, b.TailYC, t); r.TailLevel = L(a.TailLevel, b.TailLevel, t);
            r.FL = V3.Lerp(a.FL, b.FL, t); r.FR = V3.Lerp(a.FR, b.FR, t); r.HL = V3.Lerp(a.HL, b.HL, t); r.HR = V3.Lerp(a.HR, b.HR, t); r.ToeUp = L(a.ToeUp, b.ToeUp, t);
            r.Eye = L(a.Eye, b.Eye, t); r.Happy = L(a.Happy, b.Happy, t); r.Dizzy = L(a.Dizzy, b.Dizzy, t);
            r.Mouth = L(a.Mouth, b.Mouth, t); r.Tongue = L(a.Tongue, b.Tongue, t); r.Blush = L(a.Blush, b.Blush, t); r.Sniff = L(a.Sniff, b.Sniff, t); r.Cheeks = L(a.Cheeks, b.Cheeks, t);
            r.Hearts = L(a.Hearts, b.Hearts, t); r.Zzz = L(a.Zzz, b.Zzz, t); r.Stars = L(a.Stars, b.Stars, t); r.Shake = L(a.Shake, b.Shake, t);
            r.Spinner = L(a.Spinner, b.Spinner, t); r.Bubble = L(a.Bubble, b.Bubble, t); r.Tap = L(a.Tap, b.Tap, t); r.Notes = L(a.Notes, b.Notes, t); r.Startle = L(a.Startle, b.Startle, t);
            r.Sparkle = L(a.Sparkle, b.Sparkle, t); r.Prop = L(a.Prop, b.Prop, t); r.Item = a.Prop * (1 - t) > b.Prop * t ? a.Item : b.Item; r.PropY = a.Item == b.Item ? L(a.PropY, b.PropY, t) : r.Item == a.Item ? a.PropY : b.PropY;
            return r;
        }
        static double L(double a, double b, double t) { return a + (b - a) * t; }

        /// <summary>The same pose with left and right swapped, so a pet that faces right rests with its belly and tail towards us too.</summary>
        public Pose Mirrored()
        {
            Pose r = this; r.Side = -Side; r.RootYaw = -RootYaw; r.RootRoll = -RootRoll; r.HipY = -HipY; r.ChestY = -ChestY; r.MidY = -MidY; r.HeadY = -HeadY; r.Yaw = -Yaw; r.Roll = -Roll;
            r.EarL = EarR; r.EarR = EarL; r.TailY = -TailY; r.TailYC = -TailYC; r.FL = Flip(FR); r.FR = Flip(FL); r.HL = Flip(HR); r.HR = Flip(HL); r.PropY = -PropY; return r;
        }
        static V3 Flip(V3 v) { return new V3(v.X, -v.Y, v.Z); }
    }

    /// <summary>How it gets around.</summary>
    enum Gait { Walk, Hop, Waddle, Biped, Scurry }
    /// <summary>How it sits when it has nothing to do.</summary>
    enum RestKind { Sit, Loaf, Upright, Sploot }
    /// <summary>How it sleeps.</summary>
    enum NapKind { Curl, Back, Side, Sploot, Nod, Ball, Loaf }
    /// <summary>Things a pet can hold or use while it is doing something.</summary>
    enum PropKind { None, Bamboo, Trunk, Seed, Wheel, Puddle, Laptop }

    delegate void ClipFn(double t, Species sp, ref Pose p);

    /// <summary>One named animation. T runs 0..1 over the clip.</summary>
    sealed class Clip
    {
        public string Id, Name;
        public int Frames;
        public double Seconds;
        public bool Loop;
        /// <summary>Resting poses are mirrored when the pet faces right; clicks and steps are not (left stays left).</summary>
        public bool Mirrors;
        public ClipFn Fn;

        public Pose At(double t, Species sp)
        {
            Pose p = Pose.Stand();
            Fn(Loop ? U.Frac(t) : U.Clamp01(t), sp, ref p);
            return p;
        }
        /// <summary>How long one round takes. Busy pets move faster than sleepy ones.</summary>
        public double Secs(Species s) { return this == Clips.Idle ? s.IdleSecs : this == Clips.Walk || this == Clips.Run ? Seconds / s.Hz : this == Clips.Sit || this == Clips.Loading || this == Clips.Sleep ? Seconds / U.Clamp(s.Hz, 0.7, 1.3) : Seconds; }
        /// <summary>The trick and the sound have a different name for every pet.</summary>
        public string Title(Species s) { return this == Clips.Trick ? s.TrickName : this == Clips.Meow ? s.SoundName : Name; }
    }
}
