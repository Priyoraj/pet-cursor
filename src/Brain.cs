using System;
using System.Collections.Generic;

namespace PetCursor
{
    /// <summary>What the pet is reacting to right now (lights up the matching tile in the Playground).</summary>
    enum Doing { Nothing, Move, Left, Right, Middle, Drag, Load, Scroll, Volume, Gentle, Hard, Rest }

    /// <summary>Decides what a pet does. It knows nothing about windows or drawing: feed it what the mouse is doing,
    /// call Step once per frame and read the resulting Pose. All distances are in screen units at 100% scaling.</summary>
    sealed class Brain
    {
        public Species S;
        public double NapAfter = 30, SitAfter = 6;           // seconds of rest
        public bool Busy, Music, Typing, Quiet;              // Quiet: focus time, no fidgeting
        public bool Chatty = true, Playful = true;           // speaks up / shows its trick now and then without being asked

        // results
        public Pose Pose = PetCursor.Pose.Stand();
        public double Heading = 130 * U.Rad;
        public string Bubble; public double BubbleScale = 1; public bool Talking;
        public Doing Doing;
        public int Steps;                                    // counts footfalls, for paw prints
        public Clip Clip { get { return clip; } }
        public bool Flipped { get { return flip; } }
        public bool Asleep { get { return clip == Clips.Sleep || clip == Clips.LieDown; } }
        public bool Rolling { get { return rollK > 0.05; } }
        public double Rest { get { return quiet; } }
        /// <summary>Nothing is changing quickly, so fewer frames are enough.</summary>
        public bool Calm { get { return mix >= 1 && shot == null && queued == null && rollK < 0.01 && startle <= 0 && !moving && button == 0 && Math.Abs(ear) < 0.02 && Math.Abs(earV) < 0.1 && (clip == Clips.Idle || clip == Clips.Sit || clip == Clips.Sleep) && settled; } }

        Clip clip = Clips.Idle, shot, queued; double t, mix = 1, mixTime = 0.16, shotAge, shotLen; bool shotFirm; Pose from = PetCursor.Pose.Stand(), last = PetCursor.Pose.Stand();
        double now, quiet, movingFor, speed, slow, vx, vy, startle, lastX = 1; bool moving, settled;
        int button; bool dragging; double pressedAt = -9;
        double rollK, rollAng, rollGoal, lastWheel = -9, lastVolume = -9, volume;
        double ear, earV, tail; string say; double sayUntil = -1, sayK; double nextFidget = 11; bool flip; int remark;
        static readonly Random dice = new Random();

        public Brain(Species s) { S = s; Heading = (90 + s.RestTurn) * U.Rad; }
        /// <summary>Another pet takes over, right where this one was.</summary>
        public void Become(Species s) { if (S == s) return; S = s; shot = queued = null; say = null; sayK = 0; Go(Clips.Idle, 0, 0.01); from = last = PetCursor.Pose.Stand(); quiet = 0; }

        // ------------------------------------------------------------------ what happened

        public void Motion(double x, double y) { vx = x; vy = y; }

        public void Press(int which)
        {
            Wake(true); button = which; dragging = false; pressedAt = now; queued = null;
            if (shot == Clips.Dizzy && t < 0.85) return;
            Begin(which == 1 ? Clips.PawL : which == 2 ? Clips.PawR : Clips.PawBoth, 0.12, 0.05, true);
        }
        public void Release(int which) { if (which == button) { button = 0; dragging = false; quiet = 0; } }
        /// <summary>The pointer moved this far since the button went down.</summary>
        public void Pull(double distance) { if (button == 1 && !dragging && distance > 6) { dragging = true; if (shot != Clips.Dizzy) shot = null; } }

        public void Wheel(double notches) { Wake(false); rollGoal -= notches * 1.9; lastWheel = now; }

        public void Volume(double level, bool muted)
        {
            Wake(false); volume = muted ? 0 : level; lastVolume = now; if (shot == Clips.Dizzy || button != 0) return;
            if (shot != Clips.Meow) Begin(Clips.Meow, 0, 0.1, true);
        }

        /// <summary>Say something in a speech bubble.</summary>
        public void Say(string text, double seconds) { say = text; sayUntil = now + seconds; }
        public void Hush() { sayUntil = Math.Min(sayUntil, now); }

        /// <summary>Perform an animation as soon as the current click is finished.</summary>
        public void Play(Clip c) { queued = c; quiet = 0; if (button == 0 && shot != null && t > 0.5) shot = null; }

        /// <summary>Go straight to sleep and stay there until something happens.</summary>
        public void Nap() { shot = queued = null; quiet = NapTime + 0.01; Go(Clips.LieDown, 0, 0.2); }
        double NapTime { get { return NapAfter * S.NapK; } }
        double SitTime { get { return Math.Min(SitAfter, NapTime * 0.5); } }

