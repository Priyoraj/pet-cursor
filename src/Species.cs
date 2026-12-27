using System;
using System.Collections.Generic;
using System.Windows.Media;

namespace PetCursor
{
    enum EarKind { Pointy, Round, Long, Lop, Floppy }
    enum TailKind { Long, Plume, Curl, Bushy, Puff, Stub, Pig }
    enum EyeKind { Ring, Glossy, Rimmed, Button }
    /// <summary>One signature toy per pet.</summary>
    enum ToyKind { Yarn, Fish, Feather, Ball, Bone, Frisbee, Snowball, Carrot, Clover, Bamboo, Honey, Gum, Berry, Seed, Duck }
    /// <summary>Things a pet says, always in its own voice.</summary>
    enum Line { Hello, Water, Stretch, Eyes, FocusStart, FocusEnd, Battery, Petted, Dizzy, Bored1, Bored2, Bored3 }

    enum On { Head, Torso, Chest, Hips }

    /// <summary>A coloured marking wrapped around the body. For Torso, A = position along the back (0 tail .. 1 neck),
    /// B = angle around it (0 = spine, +-90 = sides); otherwise A/B are azimuth/elevation in degrees.</summary>
    sealed class Patch
    {
        public On Where; public double A, B, Ra, Rb, Rot; public Color C;
        public Patch(On where, double a, double b, double ra, double rb, double rot, Color c) { Where = where; A = a; B = b; Ra = ra; Rb = rb; Rot = rot; C = c; }
    }

    /// <summary>A tuft of fur on the head, given for the right side and mirrored: position, thickness, length and how far it droops.</summary>
    sealed class Tuft
    {
        public double Az, El, R, Len, Drop; public Color C;
        public Tuft(double az, double el, double r, double len, double drop, Color c) { Az = az; El = el; R = r; Len = len; Drop = drop; C = c; }
    }

    /// <summary>One pet: its body, colours, markings, habits and voice.</summary>
    sealed class Species
    {
        // ------------------------------------------------ who it is
        public string Id, Name, Kind, Trait, Sound, SoundName, File, TrickName, TrickLine;
        public string[] Lines;
        public string Say(Line l) { return Lines[(int)l]; }
        public ToyKind Toy; public Color Accent = Hex("#E3B73C");

        // ------------------------------------------------ how it behaves
        public ClipFn Idle, Trick; public Gait Gait = Gait.Walk; public RestKind Rest = RestKind.Sit; public NapKind Nap = NapKind.Curl;
        public PropKind Snack = PropKind.None, LoadProp = PropKind.None;
        public double Stride = 1, StepLift = 1, Bounce = 1, Sway = 0.35, HipSway = 1, Narrow, HeadLow, TailCarry, Hz = 1, PawK = 1, Wag = 1, CallPitch = 13, TailWrap = 90;
        public double SitUp = 1;               // how tall it sits when upright: low = a round heap
        public double Flab = 0.13;             // how much the bottom spreads when it sits down
        public double IdleSecs = 4;            // one round of its idle habit
        public double RestTurn = 40;           // how far it turns away from us when it rests, in degrees
        public double NapK = 1;                // below 1 = falls asleep sooner
        public double Pep = 1;                 // how fast it runs after you when it walks by itself
        public bool Dog, Pants, Drowsy, Biped;
        public int RunStyle;                   // 0 gallop, 1 rolls like a ball, 2 hangs on and gets dragged

        // ------------------------------------------------ body
        public double Scale = 1;
        public double HipX = -15, HipZ = 22.6, HipR = 13, MidR = 12.8, MidZ = 0.3, ChestX = 10, ChestZ = 24, ChestR = 13.6;
        // head: centre and radii (front-back, side-side, up-down), cheeks
        public double HeadX = 19, HeadZ = 50, HeadRx = 19, HeadRy = 22, HeadRz = 18.6, NeckR = 12, CheekR = 11, CheekX = 6, CheekY = 11.5, CheekZ = -6;
        // legs. FrontZ lifts the hands of two-legged pets off the floor; HotX = where the pointer tip is
        public double LegR = 5.0, PawR = 5.4, FrontX = 13, FrontY = 7.9, FrontZ, HindX = -17.5, HindY = 8.2, ThighR = 7.6, Toe = 3.2, HotX = -99;
        public double Hot { get { return HotX > -99 ? HotX : FrontX + PawR * 0.75; } }
        // ears. EarFold bends the tip over, EarFluff adds a fringe
        public EarKind Ear = EarKind.Pointy; public double EarX = -2, EarY = 12, EarZ = 12.5, EarH = 22.5, EarW = 8.6, EarR = 3.0, EarTip = 1.5, EarTilt = 15, EarFold; public bool EarFluff;
        // tail
        public TailKind Tail = TailKind.Long; public double TailLen = 45, TailR = 3.7, TailPitch = 52 * U.Rad, TailCurl = 7.5 * U.Rad;
        // muzzle (0 = flat face), snout = pig nose
        public double MuzX, MuzZ, MuzRx, MuzRy, MuzRz; public bool Snout;
        // fur
        public List<Tuft> Tufts = new List<Tuft>(); public double Mane, ChestFur; public Color ManeC, ChestFurC;

        // ------------------------------------------------ face. Lid below 1 = heavy eyelids, EyeSlant above 0 = outer corners up
        public EyeKind Eye = EyeKind.Glossy; public double EyeAz = 28, EyeEl = -5, EyeR = 4.2, EyeSlant, Lid = 1, NoseEl = -15, NoseW = 1.9, NoseH = 1.35, BlushA; public bool Teeth, Lashes;

        // ------------------------------------------------ colours
        public Color Body, Belly, Ink, Leg, Sock, EarOut, EarIn, TailC, TailTip, Muzzle, NoseC, EyeC = Hex("#231815"), EyeC2, RingC = Colors.White, MouthC = Hex("#5A3A32"), Crease, EyeLine, EyeLineL, Pad, LidC, StripeC, CollarC, BandanaC;
        public bool HasBelly, HasSock, HasTailTip, EarTipDark, Stripes, Stitches, Bow, Contour = true, Collar, Bandana, LegSpots;
        public List<Patch> Patches = new List<Patch>();

