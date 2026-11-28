using System.Drawing.Drawing2D;

namespace FlappyBird
{
    /// <summary>
    /// Arka plan manzarası: gökyüzü, yıldızlar, güneş/ay, bulutlar, uzak tepeler, şehir ve çalılar.
    /// Katmanlar farklı hızlarda kayar (paralaks): uzaktakiler yavaş, yakındakiler hızlı → derinlik hissi.
    /// Skor arttıkça gündüz → gün batımı → gece → şafak döngüsüyle renkler yumuşakça değişir.
    /// </summary>
    public class Scenery
    {
        /// <summary>Bir zaman dilimindeki (gündüz, gece...) manzara renkleri.</summary>
        private readonly record struct SkyTheme(
            Color SkyTop, Color SkyBottom, Color FarHill, Color City, Color NearHill, Color Cloud, float Night);

        private static readonly SkyTheme[] Themes =
        {
            // Gündüz
            new(Color.FromArgb(78, 192, 232), Color.FromArgb(200, 240, 248), Color.FromArgb(150, 205, 180),
                Color.FromArgb(170, 214, 220), Color.FromArgb(96, 178, 102), Color.FromArgb(255, 255, 255), 0f),
            // Gün batımı
            new(Color.FromArgb(72, 86, 168), Color.FromArgb(255, 172, 112), Color.FromArgb(170, 120, 140),
                Color.FromArgb(205, 140, 130), Color.FromArgb(118, 140, 88), Color.FromArgb(255, 214, 196), 0.15f),
            // Gece
            new(Color.FromArgb(10, 18, 50), Color.FromArgb(42, 62, 112), Color.FromArgb(36, 56, 80),
                Color.FromArgb(48, 62, 98), Color.FromArgb(28, 64, 58), Color.FromArgb(92, 104, 146), 1f),
            // Şafak
            new(Color.FromArgb(112, 144, 212), Color.FromArgb(255, 204, 176), Color.FromArgb(155, 172, 175),
                Color.FromArgb(192, 182, 204), Color.FromArgb(104, 162, 118), Color.FromArgb(255, 236, 230), 0.3f)
        };

        private sealed class Cloud
        {
            public float X;
            public float Y;
            public float Scale;
            public float Parallax;
        }

        private sealed class Building
        {
            public float X;
            public float Width;
            public float Height;
            public readonly List<RectangleF> Windows = new(); // binanın sol üst köşesine göre
        }

        private readonly Random _random = new(7); // sabit tohum: her açılışta aynı şehir silüeti
        private readonly List<Cloud> _clouds = new();
        private readonly List<Building> _buildings = new();
        private readonly PointF[] _stars;
        private readonly float _width;
        private readonly float _groundTop;
        private readonly float _cityWidth;

        private readonly SolidBrush _brush = new(Color.White); // renk her çizimde değiştirilerek tekrar kullanılır

        private float _farOffset;
        private float _cityOffset;
        private float _nearOffset;
        private float _time;
        private float _targetTheme;

        /// <summary>0 = gündüz, 1 = gün batımı, 2 = gece, 3 = şafak, 4 = tekrar gündüz... (ara değerler geçiş)</summary>
        public float ThemePosition { get; private set; }

        public Scenery(float width, float groundTop)
        {
            _width = width;
            _groundTop = groundTop;

            for (int i = 0; i < 6; i++)
            {
                _clouds.Add(new Cloud
                {
                    X = Range(0, width),
                    Y = Range(30, 210),
                    Scale = Range(0.6f, 1.3f),
                    Parallax = Range(0.12f, 0.3f)
                });
            }

            // Ekrandan biraz geniş bir şehir şeridi üret; kayarken başa sarılarak sonsuz görünür
            float x = 0;
            while (x < width + 80)
            {
                var building = new Building { X = x, Width = Range(22, 44), Height = Range(40, 110) };
                for (float wy = 8; wy < building.Height - 10; wy += 12)
                {
                    for (float wx = 5; wx < building.Width - 7; wx += 9)
                    {
                        if (_random.NextDouble() < 0.55) building.Windows.Add(new RectangleF(wx, wy, 4, 6));
                    }
                }
                _buildings.Add(building);
                x += building.Width + Range(2, 6);
            }
            _cityWidth = x;

            _stars = new PointF[60];
            for (int i = 0; i < _stars.Length; i++)
            {
                _stars[i] = new PointF(Range(0, width), Range(0, groundTop * 0.6f));
            }
        }