        void Wake(bool sharply)
        {
            bool was = Asleep; quiet = 0; nextFidget = 9 + dice.NextDouble() * 12; if (!was) return;
            if (sharply) { startle = 0.55; Go(Clips.Idle, 0, 0.12); } else if (shot == null) Begin(Clips.WakeUp, 0.1, 0.12, false);
        }

        // ------------------------------------------------------------------ shaking the mouse

        double sx, sy, ux, uy, best, bx, by, strokeAt; bool tracking; readonly List<double[]> strokes = new List<double[]>();

        /// <summary>Watches the pointer for back-and-forth strokes, in any direction.</summary>
        public void Track(double x, double y)
        {
            if (button != 0 || !tracking) { tracking = button == 0; sx = bx = x; sy = by = y; best = 0; ux = uy = 0; strokes.Clear(); strokeAt = now; return; }
            if (ux == 0 && uy == 0)
            {
                double l = Len(x - sx, y - sy); if (l < 5) return; ux = (x - sx) / l; uy = (y - sy) / l; best = l; bx = x; by = y; strokeAt = now; return;
            }
            double along = (x - sx) * ux + (y - sy) * uy;
            if (along > best) { best = along; bx = x; by = y; }
            else if (best - along > 7)
            {
                if (best > 14 && now - strokeAt < 0.42) strokes.Add(new double[] { now, best, best / Math.Max(0.02, now - strokeAt) }); else strokes.Clear();
                sx = bx; sy = by; double l = Math.Max(1e-6, Len(x - sx, y - sy)); ux = (x - sx) / l; uy = (y - sy) / l; best = l; bx = x; by = y; strokeAt = now; Judge();
            }
            else if (now - strokeAt > 0.6) { sx = bx = x; sy = by = y; ux = uy = best = 0; strokes.Clear(); }
        }
        void Judge()
        {
            while (strokes.Count > 0 && now - strokes[0][0] > 1.3) strokes.RemoveAt(0);
            int n = strokes.Count, recent = 0; double amp = 0, sp = 0; foreach (double[] k in strokes) if (now - k[0] < 0.95) { recent++; amp += k[1]; sp += k[2]; }
            if (recent > 0) { amp /= recent; sp /= recent; }
            if (shot == Clips.Dizzy) return;
            if (recent >= 5 && amp > 105 && sp > 1100) { strokes.Clear(); Wake(false); Begin(Clips.Dizzy, 0, 0.1, true); }
            else if (n >= 5 && (amp <= 105 || sp <= 1100) && shot != Clips.Purr) { Wake(false); Begin(Clips.Purr, 0, 0.12, true); }
        }
        static double Len(double x, double y) { return Math.Sqrt(x * x + y * y); }

        // ------------------------------------------------------------------ one frame

        void Begin(Clip c, double at, double blend, bool firm) { shot = c; shotFirm = firm; shotAge = 0; shotLen = c.Loop ? 2.8 : 0; Go(c, at, blend); }
        void Go(Clip c, double at, double blend)
        {
            from = last; from.RootPitch = U.Wrap(from.RootPitch); from.RootYaw = U.Wrap(from.RootYaw); from.RootRoll = U.Wrap(from.RootRoll);
            clip = c; t = at; mix = 0; mixTime = blend;
        }

        public void Step(double dt)
        {
            dt = U.Clamp(dt, 0.0005, 0.1); now += dt; quiet += dt; startle -= dt;
            speed = Len(vx, vy); if (Math.Abs(vx) > 30) lastX = vx;
            moving = speed > (clip == Clips.Walk || clip == Clips.Run ? 14 : 34); movingFor = moving ? movingFor + dt : 0;
            if (moving && movingFor > 0.05) { if (Asleep) Wake(speed > 240); quiet = 0; }

            Choose(); Advance(dt); Turn(dt); Finish(dt);
        }

