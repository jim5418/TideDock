using System;
using System.Windows;
using System.Windows.Media;

namespace TideDock
{
    // The gallery and the live shelf share these six resolution-independent prints.
    internal sealed class ThemeScenery : FrameworkElement
    {
        const double WidthUnits = 560, HeightUnits = 168;
        static readonly Landscape[] prints = new Landscape[6];
        int theme;

        public ThemeScenery()
        {
            IsHitTestVisible = false;
            ClipToBounds = true;
        }

        public int Theme
        {
            get { return theme; }
            set
            {
                int index = value >= 0 && value < prints.Length ? value : 0;
                if (index == theme) return;
                theme = index;
                InvalidateVisual();
            }
        }

        Landscape Print { get { return prints[theme] ?? (prints[theme] = new Landscape(theme)); } }
        internal Color SkyColor { get { return Print.SkyColor; } }

        protected override void OnRender(DrawingContext dc)
        {
            if (RenderSize.Width <= 0 || RenderSize.Height <= 0) return;
            double sx = RenderSize.Width / WidthUnits, sy = RenderSize.Height / HeightUnits;
            dc.PushTransform(new ScaleTransform(sx, sy));
            Print.Draw(dc, sy / sx);
            dc.Pop();
        }

        // Coordinates leave the top 20 units for the menu and the lower centre for the Dock.
        sealed class Landscape
        {
            DrawingContext dc;
            readonly System.Collections.Generic.List<DrawingGroup> layers = new System.Collections.Generic.List<DrawingGroup>();
            readonly System.Collections.Generic.List<double> anchors = new System.Collections.Generic.List<double>();
            readonly Random random = new Random(1703);

            public Landscape(int index)
            {
                StartLayer(-1);
                Paint(index);
                dc.Close();
                foreach (var layer in layers) layer.Freeze();
                dc = null;
            }

            // The horizon fills the preview. Give small landmarks their own
            // layers so the sun stays round even in a very wide settings pane.
            void StartLayer(double x)
            {
                if (dc != null) dc.Close();
                var group = new DrawingGroup();
                layers.Add(group);
                anchors.Add(x);
                dc = group.Open();
            }

            public void Draw(DrawingContext target, double correction)
            {
                for (int i = 0; i < layers.Count; i++)
                {
                    if (anchors[i] >= 0) target.PushTransform(new ScaleTransform(correction, 1, anchors[i], 0));
                    target.DrawDrawing(layers[i]);
                    if (anchors[i] >= 0) target.Pop();
                }
            }

            void Paint(int index)
            {
                switch (index)
                {
                    case 1: Blossom(); break;
                    case 2: Cove(); break;
                    case 3: Fireflies(); break;
                    case 4: Sunset(); break;
                    case 5: Aurora(); break;
                    default: Sailing(); break;
                }
            }

            // Colours are RGB, optionally prefixed with an alpha byte.
            static Color Ink(uint rgb)
            {
                return Color.FromArgb(rgb <= 0xffffff ? (byte)255 : (byte)(rgb >> 24),
                    (byte)((rgb >> 16) & 255), (byte)((rgb >> 8) & 255), (byte)(rgb & 255));
            }

            static Brush Solid(uint rgb) { return new SolidColorBrush(Ink(rgb)); }

            static Brush Wash(params uint[] colours)
            {
                var brush = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(0, 1) };
                for (int i = 0; i < colours.Length; i++)
                    brush.GradientStops.Add(new GradientStop(Ink(colours[i]), (double)i / (colours.Length - 1)));
                return brush;
            }

            public Color SkyColor { get; private set; }
            void Band(double top, double bottom, params uint[] colours)
            {
                if (top == 0) SkyColor = Ink(colours[0]);
                dc.DrawRectangle(Wash(colours), null, new Rect(0, top, WidthUnits, bottom - top));
            }

            void Path(Brush brush, string data) { dc.DrawGeometry(brush, null, Geometry.Parse(data)); }
            void Path(uint colour, string data) { Path(Solid(colour), data); }