        public static Color Hex(string s) { return (Color)ColorConverter.ConvertFromString(s); }
        public static Color Mix(Color a, Color b, double t)
        {
            return Color.FromArgb((byte)U.Lerp(a.A, b.A, t), (byte)U.Lerp(a.R, b.R, t), (byte)U.Lerp(a.G, b.G, t), (byte)U.Lerp(a.B, b.B, t));
        }

        /// <summary>Fill in every colour that was not set explicitly.</summary>
        Species Finish()
        {
            Color none = new Color();
            if (Leg == none) Leg = Body;
            if (Sock == none) Sock = Leg; else HasSock = true;
            if (EarOut == none) EarOut = Body;
            if (EarIn == none) EarIn = Mix(Body, Hex("#F3A6A0"), 0.6);
            if (TailC == none) TailC = Body;
            if (TailTip == none) TailTip = TailC; else HasTailTip = true;
            if (Belly == none) Belly = Body; else HasBelly = true;
            if (Muzzle == none) Muzzle = Belly;
            if (Ink == none) Ink = Mix(Body, Hex("#4A2A18"), 0.55);
            if (Crease == none) Crease = Mix(Body, Ink, 0.6);
            if (NoseC == none) NoseC = Hex("#3A2622");
            if (EyeC2 == none) EyeC2 = EyeC;
            if (EyeLine == none) EyeLine = Eye == EyeKind.Ring ? RingC : Hex("#33211C");
            if (EyeLineL == none) EyeLineL = EyeLine;
            if (Pad == none) Pad = Mix(Sock, Hex("#F29A98"), 0.62);
            if (LidC == none) LidC = Mix(Body, Ink, 0.16);
            return this;
        }

        public static readonly List<Species> All = Build();
        public static Species Find(string id)
        {
            foreach (Species s in All) if (s.Id == id) return s;
            return All[0];
        }

        static Species New(string id, string name, string kind, string trait, string sound, string soundName, string file, ToyKind toy, string accent, params string[] lines)
        {
            Species s = new Species(); s.Id = id; s.Name = name; s.Kind = kind; s.Trait = trait; s.Sound = sound; s.SoundName = soundName; s.File = file; s.Toy = toy; s.Accent = Hex(accent); s.Lines = lines; s.TrickLine = sound; return s;
        }
        // small helpers so each pet below reads as a list of measurements
        void Knows(string trickName, ClipFn trick, ClipFn idle) { TrickName = trickName; Trick = trick; Idle = idle; }
        void Torso(double hipX, double hipZ, double hipR, double midR, double chestX, double chestZ, double chestR) { HipX = hipX; HipZ = hipZ; HipR = hipR; MidR = midR; ChestX = chestX; ChestZ = chestZ; ChestR = chestR; }
        void Head(double x, double z, double rx, double ry, double rz, double neck) { HeadX = x; HeadZ = z; HeadRx = rx; HeadRy = ry; HeadRz = rz; NeckR = neck; }
        void Cheek(double r, double x, double y, double z) { CheekR = r; CheekX = x; CheekY = y; CheekZ = z; }
        void Legs(double leg, double paw, double fx, double fy, double hx, double hy, double thigh, double toe) { LegR = leg; PawR = paw; FrontX = fx; FrontY = fy; HindX = hx; HindY = hy; ThighR = thigh; Toe = toe; }
        void Ears(EarKind k, double x, double y, double z, double h, double w, double r, double tip, double tilt) { Ear = k; EarX = x; EarY = y; EarZ = z; EarH = h; EarW = w; EarR = r; EarTip = tip; EarTilt = tilt; }
        void Tl(TailKind k, double len, double r, double pitch, double curl) { Tail = k; TailLen = len; TailR = r; TailPitch = pitch * U.Rad; TailCurl = curl * U.Rad; }
        void Nose(double x, double z, double rx, double ry, double rz, double w, double h) { MuzX = x; MuzZ = z; MuzRx = rx; MuzRy = ry; MuzRz = rz; NoseW = w; NoseH = h; }
        void Eyes(double az, double el, double r, double slant, double lid) { EyeAz = az; EyeEl = el; EyeR = r; EyeSlant = slant; Lid = lid; }
        void Mark(On w, double a, double b, double ra, double rb, double rot, string c) { Patches.Add(new Patch(w, a, b, ra, rb, rot, Hex(c))); }
        void Marks(On w, double a, double b, double ra, double rb, double rot, string c) { Mark(w, a, b, ra, rb, rot, c); Mark(w, -a, b, ra, rb, -rot, c); }