        void Choose()
        {
            if (shot != null)
            {
                bool over = shotLen > 0 ? shotAge > shotLen : t >= 1;
                if (over || (!shotFirm && movingFor > 0.28 && button == 0)) { Clip was = shot; shot = null; if (over && Chatty && say == null && dice.NextDouble() < 0.45) { if (was == Clips.Dizzy) Say(S.Say(Line.Dizzy), 2.2); else if (was == Clips.Purr) Say(S.Say(Line.Petted), 2.2); } }
            }
            if (shot == null && queued != null && button == 0) { Clip q = queued; queued = null; Begin(q, 0, 0.16, true); }

            Clip want; double blend = 0.16; bool resting = !Quiet && button == 0 && !Asleep && !moving;
            if (shot != null) want = shot;
            else if (dragging) { want = Clips.Drag; blend = 0.1; }
            else if (button != 0) want = clip;
            else if (moving) { want = speed > (clip == Clips.Run ? 420 : 620) ? Clips.Run : Clips.Walk; blend = 0.12; }
            else if (Busy) want = Clips.Loading;
            else if (Music && quiet > 1.5) want = Clips.Dance;
            else if (Typing && quiet > 0.8) want = Clips.Type;
            else if (quiet > NapTime) want = clip == Clips.Sleep || (clip == Clips.LieDown && t >= 1) ? Clips.Sleep : Clips.LieDown;
            else if (quiet > SitTime || Quiet && quiet > 1.5) want = Clips.Sit;
            else want = Clips.Idle;
            if ((want == Clips.Sit || want == Clips.Idle) && want == clip && resting && quiet > nextFidget)
            {
                // left alone for a while: show off, stretch or say something
                nextFidget = quiet + 10 + dice.NextDouble() * 14; double d = dice.NextDouble();
                if (Playful && d < 0.60) { Begin(Clips.Trick, 0, 0.25, false); want = shot; } else if (d < 0.78 || !Chatty) { Begin(Clips.Stretch, 0, 0.3, false); want = shot; } else { Say(S.Lines[(int)Line.Bored1 + remark % 3], 2.6); remark++; }
            }
            if (want == Clips.Sit || want == Clips.Loading || want == Clips.Type || want == Clips.Dance) blend = 0.28;
            if (want == Clips.Sleep) blend = 0.35; if (want == Clips.Idle) blend = 0.22;
            if (want != clip) Go(want, want == Clips.Walk || want == Clips.Run ? (clip == Clips.Walk || clip == Clips.Run ? t : 0.1) : 0, blend);
        }

        void Advance(double dt)
        {
            double rate = 1 / clip.Secs(S), was = t, legs = Math.Pow(S.Hz, 0.7); bool paw = clip == Clips.PawL || clip == Clips.PawR || clip == Clips.PawBoth;
            if (clip == Clips.Walk) rate = U.Clamp(speed / 130, 1.3, 2.9) * legs; else if (clip == Clips.Run) rate = S.RunStyle == 1 ? U.Clamp(speed / 420, 1.4, 3) : S.RunStyle == 2 ? 1.6 : U.Clamp(speed / 260, 2.4, 4.4) * legs;
            else if (clip == Clips.Drag) rate = U.Clamp(speed / 150, 0, 3); else if (paw) rate *= clip == Clips.PawBoth ? 1.45 : 1.8;
            t += rate * dt; shotAge += dt;
            double hold = clip == Clips.PawBoth ? 0.70 : 0.56; if (paw && button != 0 && t > hold) t = hold;        // the paw stays down while the button does
            if (clip == Clips.Meow && now - lastVolume < 0.55 && t > 0.45) t = 0.45;                              // keep meowing while the volume changes
            if ((clip == Clips.Walk || clip == Clips.Run) && Math.Floor(t * 2) != Math.Floor(was * 2)) Steps++;

            Pose p = clip.At(t, S); if (flip && clip.Mirrors) p = p.Mirrored();
            if (mix < 1) { mix = Math.Min(1, mix + dt / mixTime); p = PetCursor.Pose.Lerp(from, p, U.Smooth(mix)); }
            last = p;

            // scrolling: curl up and roll with the wheel, then finish the turn and unfold
            bool spin = now - lastWheel < 0.32 || Math.Abs(rollGoal - rollAng) > 0.3; if (spin) quiet = 0;
            if (!spin) rollGoal = Math.Round(rollAng / U.Tau) * U.Tau;
            rollAng = U.Approach(rollAng, rollGoal, 11, dt); rollK = U.Approach(rollK, now - lastWheel < 0.32 || Math.Abs(rollGoal - rollAng) > 0.9 ? 1 : 0, now - lastWheel < 0.32 ? 20 : 8, dt);
            if (rollK < 0.004) { rollK = 0; rollAng = rollGoal = 0; }
            else { Pose b = PetCursor.Pose.Stand(); Clips.Ball(S, ref b, 1); b.RootPitch = U.Wrap(rollAng); p = PetCursor.Pose.Lerp(p, b, U.Smooth(rollK)); }
            Pose = p;
        }