            void Dot(uint colour, double x, double y, double r)
            {
                dc.DrawEllipse(Solid(colour), null, new Point(x, y), r, r);
            }

            void Glow(uint colour, double x, double y, double width, double height)
            {
                Color centre = Ink(colour), edge = centre;
                edge.A = 0;
                dc.DrawEllipse(new RadialGradientBrush(centre, edge), null, new Point(x, y), width, height);
            }

            void Place(double x, double y, double k)
            {
                dc.PushTransform(new MatrixTransform(k, 0, 0, k, x, y));
            }

            void Birds(uint colour, double x, double y, double k)
            {
                Place(x, y, k);
                Path(colour, "M0 0 Q5 -1 9 3 Q11 -3 18 -4 Q11 -1 9 5 Q5 1 0 0 Z " +
                    "M24 -9 Q27 -10 30 -8 Q32 -12 37 -12 Q32 -10 30 -6 Q27 -9 24 -9 Z " +
                    "M37 4 Q40 4 42 6 Q44 3 47 3 Q44 4 42 8 Q40 5 37 4 Z");
                dc.Pop();
            }

            // Broken glints widen towards the viewer, with a denser trail below the sun.
            void Shimmer(uint colour, double horizon, double sunX, double spread, int count)
            {
                Brush brush = Solid(colour);
                for (int i = 0; i < count; i++)
                {
                    double t = random.NextDouble();
                    double x = sunX + (random.NextDouble() - .5) * spread * (.5 + t);
                    dc.DrawEllipse(brush, null, new Point(x, horizon + t * (HeightUnits - horizon)),
                        (1 + random.NextDouble() * 8) * (.6 + t), .3 + t * .52);
                }
            }

            void Boat(double x, double y, double k)
            {
                StartLayer(x);
                Place(x, y, k);
                Path(0x608ce8fb, "M-13 3 L14 3 7 6 13 7 2 8 7 9 0 19 -2 12 -8 11 -4 9 -14 8 -5 7 Z");
                Path(0x143679, "M-18 -3 L18 -4 12 1 -12 1 Z M-1 -4 L-1 -51 0 -51 0 -4 Z");
                Path(Wash(0xffffff, 0xd8f6ff), "M-3 -48 Q-7 -25 -19 -6 L-3 -7 Z");
                Path(0xffffff, "M1 -43 Q13 -31 17 -8 L1 -7 Z");
                Path(0xff795d, "M-1 -51 L-10 -48 -1 -47 Z M-16 -3 L17 -4 15 -2 -14 -1 Z");
                dc.Pop();
                StartLayer(-1);
            }

