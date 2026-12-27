using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace PetCursor
{
    /// <summary>What floats through the air in a home.</summary>
    enum Air { None, Snow, Leaves, Petals, Stars, Dust, Gum }

    /// <summary>Fifteen little homes, one per pet: soft, flat shapes without outlines, so the pet always stands out.
    /// They are designed on a 944 x 348 sheet with the floor at 236; the pet stands around (262, 262).</summary>
    static class Homes
    {
        public const double W = 944, H = 348, Floor = 236; static DrawingContext g;

        // ------------------------------------------------------------------ building blocks

        static Brush C(string c) { return Ink.Solid(Species.Hex(c)); }
        static Brush C(string c, double a) { return Ink.Solid(Ink.A(Species.Hex(c), a)); }
        static void Sky(string top, string low) { LinearGradientBrush b = new LinearGradientBrush(Species.Hex(top), Species.Hex(low), 90); b.Freeze(); g.DrawRectangle(b, null, new Rect(0, 0, W, H)); }
        static void Box(string c, double x, double y, double w, double h, double r) { g.DrawRoundedRectangle(C(c), null, new Rect(x, y, w, h), r, r); }
        static void Oval(string c, double x, double y, double rx, double ry) { g.DrawEllipse(C(c), null, new Point(x, y), rx, ry); }
        static void Oval(string c, double a, double x, double y, double rx, double ry) { g.DrawEllipse(C(c, a), null, new Point(x, y), rx, ry); }
        static void Path(string c, string d) { g.DrawGeometry(C(c), null, Shapes.Path(d)); }
        static void Path(string c, string d, double x, double y, double s) { g.PushTransform(new MatrixTransform(s, 0, 0, s, x, y)); g.DrawGeometry(C(c), null, Shapes.Path(d)); g.Pop(); }
        static void Line(string c, double w, double x0, double y0, double x1, double y1) { g.DrawLine(Ink.Line(Species.Hex(c), w), new Point(x0, y0), new Point(x1, y1)); }
        static void Curve(string c, double w, string d) { g.DrawGeometry(null, Ink.Line(Species.Hex(c), w), Shapes.Path(d)); }
        static void Ground(string c) { Box(c, -10, Floor, W + 20, H, 0); }
        /// <summary>A softly curved piece of land.</summary>
        static void Hill(string c, double x, double y, double rx, double ry) { Oval(c, x, y, rx, ry); }
        static void Sun(double x, double y, double r, string c) { Oval(c, 0.25, x, y, r * 1.7, r * 1.7); Oval(c, 0.35, x, y, r * 1.32, r * 1.32); Oval(c, x, y, r, r); }
        static void Cloud(double x, double y, double s, double a) { g.PushOpacity(a); Oval("#FFFFFF", x, y, 24 * s, 13 * s); Oval("#FFFFFF", x - 19 * s, y + 5 * s, 17 * s, 9 * s); Oval("#FFFFFF", x + 21 * s, y + 5 * s, 19 * s, 9 * s); Oval("#FFFFFF", x + 6 * s, y - 7 * s, 15 * s, 12 * s); g.Pop(); }
        static void Pine(string c, string light, double x, double y, double h, bool snow) { Box("#9A7B66", x - h * 0.035, y - h * 0.12, h * 0.07, h * 0.13, 1); for (int i = 0; i < 3; i++) { double b = y - h * (0.08 + i * 0.25), w = h * (0.29 - i * 0.065), t = b - h * 0.42; Path(i == 0 ? c : i == 1 ? c : light, F("M{0},{1} Q{2},{3} {4},{1} L{5},{6} Z", x - w, b, x, b + h * 0.05, x + w, x, t)); if (snow) Path("#FFFFFF", F("M{0},{1} L{2},{3} Q{4},{5} {0},{1} Z", x, t, x + w * 0.42, t + h * 0.18, x, t + h * 0.13)); } }
        static void Tree(string crown, string shade, string trunk, double x, double y, double h) { Path(trunk, F("M{0},{1} L{2},{3} L{4},{3} L{5},{1} Z", x - h * 0.05, y, x - h * 0.028, y - h * 0.5, x + h * 0.028, x + h * 0.05)); Oval(shade, x + h * 0.04, y - h * 0.62, h * 0.29, h * 0.28); Oval(crown, x - h * 0.02, y - h * 0.66, h * 0.28, h * 0.28); Oval(crown, x - h * 0.17, y - h * 0.52, h * 0.16, h * 0.15); Oval(crown, x + h * 0.17, y - h * 0.55, h * 0.15, h * 0.15); }
        static void Grass(string c, double x, double y, double s) { Path(c, "M-7,0 Q-7,-7 -10,-11 Q-3,-8 -2,-1 Q-1,-10 1,-15 Q3,-8 2,-1 Q4,-7 10,-10 Q7,-6 7,0 Z", x, y, s); }
        static void Flower(string petal, string heart, double x, double y, double s) { Line("#86B96A", 1.8 * s, x, y, x, y + 13 * s); for (int i = 0; i < 5; i++) { double a = i * U.Tau / 5 - Math.PI / 2; Oval(petal, x + 4 * s * Math.Cos(a), y + 4 * s * Math.Sin(a), 3.2 * s, 3.2 * s); } Oval(heart, x, y, 2.6 * s, 2.6 * s); }
        static void Boards(string c, double gap) { for (double y = Floor + gap; y < H; y += gap *= 1.25) Line(c, 1.6, 0, y, W, y); }
        static void Rug(string a, string b, double x, double y, double rx, double ry) { Oval(a, x, y, rx, ry); Oval(b, x, y, rx * 0.84, ry * 0.82); Oval(a, x, y, rx * 0.70, ry * 0.66); }
        static void Pane(string frame, string glass, double x, double y, double w, double h) { Box(frame, x - 7, y - 7, w + 14, h + 14, 9); Box(glass, x, y, w, h, 4); }
        static void Bars(string frame, double x, double y, double w, double h) { Line(frame, 5, x + w / 2, y, x + w / 2, y + h); Line(frame, 5, x, y + h / 2, x + w, y + h / 2); }
        static void Pot(string pot, string leaf, double x, double y, double s) { foreach (int k in new int[] { -2, -1, 0, 1, 2 }) { g.PushTransform(new RotateTransform(k * 24, x, y - 16 * s)); Oval(leaf, x, y - 33 * s, 5.5 * s, 18 * s); g.Pop(); } Path(pot, "M-13,-18 L13,-18 L9.5,0 L-9.5,0 Z", x, y, s); Box(pot, x - 15 * s, y - 21 * s, 30 * s, 6 * s, 2 * s); }
        static string F(string f, params object[] a) { return string.Format(System.Globalization.CultureInfo.InvariantCulture, f, a); }

        // ------------------------------------------------------------------ the homes

        public static Air AirOf(Species s)
        {
            switch (s.Id) { case "midnight": return Air.Stars; case "koda": return Air.Snow; case "maple": return Air.Leaves; case "mochi": return Air.Petals; case "gumdrop": case "bao": return Air.Gum; case "marmalade": case "latte": case "cocoa": case "teddy": case "peanut": return Air.Dust; default: return Air.None; }
        }

        public static void Draw(DrawingContext dc, Species s)
        {
            g = dc;
            switch (s.Id)
            {
                case "midnight": Rooftop(); break; case "marmalade": Kitchen(); break; case "latte": Salon(); break; case "biscuit": Garden(); break; case "waffle": Porch(); break;
                case "domino": Park(); break; case "koda": Snow(); break; case "mochi": Meadow(); break; case "cocoa": Bedroom(); break; case "bao": Grove(); break;
                case "teddy": Nursery(); break; case "gumdrop": Gumtrees(); break; case "maple": Autumn(); break; case "peanut": Cage(); break; default: Farm(); break;
            }
            g = null;
        }

        static void Rooftop()
        {
            Sky("#3A3D70", "#A58FC0"); Oval("#F9EBB8", 0.16, 424, 86, 84, 84); Oval("#F9EBB8", 0.22, 424, 86, 64, 64); Oval("#F9EBB8", 424, 86, 46, 46); Oval("#EBD79A", 410, 76, 9, 8); Oval("#EBD79A", 436, 98, 12, 10); Oval("#EBD79A", 440, 68, 5, 5);
            double[] tops = { 0, 178, 46, 46, 150, 40, 86, 190, 52, 138, 166, 38, 176, 184, 60, 236, 158, 44, 280, 180, 54, 334, 168, 36, 370, 192, 66, 436, 160, 42, 478, 182, 58, 536, 150, 50, 586, 186, 70, 656, 162, 46, 702, 184, 60, 762, 156, 42, 804, 180, 66, 870, 166, 80 };
            for (int i = 0; i < tops.Length; i += 3) { Box("#54548C", tops[i], tops[i + 1], tops[i + 2], 100, 2); for (int k = 0; k < 6; k++) if ((i * 7 + k * 5) % 4 == 0) Box("#F6D98A", tops[i] + 8 + k % 3 * 12, tops[i + 1] + 10 + k / 3 * 16, 5, 7, 1); }
            Box("#B27A86", 62, 168, 56, 90, 2); Box("#8F5E70", 55, 158, 70, 15, 3); for (int r = 0; r < 4; r++) for (int k = 0; k < 2; k++) Box("#C48D96", 66 + k * 26 + r % 2 * 5, 179 + r * 14, 20, 8, 1.5);
            Box("#7E5A7E", 0, Floor - 8, W, 130, 0); for (int r = 0; r < 6; r++) for (int k = -1; k < 27; k++) Oval(r % 2 == 0 ? "#8C6589" : "#84607F", k * 38 + r % 2 * 19, Floor - 4 + r * 20, 20.5, 15); Box("#6E4C70", 0, Floor - 14, W, 9, 4);
        }
        static void Kitchen()
        {
            Sky("#FFE6BD", "#FFF3DC"); for (int x = 0; x < 26; x++) Line("#FCDDA9", 5, x * 38 + 12, 0, x * 38 + 12, Floor); Pane("#FFFFFF", "#BFE3F7", 330, 42, 142, 112); Sun(438, 82, 20, "#FFD465"); Cloud(376, 116, 0.75, 0.95); Bars("#FFFFFF", 330, 42, 142, 112);
            Path("#F08A5B", "M318,28 L402,28 C396,70 372,96 324,108 Z"); Path("#F08A5B", "M484,28 L400,28 C406,70 430,96 478,108 Z"); Box("#C9824E", 306, 22, 190, 8, 4); Box("#FFFFFF", 318, 160, 166, 9, 3); Pot("#D9774F", "#8CBF6C", 350, 160, 0.8);
            Box("#F4C78E", 40, 116, 170, 10, 4); Box("#7DB7C9", 56, 78, 30, 38, 5); Box("#FFFFFF", 61, 90, 20, 14, 2); Box("#E9907A", 96, 84, 28, 32, 5); Box("#FFFFFF", 100, 93, 20, 12, 2); Box("#A8C77C", 134, 74, 26, 42, 5); Oval("#F2D27A", 184, 104, 14, 12);
            Ground("#E3AE77"); Boards("#D49C63", 17); Box("#CF9359", 0, Floor - 4, W, 8, 0); Rug("#F3C04F", "#FBE3A4", 262, 290, 150, 36); Oval("#C98A4F", 0.35, 96, 306, 46, 10); Path("#4E97C9", "M52,284 L140,284 L130,309 L62,309 Z"); Oval("#6DB1DD", 96, 284, 44, 9); Oval("#B97A45", 96, 282, 36, 7); Oval("#C98A52", 84, 278, 12, 6); Oval("#C98A52", 106, 278, 13, 7); Oval("#D49A60", 95, 274, 11, 6); Path("#FFFFFF", "M82,297 C88,291 98,291 104,297 L111,292 L111,303 L104,298 C98,304 88,304 82,297 Z");
        }
        static void Salon()
        {
            Sky("#DCE4F8", "#F3EFFB"); for (int x = 0; x < 12; x++) for (int y = 0; y < 3; y++) Path("#CFD9F3", "M0,-9 L6,0 L0,9 L-6,0 Z", x * 84 + 30 + y % 2 * 42, 40 + y * 70, 1);
            Oval("#E2BE72", 412, 108, 62, 82); Oval("#EAF5FC", 412, 108, 53, 72); Path("#FFFFFF", "M382,140 L424,60 L438,66 L396,150 Z"); Path("#E2BE72", "M392,30 C398,14 426,14 432,30 L424,30 C420,24 404,24 400,30 Z"); Oval("#E2BE72", 412, 18, 7, 7);
            Path("#A99BDB", "M0,0 L132,0 C126,86 94,150 26,176 L26,240 L0,240 Z"); Path("#988ACF", "M44,0 L70,0 C66,84 50,140 26,168 L18,172 C36,130 44,70 44,0 Z M100,0 L118,0 C112,76 86,136 40,170 C78,126 98,70 100,0 Z"); Box("#E2BE72", 12, 168, 26, 9, 4); Box("#E2BE72", 0, 0, 200, 7, 3);
            Ground("#D7CDEC"); for (int k = -2; k < 14; k++) { Line("#C9BCE4", 1.6, k * 84, H, k * 60 + 130, Floor); } Box("#BFB0DE", 0, Floor - 3, W, 6, 0);
            Oval("#8C7CC0", 0.25, 262, 318, 176, 20); Path("#6E9FDC", "M112,268 C98,262 100,250 114,252 C200,244 324,244 410,252 C424,250 426,262 412,268 C424,300 420,316 404,314 C320,322 204,322 120,314 C104,316 100,300 112,268 Z"); Path("#89B4E8", "M120,264 C200,250 324,250 404,264 C324,284 200,284 120,264 Z"); foreach (int x in new int[] { 108, 416 }) { Oval("#E2BE72", x, 312, 7, 7); Path("#E2BE72", "M-5,4 L5,4 L7,20 L-7,20 Z", x, 312, 1); }
        }
        static void Garden()
        {
            Sky("#BFE4F8", "#EEF9FE"); Sun(76, 62, 24, "#FFD667"); Cloud(206, 58, 1.15, 0.95); Cloud(436, 88, 0.9, 0.9); Cloud(660, 50, 1.2, 0.9); Hill("#B9DE93", 120, 262, 250, 74); Hill("#A9D584", 520, 268, 330, 82); Tree("#8CC76D", "#79B75C", "#A9825F", 470, 226, 128); Tree("#9AD07A", "#84BF66", "#A9825F", 28, 222, 96);
            for (int x = 0; x < 34; x++) Path("#FFFFFF", "M0,8 L8,0 L16,8 L16,58 L0,58 Z", x * 28 + 2, 184, 1); Box("#F3F4F0", 0, 200, W, 7, 0); Box("#F3F4F0", 0, 222, W, 7, 0); Ground("#9BD06E"); Oval("#8AC45D", 0.6, 262, 292, 190, 38);
            Path("#F6E3BE", "M64,206 L64,266 L160,266 L160,206 L112,168 Z"); Path("#E8605A", "M46,214 L112,156 L178,214 L166,222 L112,176 L58,222 Z"); Path("#7A5742", "M92,266 L92,236 C92,212 132,212 132,236 L132,266 Z"); Box("#FFFFFF", 92, 196, 40, 13, 3); g.PushTransform(new TranslateTransform(112, 203)); g.PushTransform(new ScaleTransform(0.75, 0.75)); Toys.Pads(g, Species.Hex("#E8605A")); g.Pop(); g.Pop();
            double[] f = { 30, 296, 1.1, 200, 326, 1, 402, 276, 0.95, 440, 316, 1.2, 484, 284, 1 }; string[] fc = { "#FFFFFF", "#FF9DB5", "#FFE17A", "#FFFFFF", "#FF9DB5" }; for (int i = 0; i < 5; i++) Flower(fc[i], "#F7B733", f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); Grass("#7FB956", 352, 330, 1.1); Grass("#7FB956", 66, 330, 1.2); Grass("#7FB956", 500, 332, 1);
        }
        static void Porch()
        {
            Sky("#FBE3C6", "#FDEEDB"); for (int y = 0; y < 16; y++) Line("#F5D6B2", 2, 0, y * 16 + 6, W, y * 16 + 6); Box("#FFFFFF", 172, 26, 128, 214, 8); Box("#4FA3A0", 182, 36, 108, 204, 6); Box("#438F8D", 194, 50, 84, 66, 5); Box("#D3F0F2", 199, 55, 74, 56, 4); Line("#438F8D", 4, 236, 55, 236, 111); Box("#438F8D", 194, 130, 84, 96, 5); Oval("#F4C85A", 278, 142, 5, 5); Box("#F4C85A", 220, 150, 32, 9, 3);
            Pane("#FFFFFF", "#CDEBF5", 372, 62, 106, 88); Path("#F7B7A6", "M372,62 L426,62 C420,92 402,104 372,110 Z"); Path("#F7B7A6", "M478,62 L424,62 C430,92 448,104 478,110 Z"); Bars("#FFFFFF", 372, 62, 106, 88); Box("#C98355", 362, 156, 126, 18, 4); foreach (int x in new int[] { 380, 402, 424, 446, 468 }) Flower(x % 44 == 28 ? "#FF8FA3" : "#FFD05E", "#FFF3D0", x, 145, 0.95);
            Path("#5B5F6B", "M330,60 L346,60 L352,84 L324,84 Z"); Oval("#FFE9A0", 0.35, 338, 92, 28, 28); Oval("#FFF0B8", 338, 90, 9, 9); Pot("#D9774F", "#7DB26A", 132, 250, 1.35); Pot("#D9774F", "#7DB26A", 338, 246, 1.05); Ground("#DDAE80"); Boards("#CC9A6A", 18); Box("#CC9A6A", 0, Floor - 3, W, 6, 0);
            Oval("#9C6B45", 0.25, 262, 306, 128, 22); Path("#A9724A", "M160,282 L364,282 L386,322 L138,322 Z"); Path("#BC8459", "M172,288 L352,288 L368,316 L156,316 Z"); Line("#B08A62", 5, 58, 306, 58, 232); Box("#FFFFFF", 14, 196, 88, 50, 6); FormattedText t = Fx.Text("BEWARE\nOF THE DOG", new Typeface(Skin.Head, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 11.5, C("#D9534F"), 88); g.DrawText(t, new Point(14, 205));
        }
        static void Park()
        {
            Sky("#CDEBFA", "#FBF6EE"); Cloud(98, 56, 1.2, 0.95); Cloud(330, 40, 0.8, 0.9); Cloud(470, 84, 1, 0.9); Cloud(740, 60, 1.2, 0.9); Hill("#C4E3A0", 90, 270, 260, 98); Hill("#B3D98C", 470, 276, 300, 108); Hill("#C4E3A0", 830, 270, 260, 98); Tree("#8FCB78", "#7DBB66", "#A9825F", 62, 224, 136); Tree("#A2D487", "#8CC46F", "#A9825F", 134, 220, 92); Tree("#8FCB78", "#7DBB66", "#A9825F", 494, 224, 118);
            Oval("#F2777A", 404, 108, 30, 9.5); Oval("#F9A6A6", 404, 105.5, 20, 5.6); Curve("#FFFFFF", 2.6, "M362,116 C350,120 340,126 332,134 M368,125 C358,129 350,134 344,141"); Ground("#9ED073"); Path("#EFD9B4", "M150,348 C180,300 236,262 420,236 L470,236 C380,272 356,306 380,348 Z");
            Oval("#6B9C4A", 0.35, 92, 300, 40, 9); Box("#E5544F", 70, 226, 44, 72, 6); Oval("#E5544F", 92, 228, 22, 17); Box("#C9413E", 64, 224, 56, 9, 4); Box("#C9413E", 62, 290, 60, 11, 4); Oval("#C9413E", 92, 208, 6, 5); Oval("#F3B04A", 92, 257, 12, 12); Oval("#C9413E", 92, 257, 6, 6); Box("#C9413E", 56, 250, 14, 14, 3); Box("#C9413E", 114, 250, 14, 14, 3); Box("#F28A83", 76, 236, 6, 48, 3); Grass("#83BC58", 452, 312, 1.2); Grass("#83BC58", 30, 330, 1.1); Flower("#FFFFFF", "#F7B733", 486, 296, 1); Flower("#FFFFFF", "#F7B733", 158, 252, 0.8);
        }
        static void Snow()
        {
            Sky("#A9CFF0", "#EAF5FD"); Path("#CFF3E6", "M-20,52 C120,0 230,72 360,30 C440,6 520,34 640,44 C760,54 860,18 964,30 L964,58 C860,46 760,84 640,74 C520,64 440,38 360,60 C240,98 130,34 -20,88 Z"); Path("#8FB3D6", "M-20,240 L96,82 L196,240 Z"); Path("#FFFFFF", "M96,82 L128,133 L112,126 L98,140 L82,124 L66,123 Z"); Path("#9FC0DF", "M150,240 L292,58 L440,240 Z"); Path("#FFFFFF", "M292,58 L332,107 L314,104 L298,122 L278,102 L254,107 Z"); Path("#8FB3D6", "M380,240 L494,96 L620,240 Z"); Path("#FFFFFF", "M494,96 L530,137 L510,134 L496,148 L480,130 L460,139 Z"); Path("#9FC0DF", "M600,240 L740,70 L900,240 Z");
            Hill("#DDECF8", 120, 262, 260, 54); Hill("#EEF6FC", 520, 266, 320, 60); Pine("#6FA38F", "#7FB39E", 470, 246, 132, true); Pine("#5F9380", "#6FA38F", 432, 252, 92, true); Pine("#6FA38F", "#7FB39E", 28, 246, 120, true); Ground("#F7FBFE"); Oval("#DCEAF6", 262, 298, 190, 30);
            Path("#E3F0FA", "M58,268 C58,196 180,196 180,268 Z"); foreach (string d in new string[] { "M62,246 L176,246", "M72,226 L166,226", "M96,208 L142,208", "M92,246 L92,268", "M88,226 L82,246", "M120,206 L120,226", "M150,226 L158,246", "M146,246 L146,268" }) Curve("#C3DAEC", 2, d); Path("#6E93B5", "M100,268 L100,250 C100,228 138,228 138,250 L138,268 Z"); Curve("#F1F8FD", 7, "M97,268 L97,250 C97,225 141,225 141,250 L141,268"); Oval("#FFFFFF", 70, 334, 60, 14); Oval("#FFFFFF", 450, 330, 70, 14);
        }
        static void Meadow()
        {
            Sky("#FFDDE6", "#FFF7F2"); Sun(420, 78, 26, "#FFE9A8"); Cloud(120, 58, 1.1, 0.9); Cloud(300, 40, 0.8, 0.85); Hill("#CBE8B0", 90, 280, 260, 116); Hill("#BCE09E", 480, 284, 300, 110); Hill("#CBE8B0", 850, 280, 250, 112);
            Path("#A97F5C", "M70,236 L70,214 C70,184 122,184 122,214 L122,236 Z"); Path("#F39BB0", "M76,236 L76,215 C76,191 116,191 116,215 L116,236 Z"); Oval("#FFE59A", 109, 218, 2.6, 2.6); Oval("#FFF6E0", 96, 208, 7, 7); Tree("#FFC4D3", "#F9AFC2", "#A9825F", 470, 230, 138); Tree("#FFD3DE", "#FBBBCB", "#A9825F", 24, 222, 88); Ground("#ABD987"); Path("#B98B63", "M0,300 C160,290 360,290 560,302 L560,348 L0,348 Z"); Path("#A87A54", "M0,322 C160,312 360,312 560,324 L560,330 C360,318 160,318 0,328 Z");
            foreach (int x in new int[] { 34, 84, 136, 392, 444, 496 }) { Oval("#F28B3C", x, 301, 8.5, 7); foreach (int k in new int[] { -1, 0, 1 }) { g.PushTransform(new RotateTransform(k * 24, x, 296)); Oval("#6DB45A", x, 281, 3.8, 15); g.Pop(); } } Flower("#FFFFFF", "#F7B733", 176, 258, 0.9); Flower("#FF9DB5", "#FFF1C4", 366, 254, 0.95); Flower("#FFFFFF", "#F7B733", 512, 256, 0.9); Grass("#8FC46C", 150, 262, 0.9); Grass("#8FC46C", 408, 262, 0.9);
        }
        static void Bedroom()
        {
            Sky("#EFD2B8", "#F8E6D3"); for (int x = 0; x < 20; x++) for (int y = 0; y < 5; y++) Oval("#E9C5A6", x * 50 + 14 + y % 2 * 25, y * 46 + 22, 3.4, 3.4); Pane("#FFF8EE", "#7D86B8", 346, 34, 118, 104); Oval("#FBEDBE", 426, 70, 17, 17); Oval("#7D86B8", 418, 65, 15, 15); foreach (Point p in new Point[] { new Point(366, 58), new Point(384, 92), new Point(446, 112), new Point(366, 118) }) Oval("#FBEDBE", p.X, p.Y, 1.8, 1.8); Bars("#FFF8EE", 346, 34, 118, 104);
            Curve("#B98F6C", 2.2, "M0,30 C60,62 140,62 210,26 C250,50 300,48 336,22"); foreach (Point p in new Point[] { new Point(34, 46), new Point(74, 55), new Point(116, 56), new Point(158, 49), new Point(196, 36), new Point(240, 42), new Point(284, 45) }) { Oval("#FFE7A3", 0.4, p.X, p.Y + 6, 11, 11); Oval("#FFDF8A", p.X, p.Y + 6, 4.8, 6); }
            Path("#A97751", "M12,130 C12,96 60,92 74,116 C100,84 190,84 214,112 L214,250 L12,250 Z"); Path("#BC8961", "M26,140 C28,112 62,110 76,130 C104,102 180,102 200,126 L200,250 L26,250 Z"); Path("#FFF7EC", "M36,218 C28,176 52,166 112,170 C170,166 192,178 184,218 C176,242 46,242 36,218 Z"); Path("#F4E3CF", "M52,206 C80,196 140,196 168,206 C140,202 80,202 52,206 Z");
            Path("#E58F5B", "M-10,232 C160,218 420,218 580,236 L580,360 L-10,360 Z"); string[] q = { "#F3B27F", "#FBE0BD", "#D97F6B", "#F7C988" }; for (int r = 0; r < 4; r++) for (int k = 0; k < 11; k++) Box(q[(k * 3 + r * 2) % 4], k * 54 - 8 + r % 2 * 6, 240 + r * 30, 48, 25, 7); Path("#FFF7EC", "M-10,226 C160,212 420,212 580,230 L580,246 C420,230 160,230 -10,244 Z");
        }
        static void Grove()
        {
            Sky("#D3EDC2", "#F4FAE8"); Sun(410, 82, 30, "#FFF6C9"); double[] far = { 18, 64, 120, 172, 236, 300, 356, 408, 462, 512, 580, 660, 740, 820, 900 }; foreach (double x in far) Stalk("#C1E2A6", "#AFD692", x, 9, 0); double[] near = { 40, 92, 446, 494, 620, 780 }; foreach (double x in near) Stalk("#8CC765", "#72B04C", x, 15, 6);
            Ground("#A6D07F"); Hill("#98C671", 80, 250, 190, 26); Hill("#98C671", 520, 252, 220, 28); Oval("#8ABB62", 0.6, 262, 296, 180, 34); Oval("#A7AEA4", 440, 296, 44, 22); Oval("#BCC3B8", 434, 289, 34, 14); Oval("#9FCB79", 452, 284, 14, 5); Grass("#79AE52", 96, 300, 1.3); Grass("#79AE52", 34, 328, 1.2); Grass("#79AE52", 500, 330, 1.2); Grass("#79AE52", 372, 262, 0.9);
        }
        static void Stalk(string c, string node, double x, double w, double lean) { for (int i = 0; i < 6; i++) { double y = Floor + 14 - i * 47; Box(c, x - w / 2 + i * lean * 0.12, y - 46, w, 45, w * 0.28); Box(node, x - w / 2 - 1 + i * lean * 0.12, y - 3, w + 2, 4, 2); } for (int i = 1; i < 5; i += w > 10 ? 1 : 2) { double y = Floor - i * 47, s = i % 2 == 0 ? 1 : -1; Path(node, F("M{0},{1} Q{2},{3} {4},{5} Q{6},{7} {0},{1} Z", x + s * w / 2, y, x + s * 14, y - 18, x + s * 34, y - 14, x + s * 22, y + 1)); Path(c, F("M{0},{1} Q{2},{3} {4},{5} Q{6},{7} {0},{1} Z", x + s * w / 2, y, x + s * 20, y - 4, x + s * 32, y + 10, x + s * 14, y + 10)); } }
        static void Nursery()
        {
            Sky("#FBE3B4", "#FDF1D6"); for (int x = 0; x < 16; x++) for (int y = 0; y < 4; y++) Path("#F6D797", "M0,-6 L1.7,-2 L6,-1.8 L2.7,1 L3.8,5.2 L0,2.8 L-3.8,5.2 L-2.7,1 L-6,-1.8 L-1.7,-2 Z", x * 64 + 20 + y % 2 * 32, y * 56 + 30, 1); Curve("#C98E5A", 2, "M0,18 C120,58 260,58 390,14"); string[] bc = { "#E9776B", "#7DB7C9", "#F2B24A", "#9CC677", "#E9776B", "#7DB7C9", "#F2B24A" }; for (int i = 0; i < 7; i++) { double x = 24 + i * 50, y = 25 + 23 * Math.Sin(Math.PI * (x / 390)); Path(bc[i], "M-13,0 L13,0 L0,24 Z", x, y, 1); }
            Box("#C98E5A", 340, 128, 170, 10, 4); Box("#E9776B", 352, 88, 13, 40, 2); Box("#7DB7C9", 367, 82, 11, 46, 2); Box("#F2B24A", 380, 92, 14, 36, 2); Box("#9CC677", 396, 86, 11, 42, 2); Box("#B48BC9", 409, 94, 13, 34, 2); Oval("#FFFFFF", 462, 104, 22, 22); Oval("#E9776B", 462, 104, 16, 16); Oval("#FFFFFF", 462, 104, 9, 9); Box("#C98E5A", 456, 124, 12, 5, 2);
            Ground("#E8BE86"); Boards("#DAAC70", 18); Box("#D4A264", 0, Floor - 4, W, 8, 0); Rug("#E98F7F", "#FBE6C4", 262, 292, 158, 38); Block("#7DB7C9", "A", 54, 252); Block("#F2B24A", "B", 98, 258); Block("#E9776B", "C", 76, 212); Path("#E9776B", "M440,268 C440,236 506,236 506,268 C506,284 440,284 440,268 Z"); Path("#FFFFFF", "M462,246 C468,258 468,270 462,279 L484,279 C490,268 490,256 484,246 Z");
        }
        static void Block(string c, string letter, double x, double y) { Box(c, x, y, 42, 42, 6); Box("#FFF7E6", x + 5, y + 5, 32, 32, 4); g.DrawText(Fx.Text(letter, new Typeface(Skin.Head, FontStyles.Normal, FontWeights.Bold, FontStretches.Normal), 22, C(c), 42), new Point(x, y + 6)); }
        static void Gumtrees()
        {
            Sky("#CDE9EC", "#F1FAF0"); Sun(300, 74, 24, "#FFEDB0"); Cloud(190, 60, 0.9, 0.8); Hill("#BFE0CD", 120, 270, 260, 90); Hill("#B1D8C0", 560, 276, 320, 96); Trunk("#CBB9A6", "#BBA792", 456, 44); Trunk("#D6C7B6", "#C6B5A2", 64, 54); Trunk("#D6C7B6", "#C6B5A2", 640, 36); Trunk("#CBB9A6", "#BBA792", 820, 48); Curve("#CBB9A6", 13, "M70,96 C130,86 178,70 214,40"); Curve("#CBB9A6", 11, "M452,120 C410,104 380,92 356,64");
            double[] l = { 206, 44, 176, 62, 142, 78, 224, 30, 106, 88, 356, 64, 376, 84, 404, 98, 340, 52, 30, 60, 6, 40, 88, 40, 440, 30, 486, 48, 516, 28 }; for (int i = 0; i < l.Length; i += 2) for (int k = 0; k < 4; k++) { g.PushTransform(new RotateTransform(k * 30 - 46 + i * 3, l[i], l[i + 1])); Path(k % 2 == 0 ? "#7FC4A0" : "#96D2B2", "M0,0 C-8,12 -7,30 0,42 C7,30 8,12 0,0 Z", l[i], l[i + 1], 1); g.Pop(); }
            Ground("#A3D3B4"); Oval("#8FC4A3", 0.7, 262, 294, 180, 34); Grass("#74B08F", 140, 298, 1.3); Grass("#74B08F", 400, 312, 1.2); Grass("#74B08F", 26, 326, 1.1); Oval("#B9C2B6", 420, 276, 30, 13); Flower("#FFFFFF", "#F7B733", 180, 258, 0.8); Flower("#FFD9A0", "#F28B3C", 496, 296, 1);
        }
        static void Trunk(string c, string dark, double x, double w) { Path(c, F("M{0},{1} C{2},{3} {4},{5} {4},-10 L{6},-10 C{6},{5} {7},{3} {8},{1} Z", x - w * 0.86, Floor + 26, x - w * 0.5, Floor - 20, x - w * 0.42, 120, x + w * 0.42, x + w * 0.5, x + w * 0.9)); foreach (int y in new int[] { 40, 96, 150, 196 }) Curve(dark, 3, F("M{0},{1} q{2},6 {3},1", x - w * 0.22, y, w * 0.2, w * 0.36)); }
        static void Autumn()
        {
            Sky("#FFD7AC", "#FFF3E0"); Sun(376, 92, 32, "#FFE7B0"); Hill("#F6C48A", 100, 276, 270, 104); Hill("#F2B777", 540, 280, 320, 108); Tree("#E98A45", "#D9752F", "#9A6B4C", 470, 232, 156); Tree("#F2B04C", "#E59B35", "#9A6B4C", 410, 228, 104); Tree("#E06F4B", "#CB5A38", "#9A6B4C", 52, 232, 164); Tree("#F2A24C", "#E08C35", "#9A6B4C", 128, 226, 100);
            Ground("#E7A463"); Oval("#D98F4C", 0.6, 262, 294, 186, 34); string[] lc = { "#D9752F", "#F2B04C", "#CB5A38", "#F6CB78" }; for (int i = 0; i < 26; i++) { double x = (i * 67 + 20) % 560, y = 252 + (i * 41) % 88; if (Math.Abs(x - 262) < 90 && y < 300) continue; g.PushTransform(new RotateTransform(i * 47, x, y)); Path(lc[i % 4], "M0,-6 C5,-4 6,3 0,7 C-6,3 -5,-4 0,-6 Z", x, y, 1.05); g.Pop(); }
            Shroom(108, 296, 1.25); Shroom(136, 304, 0.85); Shroom(438, 300, 1); Path("#8C5F43", "M452,262 C452,236 520,236 520,262 L520,268 L452,268 Z"); Oval("#B98560", 520, 254, 9, 15); Oval("#D9A67C", 520, 254, 5.5, 10); Oval("#B98560", 520, 254, 2.5, 5);
        }
        static void Shroom(double x, double y, double s) { Path("#FFF6E6", "M-5,0 L-4,-14 L4,-14 L5,0 Q0,3 -5,0 Z", x, y, s); Path("#E2564A", "M-15,-12 C-14,-28 14,-28 15,-12 C8,-8 -8,-8 -15,-12 Z", x, y, s); Oval("#FFFFFF", x - 6 * s, y - 17 * s, 2.6 * s, 2 * s); Oval("#FFFFFF", x + 4 * s, y - 20 * s, 2.4 * s, 1.8 * s); Oval("#FFFFFF", x + 8 * s, y - 14 * s, 1.8 * s, 1.4 * s); }
        static void Cage()
        {
            Sky("#FFEBBE", "#FFF6E0"); for (int x = 0; x < 32; x++) Line("#F8DDA3", 3.4, x * 31 + 8, 0, x * 31 + 8, Floor); Box("#F0C77C", 0, 34, W, 7, 3); Oval("#7DB7C9", 426, 142, 88, 88); Oval("#FFF3D6", 426, 142, 74, 74); for (int i = 0; i < 12; i++) { g.PushTransform(new RotateTransform(i * 30, 426, 142)); Line("#A7D2DE", 4, 426, 70, 426, 84); g.Pop(); } Line("#5E9DB1", 6, 426, 142, 382, 252); Line("#5E9DB1", 6, 426, 142, 470, 252); for (int i = 0; i < 4; i++) { g.PushTransform(new RotateTransform(i * 45 + 20, 426, 142)); Line("#A7D2DE", 4, 426, 70, 426, 214); g.Pop(); } Oval("#5E9DB1", 426, 142, 11, 11);
            Path("#E9907A", "M-10,64 C60,58 118,64 150,112 C158,126 160,140 160,156 L116,156 C114,120 80,104 -10,110 Z"); Path("#F5B3A2", "M-10,74 C60,68 108,76 136,114 L128,120 C100,88 60,80 -10,86 Z"); Box("#D97A63", 110, 150, 56, 13, 6); Box("#CFEAF3", 236, 0, 30, 74, 8); Box("#9CCBDD", 236, 26, 30, 48, 8); Box("#E9776B", 232, 68, 38, 11, 4); Line("#B9BDC2", 6, 251, 78, 262, 100);
            Ground("#F1CF94"); string[] sc = { "#E3B972", "#FBE4B8", "#D9AB62" }; for (int i = 0; i < 170; i++) { double x = U.Frac(i * 0.7548776662) * 960, y = Floor + 6 + U.Frac(i * 0.5698402910) * 104; g.PushTransform(new RotateTransform(i * 61, x, y)); Curve(sc[i % 3], 3.2, F("M{0},{1} q6,-4 12,0", x - 6, y)); g.Pop(); }
            Path("#C48B57", "M30,226 L30,292 L138,292 L138,226 L84,188 Z"); Path("#A9713F", "M16,232 L84,180 L152,232 L143,241 L84,197 L25,241 Z"); Oval("#6B452A", 84, 260, 23, 25); Box("#6B452A", 61, 262, 46, 30, 0); double[] n = { 414, 300, 432, 306, 450, 299, 426, 294, 441, 293 }; for (int i = 0; i < 10; i += 2) Path("#6A625C", "M0,-9 C5,-5 6,4 0,9 C-6,4 -5,-5 0,-9 Z", n[i], n[i + 1], 1.05);
        }
        static void Farm()
        {
            Sky("#BFE6F8", "#F4FBFE"); Sun(470, 62, 24, "#FFD667"); Cloud(330, 52, 1, 0.95); Cloud(60, 44, 0.9, 0.9); Hill("#C6E59E", 60, 274, 280, 100); Hill("#B4DB88", 500, 280, 340, 104); for (int i = 0; i < 5; i++) Curve("#A5D078", 3, F("M{0},236 C{1},206 {2},192 {3},186", 380 + i * 40, 392 + i * 34, 410 + i * 26, 436 + i * 16));
            Path("#D9574F", "M52,238 L52,140 L78,96 L128,74 L178,96 L204,140 L204,238 Z"); Path("#FFFFFF", "M44,146 L74,92 L128,68 L182,92 L212,146 L203,150 L176,99 L128,78 L80,99 L53,150 Z"); Box("#FFFFFF", 96, 170, 64, 68, 2); Box("#C2473F", 101, 175, 54, 63, 1); Line("#FFFFFF", 4, 102, 176, 154, 237); Line("#FFFFFF", 4, 154, 176, 102, 237); Box("#FFFFFF", 113, 112, 30, 30, 15); Box("#8A3A33", 117, 116, 22, 26, 11);
            for (int x = 0; x < 9; x++) { Box("#C79B6E", 232 + x * 84, 196, 11, 48, 3); } Box("#D8AE82", 226, 204, 720, 8, 3); Box("#D8AE82", 226, 222, 720, 8, 3); Ground("#9FD171"); Path("#8A6244", "M92,300 C86,276 150,268 200,270 C250,260 350,262 384,276 C442,280 452,306 408,318 C366,334 176,334 134,322 C104,318 94,310 92,300 Z"); Path("#A67A57", "M118,298 C116,282 166,276 206,278 C254,270 340,272 370,284 C414,290 418,304 388,310 C340,322 190,322 150,312 C130,310 120,306 118,298 Z"); Oval("#BC916D", 178, 290, 26, 4.5); Oval("#BC916D", 340, 304, 30, 4.5);
            foreach (int x in new int[] { 456, 500 }) { double y = x == 456 ? 226 : 206; Line("#6DAA4B", 5, x, y, x, 306); Oval("#7DBB59", x - 13, 270, 13, 6); Oval("#7DBB59", x + 13, 258, 13, 6); for (int i = 0; i < 12; i++) { double a = i * U.Tau / 12; Oval("#FFC93F", x + 17 * Math.Cos(a), y + 17 * Math.Sin(a), 6.5, 6.5); } Oval("#8A5A33", x, y, 13, 13); } Grass("#7FB956", 40, 322, 1.2); Grass("#7FB956", 520, 332, 1.1); Oval("#8A6244", 62, 296, 9, 4); Oval("#8A6244", 470, 332, 12, 4);
        }
    }

    /// <summary>A home as a picture, with a little weather in front of it.</summary>
    sealed class HomeView : FrameworkElement
    {
        readonly DrawingVisual back = new DrawingVisual(), air = new DrawingVisual(); Species s; double t; Air kind; public bool Still, Middle;                 // Middle: keep the pet's place in the centre of a narrow view
        public double AirTo = Homes.W;                                // how far to the right it snows: no need to do it behind a panel
        public HomeView() { AddVisualChild(back); AddVisualChild(air); IsHitTestVisible = false; ClipToBounds = true; }
        protected override int VisualChildrenCount { get { return 2; } }
        protected override Visual GetVisualChild(int i) { return i == 0 ? back : air; }
        protected override Size MeasureOverride(Size a) { return new Size(0, 0); }
        /// <summary>Always covers the whole area, whatever its shape, with the floor staying low.</summary>
        protected override Size ArrangeOverride(Size z) { double k = Math.Max(z.Width / Homes.W, z.Height / Homes.H); double left = Middle ? U.Clamp(z.Width / 2 - 262 * k, z.Width - Homes.W * k, 0) : 0; Transform x = new MatrixTransform(k, 0, 0, k, left, z.Height - Homes.H * k); back.Transform = x; air.Transform = x; scale = k; Keep(); Clip = new RectangleGeometry(new Rect(z), 22, 22); return z; }
        double scale = 1;
        /// <summary>The scenery is drawn once and then kept as a picture, sharp at the scaling of this screen.</summary>
        void Keep() { double s = scale * VisualTreeHelper.GetDpi(this).DpiScaleX; BitmapCache c = back.CacheMode as BitmapCache; if (c == null || Math.Abs(c.RenderAtScale - s) > 0.001) back.CacheMode = new BitmapCache(s); }
        protected override void OnDpiChanged(DpiScale a, DpiScale b) { base.OnDpiChanged(a, b); Keep(); }
        public void Set(Species n) { if (s == n) return; s = n; kind = Homes.AirOf(n); using (DrawingContext dc = back.RenderOpen()) Homes.Draw(dc, n); Weather(); }
        public void Step(double dt) { t += dt; if (kind != Air.None && !Still) Weather(); }

        static readonly Geometry leaf = Shapes.Path("M0,-7 C6,-4 7,3 0,8 C-7,3 -6,-4 0,-7 Z"), gum = Shapes.Path("M0,-9 C-5,-3 -4,6 0,10 C4,6 5,-3 0,-9 Z"), star = Shapes.Path("M0,-1 L0.22,-0.22 L1,0 L0.22,0.22 L0,1 L-0.22,0.22 L-1,0 L-0.22,-0.22 Z");
        static readonly Color[] autumn = { Species.Hex("#D9752F"), Species.Hex("#F2B04C"), Species.Hex("#CB5A38"), Species.Hex("#F6CB78") };
        void Weather()
        {
            using (DrawingContext dc = air.RenderOpen()) for (int i = 0; i < 26; i++)
                {
                    double r = U.Frac(i * 0.6180339), q = U.Frac(i * 0.7548776), x, y;
                    switch (kind)
                    {
                        case Air.Snow: y = U.Frac(q + t * (0.045 + 0.03 * r)) * 360 - 6; x = U.Frac(r + 0.012 * Math.Sin(t * 0.7 + i)) * Homes.W; if (x > AirTo) break; dc.DrawEllipse(Ink.Solid(Color.FromArgb(235, 255, 255, 255)), null, new Point(x, y), 1.8 + 2.4 * q, 1.8 + 2.4 * q); break;
                        case Air.Leaves: case Air.Petals: case Air.Gum:
                            if (i > (kind == Air.Gum ? 8 : 13)) break; y = U.Frac(q + t * (0.04 + 0.03 * r)) * 390 - 20; x = U.Frac(r + t * 0.008) * Homes.W + 16 * Math.Sin(t * 0.9 + i * 2); if (x > AirTo) break; dc.PushTransform(new TranslateTransform(x, y)); dc.PushTransform(new RotateTransform(40 * Math.Sin(t * 1.1 + i) + i * 40)); dc.PushTransform(new ScaleTransform(0.9, 0.9 * (0.45 + 0.55 * Math.Abs(Math.Sin(t * 0.9 + i)))));
                            dc.DrawGeometry(Ink.Solid(kind == Air.Leaves ? autumn[i % 4] : kind == Air.Petals ? Species.Hex(i % 2 == 0 ? "#FFB3C6" : "#FFFFFF") : Species.Hex(i % 2 == 0 ? "#8CC79A" : "#A9D9A0")), null, kind == Air.Gum ? gum : leaf); dc.Pop(); dc.Pop(); dc.Pop(); break;
                        case Air.Stars: { x = r * Homes.W; if (x > AirTo) break; y = q * 138 + 6; double b = 0.45 + 0.55 * Math.Sin(t * (0.8 + r) + i * 2), z = 2 + 3.4 * r; if ((x - 424) * (x - 424) + (y - 86) * (y - 86) < 3600) break; dc.PushTransform(new MatrixTransform(z, 0, 0, z, x, y)); dc.DrawGeometry(Ink.Solid(Ink.A(Species.Hex("#FFF4C8"), 0.35 + 0.65 * Math.Max(0, b))), null, star); dc.Pop(); break; }
                        case Air.Dust: if (i > 15) break; x = U.Frac(r + t * 0.004) * Homes.W; if (x > AirTo) break; y = 30 + 200 * U.Frac(q - t * 0.012); dc.DrawEllipse(Ink.Solid(Ink.A(Colors.White, 0.35 + 0.35 * Math.Sin(t * 0.8 + i * 1.7))), null, new Point(x, y), 1.4 + 1.6 * r, 1.4 + 1.6 * r); break;
                    }
                }
        }
    }
}