        static List<Species> Build()
        {
            List<Species> l = new List<Species>(); Species s;

            // ================================================= cats
            // Midnight: slim, long-tailed, all eyes
            s = New("midnight", "Midnight", "Black cat", "Cool, sleek and always watching", "MEOW!", "Meow", "meow", ToyKind.Yarn, "#E3B73C",
                "Oh. You again.", "Drink something. Water, ideally.", "Stretch. Slowly. Like me.", "Look far away for 20 seconds. I do it all day.", "Quiet now. We hunt.", "Done. Take a break.", "The light is fading. {0}% left.", "...Fine. Keep going.", "We never speak of this.", "I saw that.", "The night is young.", "I was never here.");
            s.Knows("Pounce", Moves.Pounce, Moves.Cool); s.TailWrap = 96; s.Flab = 0.1; s.IdleSecs = 5.2; s.Bounce = 0.35; s.HeadLow = 4; s.Sway = 0.2; s.StepLift = 0.9; s.TailCarry = -14; s.Nap = NapKind.Curl;
            s.Torso(-15, 23.8, 11.8, 10.8, 10, 25, 12.2); s.Head(19, 51, 18.4, 21.4, 18, 10.5); s.Cheek(10.4, 6, 11.2, -6); s.Legs(4.5, 5.0, 13, 7.2, -17.5, 7.6, 7.0, 3.2); s.Ears(EarKind.Pointy, -2, 12, 12, 25, 8.6, 2.8, 1.3, 15); s.Tl(TailKind.Long, 54, 3.3, 54, 6.5);
            s.Body = Hex("#0D0D10"); s.EarIn = Hex("#26242B"); s.Eye = EyeKind.Ring; s.EyeC = Hex("#0D0D10"); s.RingC = Hex("#E8B93E"); s.EyeR = 4.7; s.NoseC = Hex("#3B343C"); s.MouthC = Hex("#4B434D"); s.Contour = false; s.Ink = Hex("#0D0D10"); s.Crease = Hex("#3E3B45"); s.Pad = Hex("#4A434E");
            l.Add(s.Finish());

            // Marmalade: a very well-fed tabby with jowls and a fat striped tail
            s = New("marmalade", "Marmalade", "Chubby orange cat", "Greedy, lazy and full of love", "MRROW!", "Mrrow", "mrow", ToyKind.Fish, "#F0A046",
                "Got snacks?", "Water break! Snack break too?", "Stretch with me... or nap with me.", "Rest your eyes. I rest all of me.", "You work. I'll supervise from here.", "Break time! Is it lunch?", "Feed the laptop! {0}% left.", "Purrrr. Bit to the left.", "My tummy...", "Is it dinner yet?", "Belly rub?", "I'm not fat. I'm fluffy.");
            s.Knows("Belly rub", Moves.BellyRub, Moves.Lazy); s.Flab = 0.36; s.IdleSecs = 4.6; s.Rest = RestKind.Loaf; s.Nap = NapKind.Back; s.Hz = 0.85; s.Stride = 0.8; s.Sway = 1.1; s.HipSway = 2.0; s.Bounce = 0.8; s.NapK = 0.6; s.Pep = 0.75; s.PawK = 0.8; s.TailWrap = 58;
            s.Torso(-13, 20.4, 17.2, 18, 8, 20.8, 15.4); s.MidZ = -0.8; s.Head(16.5, 45, 19.4, 24.8, 18.6, 14.5); s.Cheek(13.4, 6, 14.4, -7.4); s.Legs(5.4, 6.0, 12, 8.8, -14, 11, 8.6, 3); s.Ears(EarKind.Pointy, -2, 14.5, 11.6, 16, 8.6, 3.4, 2.0, 24); s.Tl(TailKind.Long, 34, 5.8, 64, 9);
            s.Body = Hex("#EE9440"); s.Belly = Hex("#FFE3BE"); s.Muzzle = Hex("#FFE3BE"); s.Stripes = true; s.StripeC = Hex("#C4631F"); s.EarIn = Hex("#F9B9A4"); s.Eye = EyeKind.Rimmed; s.Eyes(28, -4, 4.3, -13, 0.80); s.NoseC = Hex("#E8746B"); s.MouthC = Hex("#8A4420"); s.BlushA = 0.25;
            l.Add(s.Finish());

            // Latte: tall, long-necked, enormous ears, whip tail
            s = New("latte", "Latte", "Siamese cat", "An elegant diva who knows it", "MIAOU!", "Miaou", "miaou", ToyKind.Feather, "#7DB7E8",
                "Darling, you're late.", "Hydrate, darling. It's good for the skin.", "Stand up straight. Posture!", "Look away for 20 seconds. I'll still be gorgeous.", "Phones away. Eyes on the work.", "Magnificent. Take five.", "{0}%? Plug it in, darling.", "Mind the fur.", "My hair!", "This is my good side.", "They are all my good side.", "Applause is welcome.");
            s.Knows("Diva pose", Moves.Diva, Moves.Elegant); s.TailWrap = 100; s.Flab = 0.06; s.IdleSecs = 5.4; s.Narrow = 4.2; s.HipSway = 2.8; s.Bounce = 0.6; s.StepLift = 1.5; s.Stride = 1.15; s.TailCarry = 16; s.Hz = 0.95; s.PawK = 0.7; s.Nap = NapKind.Curl;
            s.Torso(-14, 31, 9.8, 8.6, 9, 32, 10.4); s.MidZ = 0.8; s.Head(19, 62.5, 16.8, 18.4, 16.2, 6.8); s.Cheek(8.2, 6.5, 9, -5.6); s.Legs(3.5, 4.2, 12.5, 5.6, -16.5, 6.4, 6, 3.4); s.Ears(EarKind.Pointy, -1.5, 11.6, 9.6, 27.5, 10.6, 2.8, 1.2, 31); s.Tl(TailKind.Long, 58, 2.3, 68, 3.6); s.Nose(12.4, -6.6, 6.6, 5.6, 4.6, 2.2, 1.6);
            s.Body = Hex("#F6E9D6"); s.EarOut = Hex("#5B4038"); s.EarIn = Hex("#C99A8B"); s.Sock = Hex("#6A4C42"); s.TailC = Hex("#5B4038"); s.Ink = Hex("#8C6B5A"); s.Muzzle = Hex("#5F453D"); s.EyeC = Hex("#4FA9EC"); s.RingC = Hex("#2B1D1A"); s.Eye = EyeKind.Rimmed; s.Eyes(34, 3, 4.5, 10, 1); s.Lashes = true; s.EyeLine = Hex("#2B1D1A"); s.NoseC = Hex("#2F1F1B"); s.MouthC = Hex("#2F1F1B"); s.BlushA = 0.3; s.Collar = true; s.CollarC = Hex("#7DB7E8");
            s.Mark(On.Head, 0, -8, 30, 27, 0, "#A98A7A"); s.Mark(On.Head, 0, -10, 22, 21, 0, "#6A4C42");
            l.Add(s.Finish());

            // ================================================= puppies
            // Biscuit: big paws, fluffy chest, never not wagging
            s = New("biscuit", "Biscuit", "Golden puppy", "So happy to see you. Every time", "WOOF!", "Bark", "woof", ToyKind.Ball, "#B9D648",
                "HI HI HI HI!", "WATER! Water is the BEST!", "Walk? Walk! WALK?!", "Look outside! Squirrel?!", "You can do it! I believe in you!", "YOU DID IT! Best human ever!", "Uh oh! {0}% battery! Fetch the charger!", "Best. Day. Ever.", "AGAIN! AGAIN!", "Throw the ball? Please?", "I love you!", "Did you say walk?");
            s.Knows("Play bow", Moves.PlayBow, Moves.Excited); s.TailWrap = 40; s.IdleSecs = 2.3; s.Dog = s.Pants = true; s.Wag = 2; s.Bounce = 2.1; s.StepLift = 1.2; s.Hz = 1.12; s.Nap = NapKind.Back; s.NapK = 1.2; s.PawK = 1.25; s.Pep = 1.15;
            s.Torso(-15, 23.4, 13.4, 13.2, 10, 25, 15); s.Head(19, 51.5, 19, 21.4, 19.4, 13.4); s.Cheek(10.5, 6, 11, -6); s.Legs(5.9, 7.2, 13, 8.8, -17, 9.4, 8.2, 3.4); s.Ears(EarKind.Floppy, -2, 16.5, 10.5, 27, 0, 6.8, 0, 0); s.Tl(TailKind.Plume, 38, 7.8, 40, 7); s.Nose(13.8, -10, 8.0, 7.6, 5.6, 3.3, 2.5);
            s.Body = Hex("#F5CC86"); s.Belly = Hex("#FFF3DC"); s.Muzzle = Hex("#FFF3DC"); s.EarOut = Hex("#DE9F55"); s.EarIn = Hex("#DE9F55"); s.TailTip = Hex("#FFF3DC"); s.NoseC = Hex("#2B2021"); s.Eyes(38, 9, 4.4, -4, 1); s.ChestFur = 1; s.ChestFurC = Hex("#FFF3DC"); s.Bandana = true; s.BandanaC = Hex("#4C8BE0");
            s.Tufts.Add(new Tuft(16, 74, 3.4, 8, -0.2, Hex("#F5CC86")));
            l.Add(s.Finish());

            // Waffle: a sausage on tiny legs, with radar-dish ears
            s = New("waffle", "Waffle", "Corgi puppy", "Tiny legs, huge authority", "YAP YAP!", "Yap", "yap", ToyKind.Bone, "#F2A65A",
                "Reporting for duty!", "Water. Now. That's an order.", "On your feet! Short legs, big steps!", "Eyes off the screen. 20 seconds. Go.", "Timer's running. No slacking.", "At ease. Take a break.", "Power at {0}%. Charger, soldier!", "Carry on. That's also an order.", "Who... authorised this?", "Everything is under control.", "I'm not short. I'm low.", "Inspection time!");
            s.Knows("Bum wiggle", Moves.BumWiggle, Moves.Bossy); s.IdleSecs = 3.4; s.Dog = true; s.Wag = 2; s.Rest = RestKind.Sploot; s.Nap = NapKind.Sploot; s.Stride = 0.62; s.StepLift = 0.7; s.Hz = 1.5; s.HipSway = 3.6; s.Bounce = 1.1; s.PawK = 0.75; s.Pep = 1.1;
            s.Torso(-26, 17, 13.8, 12.2, 13, 17.8, 13.2); s.MidZ = 0; s.Head(23, 42.5, 18.4, 21.4, 17.4, 12); s.Cheek(10.4, 6, 11.5, -5.6); s.Legs(4.8, 5.4, 15.5, 8.4, -27.5, 9, 8.4, 2.8); s.Ears(EarKind.Pointy, -2, 13, 11, 28, 10.4, 4.2, 4.4, 17); s.Tl(TailKind.Stub, 0, 5.4, 0, 0); s.Nose(14.4, -9.2, 8.8, 6.6, 5, 3.0, 2.2);
            s.Body = Hex("#DC8E4C"); s.Belly = Hex("#FFFAF0"); s.Muzzle = Hex("#FFFAF0"); s.Sock = Hex("#FFFAF0"); s.EarIn = Hex("#FFC9B0"); s.TailC = Hex("#FFFAF0"); s.NoseC = Hex("#2B2021"); s.Eyes(38, 8, 4.1, 6, 1); s.ChestFur = 1; s.ChestFurC = Hex("#FFFAF0");
            s.Mark(On.Head, 0, 24, 6, 40, 0, "#FFFAF0"); s.Marks(On.Hips, 162, -20, 30, 34, 0, "#FFFAF0"); s.Mark(On.Torso, 0.93, 0, 0.09, 180, 0, "#FFFAF0");
            l.Add(s.Finish());

            // Domino: all leg
            s = New("domino", "Domino", "Dalmatian", "Runs first, thinks later", "ARF ARF!", "Bark", "arf", ToyKind.Frisbee, "#F2777A",
                "Ready? GO!", "Drink! Then we run!", "Up! Ten jumps! Go go go!", "Quick! Look far! What's over there?", "On your marks...", "Finish line! Breathe!", "{0}%! Pit stop, quick!", "Faster! Scratch faster!", "Did I win?", "Race you to that window!", "Can't. Sit. Still.", "I counted my spots. I lost count.");
            s.Knows("Tail chase", Moves.TailChase, Moves.Restless); s.IdleSecs = 3.0; s.Dog = s.Pants = true; s.Wag = 2.4; s.Stride = 1.5; s.StepLift = 1.9; s.Bounce = 1.7; s.Hz = 1.15; s.Nap = NapKind.Side; s.NapK = 1.6; s.PawK = 1.35; s.Pep = 1.6; s.TailWrap = 52;
            s.Torso(-17, 35.5, 10, 8.4, 11, 34.5, 12.4); s.MidZ = 2.2; s.Head(23, 62.5, 16.8, 17.2, 15.8, 7.8); s.Cheek(8.6, 5.5, 8.6, -5.2); s.Legs(3.7, 5.0, 12.5, 6.4, -20, 7.2, 7.4, 3.8); s.Ears(EarKind.Floppy, -3, 13, 9, 22, 0, 5.2, 0, 0); s.Tl(TailKind.Long, 44, 2.5, 30, 9); s.Nose(15.0, -8.0, 8.8, 6.8, 5.3, 3.0, 2.3);
            s.Body = Hex("#FCFAF7"); s.EarOut = Hex("#2A2729"); s.EarIn = Hex("#2A2729"); s.Ink = Hex("#8D8480"); s.Muzzle = Hex("#FFFFFF"); s.NoseC = Hex("#2B2021"); s.Collar = true; s.CollarC = Hex("#E5484D"); s.BlushA = 0.2; s.Eyes(40, 6, 4.0, 0, 1); s.EyeLineL = Hex("#F4EDE8"); s.LegSpots = true; s.Pad = Hex("#6B6264"); s.StripeC = Hex("#2A2729");
            double[,] spots = { { .12, -38, .095, 21 }, { .30, 30, .085, 19 }, { .52, -52, .09, 20 }, { .66, 46, .095, 21 }, { .86, -30, .08, 17 }, { .18, 78, .07, 17 }, { .40, -92, .065, 16 }, { .82, 86, .07, 17 }, { .44, -8, .06, 14 }, { .08, 26, .06, 14 }, { .20, -88, .06, 15 }, { .66, -100, .06, 15 }, { .50, 88, .065, 16 }, { .68, -14, .06, 13 }, { .34, 62, .05, 12 }, { .90, 30, .06, 14 } };
            for (int i = 0; i < spots.GetLength(0); i++) s.Mark(On.Torso, spots[i, 0], spots[i, 1], spots[i, 2], spots[i, 3], 0, "#2A2729");
            s.Mark(On.Head, -38, 8, 17, 19, 0, "#2A2729"); s.Mark(On.Head, 30, 42, 8, 7, 0, "#2A2729"); s.Mark(On.Head, 150, 25, 12, 11, 0, "#2A2729"); s.Mark(On.Head, -140, 5, 10, 10, 0, "#2A2729"); s.Mark(On.Head, 62, -20, 6, 6, 0, "#2A2729");
            l.Add(s.Finish());

            // Koda: broad chest, ruff, tail over the back, one blue eye and one brown
            s = New("koda", "Koda", "Husky", "Everything is a dramatic saga", "AWOOO!", "Awoo", "awoo", ToyKind.Snowball, "#8FC1EA",
                "At last! You return!", "I am parched. So are you.", "Rise! The mountains are calling!", "Gaze into the distance. Dramatically.", "The journey begins...", "We made it through the storm!", "{0}%... tell them I loved them.", "Finally, someone understands me.", "The world... spins...", "Nobody has fed me in ten minutes.", "It's too warm in here.", "Awoo. That is all.");
            s.Knows("Howl", Moves.Howl, Moves.Curious); s.TailWrap = 56; s.IdleSecs = 4.8; s.RestTurn = 34; s.TrickLine = "AWOOOOOO!"; s.Dog = true; s.Wag = 1.2; s.Bounce = 1.2; s.Stride = 1.15; s.Nap = NapKind.Curl; s.CallPitch = 42; s.PawK = 1.15; s.Pep = 1.3;
            s.Torso(-15.5, 26, 12.8, 12.8, 10.5, 28, 15.8); s.Head(19.5, 54, 18.8, 21, 18, 15); s.Cheek(10.6, 6, 11.5, -6); s.Legs(5.1, 6.3, 13.5, 8.6, -18, 9, 8.4, 3.4); s.Ears(EarKind.Pointy, -2, 10.4, 13.4, 17.5, 7.8, 3.2, 1.6, 6); s.Tl(TailKind.Curl, 46, 6.8, 78, 18); s.Nose(14.4, -8.8, 9.2, 7, 5.4, 3.1, 2.4);
            s.Body = Hex("#6B7688"); s.Belly = Hex("#FFFFFF"); s.Muzzle = Hex("#FFFFFF"); s.Sock = Hex("#FFFFFF"); s.Ink = Hex("#3A4250"); s.EarIn = Hex("#F6D8D0"); s.TailTip = Hex("#FFFFFF"); s.Eye = EyeKind.Rimmed; s.EyeC = Hex("#3E9BE8"); s.EyeC2 = Hex("#8A5A2B"); s.RingC = Hex("#20242C"); s.Eyes(37, 8, 3.9, 14, 0.95); s.NoseC = Hex("#23252B"); s.ChestFur = 1.35; s.ChestFurC = Hex("#FFFFFF");
            s.Mark(On.Head, 0, -24, 62, 34, 0, "#FFFFFF"); s.Marks(On.Head, 23, 32, 6, 7.5, 24, "#FFFFFF"); foreach (double e in new double[] { 4, -18, -40 }) s.Tufts.Add(new Tuft(80, e, 6.4, 7.6, 0.75, Hex(e > 0 ? "#6B7688" : "#FFFFFF")));
            l.Add(s.Finish());

            // ================================================= bunnies
            // Mochi: a rice cake with ears
            s = New("mochi", "Mochi", "White bunny", "Shy, jumpy and very soft", "EEP!", "Eep", "eep", ToyKind.Carrot, "#F6A5B8",
                "Oh! H-hi!", "Um... maybe some water?", "A tiny stretch? If you want.", "Rest your eyes? I'll keep watch.", "I'll be very, very quiet.", "You did so well!", "Eep! Only {0}% left!", "...that's nice.", "Eeeep!", "What was that noise?", "Your hands are really big.", "I like it here.");
            s.Knows("Binky", Moves.Binky, Moves.Twitchy); s.Flab = 0.2; s.IdleSecs = 4.2; s.Gait = Gait.Hop; s.Bounce = 1.35; s.Hz = 1.1; s.Rest = RestKind.Loaf; s.Nap = NapKind.Loaf; s.PawK = 0.7; s.Scale = 0.88; s.NapK = 1.2;
            s.Torso(-9.5, 17.4, 15.6, 14.8, 5, 17.6, 12.8); s.Head(11.5, 39.5, 17.6, 20.6, 17.4, 12); s.Cheek(12, 6, 11.2, -6); s.Legs(3.8, 4.3, 9.5, 5.6, -6.5, 10, 8.8, 7); s.Ears(EarKind.Long, -3, 7.2, 14.2, 38, 0, 5.6, 0, 10); s.Tl(TailKind.Puff, 0, 7.6, 0, 0);
            s.Body = Hex("#FFFBF6"); s.EarIn = Hex("#FFB9C2"); s.Ink = Hex("#B79C92"); s.NoseC = Hex("#F2838F"); s.MouthC = Hex("#A8756E"); s.BlushA = 0.7; s.Eyes(34, -2, 5.0, 0, 1); s.NoseEl = -12; s.NoseW = 1.7; s.NoseH = 1.2; s.Teeth = true; s.Pad = Hex("#FFC4CB");
            l.Add(s.Finish());

            // Cocoa: a lionhead lop, mostly mane and ears
            s = New("cocoa", "Cocoa", "Lop bunny", "Sleepy, floppy and clumsy", "MMPH...", "Mumble", "mmph", ToyKind.Clover, "#F39A5B",
                "Mmm... morning?", "Water... zzz... sorry, water.", "Biiig stretch... aaah.", "Close your eyes a bit. Works for me.", "Wake me when it's done.", "Is it over? Nap time.", "{0}%. Same, honestly.", "Five more minutes...", "Was I dreaming?", "My ears are heavy.", "Is it bedtime?", "I tripped on my ear again.");
            s.Knows("Flop", Moves.Flop, Moves.Sleepy); s.Flab = 0.2; s.IdleSecs = 6.0; s.Gait = Gait.Hop; s.Bounce = 0.62; s.Hz = 0.8; s.Rest = RestKind.Loaf; s.Nap = NapKind.Side; s.NapK = 0.45; s.Pep = 0.7; s.PawK = 0.6;
            s.Torso(-13, 16, 15.8, 15, 6, 16, 13.4); s.MidZ = 0.6; s.Head(14, 34, 17.2, 20, 16.6, 13); s.Cheek(11.4, 6, 10.6, -5.6); s.Legs(4.2, 4.9, 12, 6.6, -9, 10.6, 8.6, 6.4); s.Ears(EarKind.Lop, -1, 9, 13.4, 47, 0, 6.8, 0, 0); s.Tl(TailKind.Puff, 0, 7, 0, 0); s.Mane = 1; s.ManeC = Hex("#F1D9BB");
            s.Body = Hex("#8E6146"); s.Belly = Hex("#F1D9BB"); s.Muzzle = Hex("#F1D9BB"); s.TailC = Hex("#F7E8D2"); s.EarOut = Hex("#744B34"); s.EarIn = Hex("#E8AFA0"); s.NoseC = Hex("#E08088"); s.MouthC = Hex("#4E2F20"); s.BlushA = 0.4; s.Eyes(33, 0, 4.5, -16, 0.74); s.NoseEl = -12; s.NoseW = 1.7; s.NoseH = 1.2; s.Teeth = true; s.Mark(On.Head, 0, -20, 24, 17, 0, "#E9CDAA");
            l.Add(s.Finish());

            // ================================================= bears
            // Bao: as wide as he is tall
            s = New("bao", "Bao", "Panda", "Very round. Mostly eating", "NOM NOM!", "Nom nom", "nom", ToyKind.Bamboo, "#8CC765",
                "Mmmf. Hello.", "Water... goes well with bamboo.", "You stretch. I'll watch. And chew.", "Look at something green. Like my tree.", "Slow and steady. Munch, munch.", "Good job. Snack?", "{0}%. Even I eat more than that.", "Belly is fine too.", "I am... very round.", "Too round to run.", "One more bite.", "I was born to sit.");
            s.Knows("Somersault", Moves.Somersault, Moves.Eating); s.SitUp = 0.55; s.IdleSecs = 3.6; s.RestTurn = 24; s.TrickLine = "Ta-da!"; s.Gait = Gait.Waddle; s.Rest = RestKind.Upright; s.Nap = NapKind.Back; s.Snack = PropKind.Bamboo; s.RunStyle = 1; s.Stride = 0.78; s.StepLift = 0.8; s.Hz = 0.72; s.Sway = 2.0; s.HipSway = 2.2; s.Bounce = 0.9; s.NapK = 0.6; s.Pep = 0.6; s.PawK = 0.8; s.TailWrap = 0;
            s.Torso(-12, 23.4, 21.6, 23, 7, 25.4, 18.6); s.MidZ = -0.4; s.Head(17, 53, 20.4, 26.8, 20, 17.5); s.Cheek(14.8, 6, 15.6, -7); s.Legs(7.8, 8.2, 14, 11.4, -13, 14, 10.5, 3); s.Ears(EarKind.Round, -3, 18.6, 15, 0, 0, 7.6, 0, 0); s.Tl(TailKind.Stub, 0, 5.6, 0, 0); s.Nose(14.8, -8.8, 6.6, 7.8, 5.6, 3.0, 2.0);
            s.Body = Hex("#FFFDFA"); s.Ink = Hex("#8F8A8A"); s.EarOut = Hex("#26242A"); s.EarIn = Hex("#3A3740"); s.Leg = Hex("#26242A"); s.Sock = Hex("#26242A"); s.TailC = Hex("#FFFDFA"); s.Muzzle = Hex("#FFFDFA"); s.NoseC = Hex("#26242A"); s.MouthC = Hex("#26242A"); s.BlushA = 0.45; s.Eye = EyeKind.Rimmed; s.EyeC = Hex("#141216"); s.RingC = Hex("#FFFFFF"); s.Eyes(34, 1, 3.4, 0, 0.92); s.LidC = Hex("#26242A"); s.EyeLine = Colors.White; s.Pad = Hex("#6E6570");
            s.Mark(On.Torso, 0.82, 0, 0.27, 180, 0, "#26242A"); s.Mark(On.Chest, 0, 0, 93, 93, 0, "#26242A"); s.Marks(On.Head, 36, -3, 14.5, 20, 36, "#26242A");
            l.Add(s.Finish());

            // Teddy: a stuffed toy that walks on two legs
            s = New("teddy", "Teddy", "Teddy bear", "Stuffed with fluff and kindness", "HUG ME!", "Hug me", "hug", ToyKind.Honey, "#EBAF4C",
                "Hug?", "A sip of water, just for you.", "Arms up! Now that's a hug.", "Rest those lovely eyes.", "I'm right beside you.", "So proud of you!", "{0}% left. Let's both recharge.", "You're so warm.", "My stuffing!", "You're doing great.", "Need a hug?", "I'm 100% fluff.");
            s.Knows("Big hug", Moves.BigHug, Moves.Plush); s.IdleSecs = 3.2; s.RestTurn = 26; s.TrickLine = "HUG!"; s.Biped = true; s.Gait = Gait.Biped; s.Rest = RestKind.Upright; s.Nap = NapKind.Nod; s.Hz = 0.95; s.Pep = 0.85; s.TailWrap = 0;
            s.Torso(-2, 20, 14.4, 15.6, 0, 35, 12.2); s.MidZ = -1; s.Head(2.5, 60, 18.4, 22, 18, 11); s.Cheek(11, 6, 11.4, -5.6); s.Legs(6.2, 7.0, 6, 17, 1, 8.6, 7.6, 5); s.FrontZ = 17; s.HotX = 12.5; s.Ears(EarKind.Round, -1, 16.4, 12.4, 0, 0, 8.6, 0, 0); s.Tl(TailKind.Stub, 0, 4.8, 0, 0); s.Nose(14, -6.8, 6.6, 8.2, 6.2, 3.1, 2.2);
            s.Body = Hex("#BC8550"); s.Belly = Hex("#EFD2A6"); s.Muzzle = Hex("#F3DAB1"); s.EarIn = Hex("#EFD2A6"); s.Stitches = true; s.Bow = true; s.CollarC = Hex("#E5484D"); s.BlushA = 0.5; s.Ink = Hex("#74492A"); s.Eye = EyeKind.Button; s.EyeC = Hex("#2A1B16"); s.Eyes(33, 6, 4.3, 0, 1); s.Pad = Hex("#EFD2A6"); s.NoseC = Hex("#5A3322");
            l.Add(s.Finish());

            // Gumdrop: pear-shaped, satellite ears, one eye open at best
            s = New("gumdrop", "Gumdrop", "Koala", "Sleeps 20 hours. Hugs trees for the rest", "G'DAY!", "G'day", "gday", ToyKind.Gum, "#7FC4A0",
                "...oh. G'day.", "Had water yet? No rush.", "Stretch... slowly... and rest.", "20 seconds off the screen, mate.", "Steady on. One thing at a time.", "Beauty. Have a lie down.", "{0}%, mate. Plug 'er in.", "Aww. Ta.", "Whoa... who moved my tree?", "I've been awake for six minutes.", "No worries.", "Just resting my eyes.");
            s.Knows("Tree climb", Moves.TreeHug, Moves.Dozing); s.SitUp = 0.72; s.IdleSecs = 6.4; s.RestTurn = 30; s.Drowsy = true; s.Rest = RestKind.Upright; s.Nap = NapKind.Nod; s.Snack = PropKind.Trunk; s.RunStyle = 2; s.Hz = 0.62; s.Stride = 0.85; s.Sway = 1.3; s.Bounce = 0.6; s.NapK = 0.3; s.Pep = 0.45; s.PawK = 0.7; s.TailWrap = 0; s.Scale = 0.96;
            s.Torso(-9, 19.6, 17.6, 16.6, 5, 22.5, 13); s.Head(13, 46, 17.8, 22.4, 17.8, 12.5); s.Cheek(11.4, 6, 12.2, -6); s.Legs(5.4, 5.9, 12, 8.2, -9, 12.4, 8.6, 3.6); s.Ears(EarKind.Round, -2, 21.4, 7.6, 0, 0, 12.2, 0, 0); s.EarFluff = true; s.Tl(TailKind.Stub, 0, 3.4, 0, 0);
            s.Body = Hex("#A3A6BA"); s.Belly = Hex("#F6F5F9"); s.Muzzle = Hex("#A3A6BA"); s.EarOut = Hex("#A3A6BA"); s.EarIn = Hex("#F7E9EC"); s.Ink = Hex("#5F6379"); s.NoseC = Hex("#33343F"); s.NoseW = 4.6; s.NoseH = 7.0; s.NoseEl = -9; s.BlushA = 0.45; s.Eyes(34, 1, 3.5, -14, 0.66); s.Pad = Hex("#5F5A6B");
            l.Add(s.Finish());

            // ================================================= woodland and farm
            // Maple: half fox, half tail
            s = New("maple", "Maple", "Fox", "Sly, quick and up to something", "YIP!", "Yip", "yip", ToyKind.Berry, "#F2894F",
                "Psst. Over here.", "Secret trick: drink water.", "Sneak away for a stretch.", "Look over there. No, really.", "I hid your distractions.", "Clever you. Break time.", "{0}% left. It wasn't me.", "What do you want in return?", "Outfoxed... myself.", "I know where your files are.", "Act natural.", "That wasn't me either.");
            s.Knows("Nose dive", Moves.NoseDive, Moves.Sly); s.IdleSecs = 4.8; s.Bounce = 0.8; s.StepLift = 1.25; s.Narrow = 2; s.HeadLow = 2; s.Hz = 1.1; s.TailCarry = -8; s.Nap = NapKind.Curl; s.Pep = 1.35; s.TailWrap = 74;
            s.Torso(-15, 27.5, 10, 9.4, 10, 28, 11.6); s.Head(19.5, 50.5, 16.6, 20, 15.4, 9); s.Cheek(8.6, 5, 11.4, -4.6); s.Legs(3.5, 4.3, 13, 6.2, -17.5, 7, 6.6, 3.2); s.Ears(EarKind.Pointy, -2, 12, 9, 25.5, 9.4, 2.6, 1.2, 22); s.Tl(TailKind.Bushy, 60, 12.6, 12, 8.5); s.Nose(14.0, -7.6, 9.4, 5.4, 4.3, 2.4, 1.9);
            s.Body = Hex("#E8622C"); s.Belly = Hex("#FFF6E9"); s.Muzzle = Hex("#FFF6E9"); s.Sock = Hex("#3B2523"); s.EarTipDark = true; s.EarIn = Hex("#FFE9D8"); s.TailTip = Hex("#FFF6E9"); s.Ink = Hex("#7E3214"); s.EyeC = Hex("#C98A1E"); s.Eye = EyeKind.Rimmed; s.RingC = Hex("#2A1713"); s.Eyes(38, 5, 3.9, 15, 0.86); s.NoseC = Hex("#2B2021"); s.ChestFur = 1; s.ChestFurC = Hex("#FFF6E9");
            s.Marks(On.Head, 46, -28, 32, 26, 0, "#FFF6E9"); foreach (double e in new double[] { -6, -26, -46 }) s.Tufts.Add(new Tuft(78, e, 5.6, 8.6, 0.6, Hex("#FFF6E9")));
            l.Add(s.Finish());

            // Peanut: a ball with cheeks
            s = New("peanut", "Peanut", "Hamster", "Busy, busy, busy", "SQUEAK!", "Squeak", "squeak", ToyKind.Seed, "#F4B860",
                "Busy! Hi! Busy!", "Sip sip sip! Go go!", "Wheel time! Move move!", "Quick, look away! Count my seeds!", "Work work work! Me too!", "Done! Snack time!", "{0}%! I'd run it on my wheel!", "Careful! Cheeks full!", "Faster than the wheel!", "Mmf! Mouf full!", "42 seeds. 43. 44.", "Don't touch my stash.");
            s.Knows("Stuff cheeks", Moves.StuffCheeks, Moves.Eating); s.SitUp = 0.50; s.IdleSecs = 2.6; s.RestTurn = 28; s.Gait = Gait.Scurry; s.Rest = RestKind.Upright; s.Nap = NapKind.Ball; s.Snack = PropKind.Seed; s.LoadProp = PropKind.Wheel; s.Hz = 2.1; s.Stride = 0.55; s.StepLift = 0.6; s.Bounce = 0.5; s.NapK = 1.5; s.Pep = 1.25; s.PawK = 0.8; s.TailWrap = 0; s.Scale = 0.76;
            s.Torso(-6, 18, 18, 18.8, 3, 19.4, 16.8); s.Head(8.5, 33, 17.2, 21.6, 16, 16); s.Cheek(13.4, 6, 13, -6.4); s.Legs(3.0, 3.5, 11, 7, -6, 11, 4.6, 3.6); s.Ears(EarKind.Round, -3, 14.6, 12.4, 0, 0, 5.8, 0, 0); s.Tl(TailKind.Stub, 0, 2.8, 0, 0);
            s.Body = Hex("#E9A862"); s.Belly = Hex("#FFFCF5"); s.Muzzle = Hex("#FFFCF5"); s.EarIn = Hex("#F7B3A5"); s.TailC = Hex("#F7B3A5"); s.Leg = Hex("#FFFCF5"); s.Sock = Hex("#F9BDAE"); s.NoseC = Hex("#E8746B"); s.BlushA = 0.65; s.NoseEl = -12; s.Eyes(32, -1, 4.6, 0, 1); s.Teeth = true; s.Pad = Hex("#F4978C");
            s.Marks(On.Head, 30, -24, 40, 32, 0, "#FFFCF5"); s.Mark(On.Head, 0, 26, 5.5, 38, 0, "#FFFCF5"); s.Mark(On.Torso, 0.42, 0, 0.44, 11, 0, "#B9733A");
            l.Add(s.Finish());

            // Truffle: a barrel on hooves, led by the nose
            s = New("truffle", "Truffle", "Piglet", "Cheerful, curious, slightly muddy", "OINK!", "Oink", "oink", ToyKind.Duck, "#F59AAE",
                "Oink! Hello, friend!", "Water! Or mud! Mostly water.", "Wiggle everything! Wheee!", "Find something pink. 20 seconds!", "Snout down, let's go!", "Hooray! Mud bath!", "{0}%! Feed it, feed it!", "Oink oink oink!", "Wheeee!", "Something smells yummy.", "I'm clean. Mostly.", "Do you have a puddle?");
            s.Knows("Mud bath", Moves.MudBath, Moves.Snuffle); s.Flab = 0.2; s.IdleSecs = 4.2; s.Bounce = 1.8; s.Hz = 1.3; s.Stride = 0.72; s.StepLift = 1.1; s.HipSway = 1.8; s.Wag = 1.4; s.Nap = NapKind.Side; s.PawK = 0.9; s.TailWrap = 0;
            s.Torso(-18, 22, 15.4, 16.6, 9, 22.6, 15.2); s.MidZ = -0.8; s.Head(23, 38, 18, 19.4, 17, 14); s.Cheek(10.8, 6, 10.4, -6); s.Legs(4.2, 4.3, 14, 8.4, -19.5, 8.8, 6.8, 1.8); s.Ears(EarKind.Pointy, 0, 12.6, 11.4, 19, 8.4, 3.0, 2.0, 40); s.EarFold = 0.8; s.Tl(TailKind.Pig, 24, 1.55, 30, 0); s.MuzX = 16.6; s.MuzZ = -4.8; s.MuzRx = 6.0; s.MuzRy = 7.4; s.MuzRz = 6.2; s.Snout = true;
            s.Body = Hex("#FBB6BF"); s.EarOut = Hex("#F6A0AD"); s.EarIn = Hex("#EE8A9B"); s.Sock = Hex("#A8636F"); s.Muzzle = Hex("#F28E9F"); s.Ink = Hex("#B85F6E"); s.NoseC = Hex("#A8475E"); s.MouthC = Hex("#B0566A"); s.BlushA = 0.75; s.Eyes(40, 9, 3.7, 0, 1);
            l.Add(s.Finish());
            return l;
        }
    }
}