            void Sailing()
            {
                Band(0, 106, 0x154de4, 0x258ffe, 0x8fe8ff);
                Glow(0x70edffff, 420, 76, 190, 99);
                Path(0x48c4f6ff, "M0 42 Q104 48 202 28 Q110 53 0 50 Z M278 50 Q371 35 440 36 Q332 48 278 50 Z");
                Path(Wash(0xffffff, 0xe6f8ff, 0x9edaff),
                    "M230 87 Q255 79 294 78 Q297 69 313 71 Q318 60 332 65 Q340 45 359 50 " +
                    "C364 28 395 21 406 46 Q419 42 424 57 C444 49 457 60 460 70 Q485 66 489 79 L560 89 Z");
                Path(0xfffcf7, "M345 55 Q349 48 360 50 C363 26 398 22 406 46 Q418 42 424 57 " +
                    "Q413 47 399 56 Q396 41 382 44 Q368 42 363 57 Q354 51 345 55 Z");
                Path(0x7fb8e2ff, "M308 80 Q330 72 345 76 Q361 58 378 69 Q406 44 420 72 Q451 61 458 79 Z");
                Path(0xe6ffffff, "M0 71 L0 56 Q14 44 26 60 Q39 55 46 66 L76 72 Z M129 72 Q149 69 166 70 Q177 60 187 69 Q203 64 216 74 Z");
                Birds(0x15459d, 129, 43, .89);
                Path(0x5f9de1, "M0 74 L26 80 52 89 94 93 129 101 198 95 250 101 346 89 400 92 506 80 560 93 V106 H0 Z");
                Path(0x2870bd, "M0 86 Q32 85 63 99 L91 104 H0 Z M312 105 Q374 94 391 98 L416 94 480 104 Z");
                Band(103, 168, 0x31d8f5, 0x128eef, 0x1447c1);
                Path(0x66a6fff4, "M0 134 Q69 124 192 130 Q83 127 36 147 L0 150 Z M357 117 Q439 107 560 115 V139 Q507 113 357 117 Z");
                Shimmer(0x80deffff, 103, 270, 930, 73);
                Shimmer(0xb0ffffff, 103, 379, 67, 27);
                Boat(93, 118, 1.02);
                Boat(328, 108, .4);
                Path(0x1c5a98, "M415 107 Q440 104 462 96 L480 94 Q514 76 560 76 V112 Z");
                Path(0x25b9a7, "M432 105 Q448 98 464 94 L478 93 Q512 74 560 74 V86 L519 88 481 99 Z");
                Path(0xfdfafa, "M467 95 L469 78 H475 L477 95 Z M468 76 L469 72 475 72 476 76 Z");
                Path(0xf34f4a, "M466 73 L472 68 478 73 Z M466 76 H478 V79 H466 Z M468 84 H476 V89 H468 Z");
                Path(0x103779, "M455 168 L466 155 493 152 508 137 524 139 544 119 560 116 V168 Z");
                Path(0x176fa0, "M457 165 L472 149 493 148 516 129 536 128 554 115 560 115 V145 L526 144 503 157 Z");
                Path(0x39d3af, "M471 150 Q473 140 488 143 Q496 130 510 133 Q515 120 531 125 Q539 107 560 108 V122 L510 139 Z");
            }