        void Turn(double dt)
        {
            double was = Heading;
            if (moving && speed > 50 && shot != Clips.Dizzy && shot != Clips.Purr) Heading = U.ApproachAngle(Heading, Math.Atan2(vy, vx), 15, dt);
            else if (quiet > 0.4 || button != 0 || shot != null || rollK > 0.1)
            {
                double off = S.RestTurn, a = Math.Abs(U.Wrap(Heading - (90 - off) * U.Rad)), b = Math.Abs(U.Wrap(Heading - (90 + off) * U.Rad)); bool right = Math.Abs(a - b) < 0.3 ? lastX > 0 : a < b; double goal = right ? 90 - off : 90 + off;
                if (right != flip) { flip = right; if (clip.Mirrors && mix >= 1) { from = last; mix = 0; mixTime = 0.25; } }
                Heading = U.ApproachAngle(Heading, goal * U.Rad, button != 0 || rollK > 0.1 ? 14 : 5.5, dt);
            }
            double turn = U.Wrap(Heading - was) / dt; settled = Math.Abs(turn) < 0.03; tail = U.Approach(tail, U.Clamp(-turn * 0.028, -0.16, 0.16), 9, dt);
        }

        void Finish(double dt)
        {
            Pose p = Pose;
            // ears lag behind when speeding up and swing forward when stopping
            slow = U.Approach(slow, speed, 6, dt); double goal = U.Clamp((speed - slow) * 0.0008, -0.4, 0.4); earV += ((goal - ear) * 230 - earV * 13) * dt; ear += earV * dt;
            p.EarSwing += ear; p.EarBack += Math.Max(0, ear) * 0.5; p.TailYC += tail;
            if (Busy && moving) p.Spinner = 1;
            if (startle > 0) { double k = U.Clamp01(startle / 0.12); p.Startle = k; p.Lift += 9 * U.Bump(0.55 - startle, 0, 0.26); p.EarOut += 0.12 * k; p.TailP += 0.3 * k; p.Zzz = 0; }

            // speech
            bool talk = say != null && now < sayUntil; sayK = U.Clamp01(sayK + (talk ? dt / 0.16 : -dt / 0.14)); Talking = say != null && sayK > 0; BubbleScale = 1;
            if (Talking) { Bubble = say; p.Bubble = sayK; if (talk && clip != Clips.Sleep) p.Mouth = Math.Max(p.Mouth, 0.28 * (0.5 + 0.5 * Math.Sin(now * 17)) * U.Clamp01((sayUntil - now) - 0.5)); }
            else
            {
                say = null; Bubble = clip == Clips.Wave ? S.Say(Line.Hello) : clip == Clips.Trick ? S.TrickLine : S.Sound;
                if (clip == Clips.Meow && now - lastVolume < 3) { Bubble = Loudness(volume); BubbleScale = 0.62 + 1.0 * volume; p.Mouth *= 0.35 + 0.75 * volume; }
            }
            Pose = p; Doing = What();
        }

        string Loudness(double v)
        {
            string s = S.Sound; if (v <= 0.005) return "..."; if (v < 0.25) return s.ToLowerInvariant().TrimEnd('!'); if (v < 0.55) return s.Substring(0, 1) + s.Substring(1).ToLowerInvariant().TrimEnd('!');
            return v > 0.92 ? s + "!!" : s;
        }

        Doing What()
        {
            if (dragging) return Doing.Drag;
            if (rollK > 0.15) return Doing.Scroll;
            if (clip == Clips.PawL) return Doing.Left; if (clip == Clips.PawR) return Doing.Right; if (clip == Clips.PawBoth) return Doing.Middle;
            if (clip == Clips.Dizzy) return Doing.Hard; if (clip == Clips.Purr) return Doing.Gentle; if (clip == Clips.Meow) return Doing.Volume;
            if (Busy || clip == Clips.Loading) return Doing.Load;
            if (moving) return Doing.Move;
            return quiet > SitTime || Asleep ? Doing.Rest : Doing.Nothing;
        }
    }

    /// <summary>Moves a pet that walks by itself: the companion mode and the second pet.</summary>
    sealed class Walker
    {
        public double X, Y, VX, VY; bool going;

        /// <summary>Walk or run towards a spot and stop `stop` pixels short of it. k = display scaling.</summary>
        public double Step(double tx, double ty, double stop, double top, double dt, double k)
        {
            double dx = tx - X, dy = ty - Y, d = Math.Sqrt(dx * dx + dy * dy); if (d > (going ? stop + 3 * k : stop + 26 * k)) going = true; else going = false;
            double want = going ? Math.Min(top * k, (d - stop) * 6.5 + 70 * k) : 0, wx = d > 1e-6 ? dx / d * want : 0, wy = d > 1e-6 ? dy / d * want : 0;
            double ax = wx - VX, ay = wy - VY, a = Math.Sqrt(ax * ax + ay * ay), lim = 7000 * k * dt; if (a > lim) { ax *= lim / a; ay *= lim / a; }
            VX += ax; VY += ay; X += VX * dt; Y += VY * dt; return d;
        }
    }
}