        /// <summary>Hedef zaman dilimini ayarlar; renkler birkaç saniyede yumuşakça geçer.</summary>
        public void SetTheme(int index) => _targetTheme = Math.Max(_targetTheme, index);

        public void ResetTheme()
        {
            _targetTheme = 0;
            ThemePosition = 0;
        }

        /// <param name="scrollSpeed">Oyunun o anki kayma hızı (piksel/saniye). 0 ise sadece bulutlar süzülür.</param>
        public void Update(float dt, float scrollSpeed)
        {
            _time += dt;
            _farOffset += scrollSpeed * 0.10f * dt;
            _cityOffset += scrollSpeed * 0.20f * dt;
            _nearOffset += scrollSpeed * 0.45f * dt;

            foreach (Cloud cloud in _clouds)
            {
                cloud.X -= (8f + scrollSpeed * cloud.Parallax) * dt; // rüzgâr + paralaks
                if (cloud.X < -110 * cloud.Scale)
                {
                    cloud.X = _width + Range(20, 120);
                    cloud.Y = Range(30, 210);
                }
            }

            if (ThemePosition < _targetTheme)
            {
                ThemePosition = Math.Min(_targetTheme, ThemePosition + dt * 0.4f); // geçiş yaklaşık 2,5 sn
            }
        }

        public void Draw(Graphics g)
        {
            SkyTheme theme = CurrentTheme();

            using (var sky = new LinearGradientBrush(new RectangleF(0, -1, _width, _groundTop + 2),
                       theme.SkyTop, theme.SkyBottom, LinearGradientMode.Vertical))
            {
                g.FillRectangle(sky, 0, 0, _width, _groundTop);
            }

            DrawStars(g, theme.Night);
            DrawSunAndMoon(g, theme.Night);

            foreach (Cloud cloud in _clouds)
            {
                DrawCloud(g, cloud, theme.Cloud);
            }

            FillHills(g, theme.FarHill, _farOffset, _groundTop - 92, 24, 0.010f, 9, 0.027f);
            DrawCity(g, theme);
            FillHills(g, theme.NearHill, _nearOffset, _groundTop - 26, 12, 0.022f, 6, 0.051f);
        }

        // ---------- Katmanlar ----------

        private void DrawStars(Graphics g, float night)
        {
            if (night < 0.02f) return;

            for (int i = 0; i < _stars.Length; i++)
            {
                float twinkle = 0.6f + 0.4f * MathF.Sin(_time * 3f + i * 1.7f); // yıldızlar göz kırpar
                int alpha = (int)(255 * night * twinkle);
                float size = i % 3 == 0 ? 2.4f : 1.5f;
                _brush.Color = Color.FromArgb(Math.Clamp(alpha, 0, 255), 255, 255, 240);
                g.FillEllipse(_brush, _stars[i].X, _stars[i].Y, size, size);
            }
        }

        private void DrawSunAndMoon(Graphics g, float night)
        {
            const float cx = 318;
            const float cy = 92;

            float sun = 1f - night;
            if (sun > 0.02f)
            {
                // Parıltı halkaları + güneş diski
                DrawCircle(g, cx, cy, 58, Color.FromArgb((int)(28 * sun), 255, 245, 190));
                DrawCircle(g, cx, cy, 44, Color.FromArgb((int)(45 * sun), 255, 240, 170));
                DrawCircle(g, cx, cy, 27, Color.FromArgb((int)(255 * sun), 255, 228, 110));
            }

            if (night > 0.02f)
            {
                DrawCircle(g, cx, cy, 40, Color.FromArgb((int)(30 * night), 220, 230, 255));
                DrawCircle(g, cx, cy, 22, Color.FromArgb((int)(255 * night), 238, 238, 222));
                DrawCircle(g, cx - 7, cy - 5, 5, Color.FromArgb((int)(120 * night), 205, 205, 190)); // kraterler
                DrawCircle(g, cx + 6, cy + 6, 4, Color.FromArgb((int)(120 * night), 205, 205, 190));
                DrawCircle(g, cx + 8, cy - 8, 2.5f, Color.FromArgb((int)(120 * night), 205, 205, 190));
            }
        }