            void Blossom()
            {
                Band(0, 112, 0x9765c8, 0xee95b5, 0xffc4ae, 0xffebcc);
                Glow(0xffffd599, 318, 72, 155, 104);
                StartLayer(318);
                Dot(0xfff9df, 318, 74, 26);
                StartLayer(-1);
                Path(0x84fff4d9, "M50 72 Q135 67 246 73 L185 76 Z M248 81 L333 79 353 81 321 83 Z M412 55 Q498 48 560 47 V52 Z");
                Path(Wash(0x9575aa, 0x72639b), "M195 110 Q309 94 365 47 L382 46 Q447 95 560 101 V113 Z");
                Path(0xc693b8, "M195 110 Q309 94 365 47 L382 46 355 64 360 63 322 90 339 72 305 96 Z");
                Path(0xffeee5, "M321 76 Q348 61 365 47 L382 46 Q398 59 415 68 L390 61 393 66 379 56 373 63 371 58 353 73 360 60 348 67 353 62 Z");
                Path(0xdeccea, "M375 48 L382 46 Q400 61 415 68 L390 61 393 66 379 56 373 63 379 52 366 59 Z");
                Path(0xacffe1d1, "M262 94 L353 86 444 88 393 92 Z M402 76 L497 75 526 80 Z");
                Path(0xa46fa2, "M0 70 Q42 58 81 79 Q113 84 145 96 Q181 75 235 93 L320 112 405 102 467 85 521 90 560 79 V114 H0 Z");
                Path(0x735084, "M0 77 Q56 81 90 100 L124 99 194 111 0 112 Z M344 112 Q450 96 493 99 Q532 88 560 92 V113 Z");
                Band(110, 168, 0xffc2b0, 0xef96b4, 0x996dbc);
                Shimmer(0xc9fff2d8, 110, 317, 76, 41);
                Shimmer(0x64ffe9fb, 110, 280, 920, 58);
                Path(0x584278, "M399 146 Q436 138 459 120 L499 116 Q531 102 560 103 V168 H455 Z");
                Path(0x452e60, "M478 125 L478 91 485 91 486 76 493 76 495 91 502 91 502 125 Z M489 79 V55 H491 V79 Z");
                for (int i = 0; i < 3; i++)
                {
                    Place(490, 78 + 14 * i, .68 + .21 * i);
                    Path(0xe99899, "M-11 0 H11 V10 H-11 Z");
                    Path(0x452e60, "M-21 -1 Q-10 0 0 -11 Q10 0 21 -1 L16 3 H-16 Z M-10 0 H-7 V12 H-10 Z M-1 0 H1 V12 H-1 Z M7 0 H10 V12 H7 Z");
                    dc.Pop();
                }
                Path(0x3d2854, "M0 168 V130 L28 134 58 151 123 168 Z M438 168 L461 142 494 137 522 120 560 117 V168 Z");
                Path(0x573258, "M0 101 Q30 70 33 51 L10 30 37 43 Q61 26 101 15 L82 27 139 22 " +
                    "Q114 30 69 33 Q44 43 40 63 L95 54 115 36 103 54 166 50 82 62 Q28 72 0 131 Z");
                Brush petals = Solid(0xffcee5);
                for (int i = 0; i < 43; i++)
                {
                    double x = random.Next(0, 171), y = 52 - x * .16 + random.Next(-16, 14);
                    if (i % 3 == 0) y += 23;
                    double r = random.Next(5, 14);
                    Dot(0xeb7dad, x, y, r);
                    Dot(i % 2 == 0 ? 0xffb6d5u : 0xff99beu, x - 2, y - 4, r * .86);
                    Dot(0xffd3df, x + 2, y - 6, r * .42);
                }
                for (int i = 0; i < 28; i++)
                {
                    double x = random.Next(5, 266), y = random.Next(41, 162);
                    dc.PushTransform(new RotateTransform(random.Next(-60, 61), x, y));
                    dc.DrawEllipse(petals, null, new Point(x, y), random.Next(2, 5), 1.5);
                    dc.Pop();
                }
            }

            static readonly Geometry Pine = Geometry.Parse(
                "M-1 0 V-9 L-12 -7 -6 -17 -10 -15 -5 -25 -8 -23 -3 -35 -5 -33 0 -48 " +
                "5 -33 3 -35 8 -23 5 -25 10 -15 6 -17 12 -7 1 -9 1 0 Z");

            void Grove(uint colour, double x, double y, double end, double slope, double maxSize)
            {
                Brush trees = Solid(colour);
                while (x < end)
                {
                    double size = maxSize * (.44 + random.NextDouble() * .56);
                    Place(x, y, size);
                    dc.DrawGeometry(trees, null, Pine);
                    dc.Pop();
                    double step = size * (6 + random.NextDouble() * 8);
                    x += step;
                    y += slope * step;
                }
            }