        private void DrawCloud(Graphics g, Cloud c, Color color)
        {
            float s = c.Scale;

            // Önce hafif gölge, sonra bulutun kendisi
            _brush.Color = Color.FromArgb(35, 40, 60, 90);
            FillCloudShape(g, c.X, c.Y + 4 * s, s);
            _brush.Color = Color.FromArgb(235, color);
            FillCloudShape(g, c.X, c.Y, s);
        }

        private void FillCloudShape(Graphics g, float x, float y, float s)
        {
            g.FillEllipse(_brush, x, y + 10 * s, 50 * s, 26 * s);
            g.FillEllipse(_brush, x + 20 * s, y, 44 * s, 36 * s);
            g.FillEllipse(_brush, x + 48 * s, y + 8 * s, 46 * s, 28 * s);
            g.FillEllipse(_brush, x + 10 * s, y + 18 * s, 76 * s, 20 * s);
        }

        /// <summary>İki sinüs dalgasının toplamıyla doğal görünen tepe silüeti çizer.</summary>
        private void FillHills(Graphics g, Color color, float offset, float baseY,
                               float amp1, float freq1, float amp2, float freq2)
        {
            const float step = 8;
            int count = (int)(_width / step) + 2;
            var points = new PointF[count + 2];

            for (int i = 0; i < count; i++)
            {
                float x = i * step;
                float wx = x + offset;
                float y = baseY - amp1 * (0.5f + 0.5f * MathF.Sin(wx * freq1)) - amp2 * MathF.Sin(wx * freq2 + 1.3f);
                points[i] = new PointF(x, y);
            }
            points[count] = new PointF((count - 1) * step, _groundTop + 1);
            points[count + 1] = new PointF(0, _groundTop + 1);

            _brush.Color = color;
            g.FillPolygon(_brush, points);
        }

        private void DrawCity(Graphics g, SkyTheme theme)
        {
            float baseY = _groundTop - 18;
            float shift = _cityOffset % _cityWidth;

            foreach (Building b in _buildings)
            {
                // Her bina iki kez denenir: biri normal konumda, biri bir şerit sağda (sonsuz kayma)
                for (int copy = 0; copy < 2; copy++)
                {
                    float x = b.X - shift + copy * _cityWidth;
                    if (x > _width || x + b.Width < 0) continue;

                    float top = baseY - b.Height;
                    _brush.Color = theme.City;
                    g.FillRectangle(_brush, x, top, b.Width, b.Height);

                    // Geceleri pencereler yanar
                    if (theme.Night > 0.05f)
                    {
                        _brush.Color = Color.FromArgb((int)(210 * theme.Night), 255, 225, 130);
                        foreach (RectangleF w in b.Windows)
                        {
                            g.FillRectangle(_brush, x + w.X, top + w.Y, w.Width, w.Height);
                        }
                    }
                }
            }
        }

        // ---------- Yardımcılar ----------

        private SkyTheme CurrentTheme()
        {
            int index = (int)MathF.Floor(ThemePosition);
            float f = ThemePosition - index;
            SkyTheme a = Themes[index % Themes.Length];
            SkyTheme b = Themes[(index + 1) % Themes.Length];

            return new SkyTheme(
                Lerp(a.SkyTop, b.SkyTop, f), Lerp(a.SkyBottom, b.SkyBottom, f), Lerp(a.FarHill, b.FarHill, f),
                Lerp(a.City, b.City, f), Lerp(a.NearHill, b.NearHill, f), Lerp(a.Cloud, b.Cloud, f),
                a.Night + (b.Night - a.Night) * f);
        }

        private static Color Lerp(Color a, Color b, float t)
        {
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        private void DrawCircle(Graphics g, float cx, float cy, float radius, Color color)
        {
            if (color.A <= 0) return;
            _brush.Color = color;
            g.FillEllipse(_brush, cx - radius, cy - radius, radius * 2, radius * 2);
        }

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