            void Cove()
            {
                Band(0, 108, 0x28b5cb, 0x94e9e1, 0xfff6cf);
                Glow(0xfffaffd4, 134, 59, 107, 77);
                StartLayer(134);
                Dot(0xfffff2, 134, 58, 20);
                StartLayer(-1);
                Path(0x94ffffff, "M40 65 L106 62 184 66 113 68 Z M196 51 Q286 45 312 47 L358 50 Z M359 69 L489 64 543 66 Z");
                Birds(0x167f93, 196, 45, .82);
                Path(0x68c5c0, "M0 71 L50 59 106 76 147 73 204 85 253 80 294 88 329 65 354 63 381 51 414 63 443 54 560 78 V103 H0 Z");
                Path(0x339d9d, "M0 71 Q57 64 137 91 L220 98 314 96 359 89 394 72 415 77 472 61 560 73 V103 H0 Z");
                Band(94, 168, 0x50dbca, 0x0fbdba, 0x087d99);
                Path(0x83efe2, "M255 100 C435 98 433 118 376 128 Q324 140 240 168 H560 V98 Z");
                Path(0xe5fff1, "M331 102 Q535 103 400 131 Q324 144 308 168 H560 V101 Z");
                Path(Wash(0xffedb6, 0xffd3a2), "M370 104 Q520 111 407 133 Q348 145 333 168 H560 V102 Z");
                Path(0x58b59a, "M304 99 Q362 94 394 83 L414 84 445 76 466 83 511 62 560 60 V118 Q511 121 439 109 Z");
                Path(0x147a79, "M366 99 L403 92 428 93 457 83 486 86 514 74 560 64 V112 L482 109 469 103 Z");
                Grove(0x147a79, 418, 98, 485, -.17, .42);
                Grove(0x147a79, 482, 92, 560, -.29, .63);
                Path(0x0e616b, "M0 60 Q56 74 100 100 L173 109 134 113 0 117 Z");
                Grove(0x0e616b, 0, 66, 114, .45, .59);
                Shimmer(0x98f7ffd5, 95, 151, 79, 34);
                Shimmer(0x60d6fff8, 111, 235, 328, 32);
                Path(0x67fff0, "M0 134 Q118 120 163 142 Q96 134 56 159 L0 158 Z");
                Path(0x194b5b, "M0 83 L54 108 75 130 99 130 123 148 72 154 40 168 H0 Z");
                Path(0x2b8582, "M0 82 L44 91 75 128 99 129 123 148 88 139 85 133 54 134 Z");
                Grove(0x0f555b, 0, 100, 89, .52, 1.3);
                Grove(0x083a49, -5, 130, 73, .39, 1.89);
                Path(0x073749, "M0 114 L48 145 57 168 H0 Z M402 168 Q483 160 517 129 L560 117 V168 Z");
                Grove(0x073749, 448, 168, 560, -.38, 1.54);
            }

            void Stars(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    double x = random.Next(0, 560), y = random.Next(0, 96);
                    if (i % 11 != 0) Dot(0xbddeeaff, x, y, random.NextDouble() * .66 + .29);
                    else
                    {
                        Glow(0x86cefaff, x, y, 6, 6);
                        Place(x, y, random.NextDouble() * .45 + .55);
                        Path(0xfffffa, "M0 -4 Q0 0 3 0 Q0 0 0 4 Q0 0 -3 0 Q0 0 0 -4 Z");
                        dc.Pop();
                    }
                }
            }

            void Fireflies()
            {
                Band(0, 122, 0x131653, 0x3e3f99, 0x8c72da, 0xf5a4be);
                Glow(0x68caaaed, 164, 98, 222, 84);
                Stars(97);
                Glow(0x9aa5eeff, 446, 52, 51, 48);
                StartLayer(446);
                Path(Wash(0xfffcda, 0xfffdaa), "M447 32 C435 46 449 68 466 54 C460 78 424 72 427 49 Q429 35 447 32 Z");
                StartLayer(-1);
                Path(0xa4dddfff, "M327 29 L258 54 256 52 Z M163 52 L121 69 120 67 Z");
                Path(0x396759b3, "M263 91 Q322 75 359 83 Q413 68 523 78 L423 87 Z M12 65 Q76 52 157 68 Z");
                Path(0x594ca7, "M0 88 L65 68 90 76 121 69 184 96 242 81 306 101 373 82 391 85 446 75 483 88 524 65 560 82 V133 H0 Z");
                Path(0x363582, "M0 88 Q71 79 142 107 Q196 83 258 101 L305 110 391 95 427 100 502 79 560 84 V132 H0 Z");
                Band(112, 168, 0x8a7be6, 0x3d4cb1, 0x151b60);
                Shimmer(0x80b6defe, 112, 426, 54, 29);
                Path(0x242568, "M0 77 Q41 91 86 111 L204 119 H0 Z M322 117 L385 111 491 97 560 78 V115 Z");
                Grove(0x242568, 0, 88, 95, .3, .91);
                Grove(0x242568, 416, 110, 562, -.16, .62);
                Glow(0x88ffbe74, 100, 106, 33, 31);
                Path(0x151643, "M0 99 L67 108 118 109 155 124 231 132 134 139 195 168 H0 Z " +
                    "M379 168 Q442 135 488 129 L520 115 560 106 V168 Z");
                Path(0x18194c, "M78 98 L94 83 112 83 125 98 120 97 V117 H81 V98 Z M108 85 V77 H113 V88 Z");
                Path(0x793d74, "M81 98 L94 86 106 98 V112 H81 Z");
                Path(0xffc56d, "M87 99 H93 V107 H87 Z M95 99 H101 V107 H95 Z M110 99 H116 V105 H110 Z");
                Glow(0x78ffbf67, 94, 102, 16, 16);
                Grove(0x151643, 4, 116, 72, .14, 1.26);
                Grove(0x151643, 469, 143, 562, -.34, 1.22);
                Path(0x0b1039, "M0 139 Q62 132 155 168 H0 Z M390 168 Q495 139 560 146 V168 Z");
                for (int i = 0; i < 32; i++)
                {
                    double x = random.Next(2, 155);
                    if (i % 2 == 0) x = 560 - x;
                    double y = random.Next(109, 168), radius = .54 + random.NextDouble() * 1.7;
                    Glow(0x87d8ff4d, x, y, radius * 6, radius * 6);
                    Dot(0xf3ff95, x, y, radius);
                }
            }

            void Sunset()
            {
                Band(0, 109, 0x993f77, 0xeb6469, 0xff9e56, 0xffdc85);
                Glow(0xffffb83f, 429, 87, 140, 118);
                StartLayer(429);
                Dot(0xfff8c2, 429, 84, 29);
                StartLayer(-1);
                Path(0x65ffac56, "M308 79 L411 76 444 79 413 80 Z M422 90 L492 85 560 88 560 90 Z");
                Path(0x5effcb7d, "M0 42 Q79 39 144 54 L0 47 Z M198 59 L243 55 310 59 Z M303 44 L405 41 388 44 Z M454 52 L560 34 V43 Z");
                Birds(0x7a2545, 330, 51, .89);
                Birds(0x7a2545, 276, 67, .43);
                Path(0xce5264, "M0 61 L49 69 94 66 183 96 243 92 318 107 428 111 503 92 560 77 V112 H0 Z");
                Path(0xa14166, "M0 65 Q43 61 106 89 Q222 92 267 107 H0 Z M451 108 Q481 87 511 92 L560 80 V108 Z");
                Band(105, 168, 0xffb65e, 0xfb7d4d, 0xc33b61, 0x682757);
                Glow(0xfaffae44, 432, 137, 88, 60);
                Shimmer(0xffee8b, 105, 429, 49, 56);
                Shimmer(0x60fff093, 106, 282, 798, 55);
                Path(0x772956, "M0 103 Q84 92 123 105 Q161 99 206 115 L278 120 0 117 Z M471 119 Q506 103 523 106 L560 95 V116 Z");
                Path(0x4d1d49, "M0 96 Q40 90 72 119 L152 138 185 168 H0 Z M436 168 Q457 148 502 153 L526 141 560 136 V168 Z");
                Path(0x321635, "M0 124 L44 120 Q95 119 154 150 L218 168 H0 Z M455 168 Q518 143 560 154 V168 Z");
                for (int i = 0; i < 2; i++)
                {
                    Place(i == 0 ? 38 : 91, i == 0 ? 127 : 139, i == 0 ? 1 : .7);
                    Path(0x321635, "M-5 4 Q-2 -45 29 -76 L32 -74 Q5 -42 4 4 Z " +
                        "M30 -73 Q-10 -66 -12 -44 Q-13 -77 26 -78 Q-6 -89 -24 -70 Q-14 -100 26 -83 " +
                        "Q1 -107 -13 -100 Q8 -116 31 -85 Q43 -112 72 -104 Q49 -100 34 -81 " +
                        "Q71 -98 91 -69 Q65 -85 37 -76 Q72 -76 74 -44 Q60 -68 34 -72 Q51 -51 34 -34 Q43 -60 30 -73 Z");
                    dc.Pop();
                }
            }

            void Aurora()
            {
                Band(0, 121, 0x020a21, 0x09244a, 0x155180, 0x6dc8da);
                Stars(128);
                Glow(0x6f09fdb2, 165, 54, 188, 86);
                Glow(0x5523c5fb, 404, 69, 156, 78);
                Path(Wash(0x014ffff8, 0x4037edcb, 0xd85effbc),
                    "M30 0 H403 C316 8 307 43 234 49 C157 56 177 99 89 86 Q164 83 133 63 Q104 43 30 0 Z");
                Path(Wash(0x010bf5e2, 0x5a06ffb8, 0x9c8affdd),
                    "M166 0 H498 Q367 19 354 53 C322 111 237 53 135 82 C229 37 295 88 300 46 Q301 21 166 0 Z");
                Path(Wash(0x010bd9f5, 0x5a0cdde6, 0xb979fdcf),
                    "M360 0 H560 V67 Q471 25 402 77 Q378 96 313 87 C452 74 394 40 360 0 Z");
                Path(0x8d95ffde, "M89 86 C177 99 157 56 234 49 Q296 42 318 31 Q295 46 234 51 C159 58 179 102 89 86 Z");
                Path(0x47208aaf, "M0 53 Q52 94 149 83 Q68 112 0 75 Z");
                Path(0x346997, "M0 108 L74 82 124 94 171 75 199 88 220 76 255 96 298 81 318 85 388 62 427 85 509 72 560 104 V119 H0 Z");
                Path(0xb9d5f4, "M147 84 L171 75 199 88 173 81 166 84 169 79 Z M322 85 L388 62 411 76 391 70 389 76 381 69 368 77 369 73 Z");
                Path(Wash(0x2f5c93, 0x0b2451), "M0 53 L24 73 44 70 94 45 157 97 199 114 H0 Z M305 116 L383 90 408 92 456 52 484 75 514 64 560 87 V120 Z");
                Path(0x72a3dc, "M0 53 L24 73 44 70 94 45 49 87 75 76 38 101 0 86 Z M305 116 L383 90 408 92 456 52 426 97 450 84 438 103 Z");
                Path(0xd6f5ff, "M40 73 L94 45 128 73 105 63 110 72 94 57 74 73 80 62 62 72 68 64 Z " +
                    "M405 94 L456 52 484 75 514 64 551 83 512 72 494 80 495 75 481 79 461 65 470 79 453 66 446 75 449 65 Z");
                Path(0x0b1b39, "M0 73 L38 96 88 86 152 110 216 113 H0 Z M341 114 L453 103 500 84 524 96 560 83 V117 Z");
                Band(111, 168, 0x487fb1, 0x164974, 0x091834);
                Glow(0x965cfccf, 141, 131, 59, 41);
                Glow(0x762daef8, 446, 129, 58, 38);
                Path(0x70346890, "M347 112 L457 151 481 136 518 141 560 117 V112 Z M0 111 L66 127 94 155 164 111 Z");
                Shimmer(0x75a0fdeb, 112, 144, 88, 27);
                Shimmer(0x6092d7f9, 112, 454, 129, 30);
                Path(0x051432, "M0 101 L34 110 68 119 94 124 46 129 73 138 0 142 Z M428 168 L482 143 503 144 533 132 560 131 V168 Z");
                Grove(0x051432, 507, 151, 560, -.27, 1.12);
                Path(0xa6cbea, "M438 164 L482 143 503 144 527 135 502 149 485 147 Z M0 117 L46 113 91 124 46 119 Z");
            }
        }
    }
}
