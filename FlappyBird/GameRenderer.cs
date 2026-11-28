using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace FlappyBird
{
    /// <summary>
    /// Oyunu ekrana çizer: manzara, borular, zemin, parçacıklar, kuş ve tüm arayüz ekranları
    /// (hazır, skor, seviye yazısı, duraklatma, oyun sonu paneli ve madalya).
    /// Oyun mantığını değiştirmez, sadece FlappyGame'in durumunu okur.
    /// </summary>
    public sealed class GameRenderer : IDisposable
    {
        private const float W = FlappyGame.Width;
        private static float GroundTop => FlappyGame.PlayAreaHeight;

        private static readonly Color TextDark = Color.FromArgb(88, 58, 26);
        private static readonly Color OutlineDark = Color.FromArgb(58, 36, 14);
        private static readonly Color LabelOrange = Color.FromArgb(214, 110, 56);

        private readonly FontFamily _titleFamily;  // kalın başlık yazı tipi (Segoe UI Black)
        private readonly FontStyle _titleStyle;
        private readonly FontFamily _textFamily;   // normal metin yazı tipi (Segoe UI)
        private readonly FontStyle _textStyle;

        // GraphicsUnit.Pixel: yazı boyutları oyun alanının piksel biriminde; ekran ölçeğinden (DPI) etkilenmez
        private readonly Font _keyFont;
        private readonly Font _smallFont;
        private readonly Font _tinyFont;
        private readonly Font _labelFont;

        private readonly SolidBrush _brush = new(Color.White); // rengi değiştirilerek tekrar kullanılır
        private readonly Pen _pen = new(Color.Black, 2) { LineJoin = LineJoin.Round };
        private readonly LinearGradientBrush _dirtBrush;
        private readonly StringFormat _center = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
        private readonly Random _random = new();

        public GameRenderer()
        {
            (_titleFamily, _titleStyle) = LoadFamily("Segoe UI Black", "Arial Black", "Segoe UI");
            (_textFamily, _textStyle) = LoadFamily("Segoe UI", "Arial");

            _keyFont = new Font(_textFamily, 17, _textStyle, GraphicsUnit.Pixel);
            _smallFont = new Font(_textFamily, 15, _textStyle, GraphicsUnit.Pixel);
            _tinyFont = new Font(_textFamily, 12.5f, _textStyle, GraphicsUnit.Pixel);
            _labelFont = new Font(_textFamily, 13, _textStyle, GraphicsUnit.Pixel);

            _dirtBrush = new LinearGradientBrush(new RectangleF(0, GroundTop - 1, W, FlappyGame.GroundHeight + 2),
                Color.FromArgb(226, 216, 152), Color.FromArgb(194, 170, 102), LinearGradientMode.Vertical);
        }

        public void Draw(Graphics g, FlappyGame game)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            // ---- Oyun dünyası (sarsıntı efekti sadece buna uygulanır) ----
            GraphicsState world = g.Save();
            if (game.ShakeAmount > 0.1f)
            {
                // Hafif büyüt ki sarsılırken kenarlarda boşluk görünmesin, sonra rastgele kaydır
                float zoom = 1f + game.ShakeAmount / 180f;
                g.TranslateTransform(W / 2, FlappyGame.Height / 2);
                g.ScaleTransform(zoom, zoom);
                g.TranslateTransform(-W / 2 + Range(-game.ShakeAmount, game.ShakeAmount),
                                     -FlappyGame.Height / 2 + Range(-game.ShakeAmount, game.ShakeAmount));
            }

            game.Scenery.Draw(g);
            foreach (PipePair pipe in game.Pipes)
            {
                pipe.Draw(g);
            }
            DrawGround(g, game.GroundOffset);
            game.Particles.Draw(g);
            game.Bird.Draw(g);

            g.Restore(world);

            // ---- Arayüz katmanı ----
            switch (game.State)
            {
                case GameState.Ready:
                    DrawReadyScreen(g, game);
                    break;

                case GameState.Playing:
                case GameState.Dying:
                    DrawScore(g, game);
                    DrawLevelBanner(g, game);
                    break;

                case GameState.GameOver:
                    DrawGameOverScreen(g, game);
                    break;
            }

            if (game.IsPaused) DrawPauseScreen(g);

            if (game.FlashAlpha > 0)
            {
                _brush.Color = Color.FromArgb((int)(255 * Math.Clamp(game.FlashAlpha, 0f, 1f)), Color.White);
                g.FillRectangle(_brush, 0, 0, W, FlappyGame.Height);
            }
        }

        // ---------- Zemin ----------

        private void DrawGround(Graphics g, float offset)
        {
            float top = GroundTop;
            float pattern = FlappyGame.GroundPatternWidth;

            g.FillRectangle(_dirtBrush, 0, top, W, FlappyGame.GroundHeight);

            // Toprakta çakıl taşları (zeminle birlikte kayar)
            _brush.Color = Color.FromArgb(184, 162, 100);
            for (float x = -offset; x < W + pattern; x += pattern)
            {
                g.FillEllipse(_brush, x + 8, top + 38, 7, 4);
                g.FillEllipse(_brush, x + 30, top + 57, 9, 5);
                g.FillEllipse(_brush, x + 19, top + 70, 5, 3);
            }

            // Çim bandı ve kayan eğik şeritler
            _brush.Color = Color.FromArgb(118, 194, 48);
            g.FillRectangle(_brush, 0, top, W, 18);

            _brush.Color = Color.FromArgb(96, 172, 36);
            float stripe = pattern / 2;
            for (float x = -offset - stripe; x < W + stripe; x += stripe)
            {
                PointF[] p =
                {
                    new(x, top + 3), new(x + 12, top + 3), new(x + 6, top + 16), new(x - 6, top + 16)
                };
                g.FillPolygon(_brush, p);
            }

            _brush.Color = Color.FromArgb(76, 138, 30);
            g.FillRectangle(_brush, 0, top, W, 3);           // üst koyu kenar
            _brush.Color = Color.FromArgb(176, 226, 104);
            g.FillRectangle(_brush, 0, top + 3, W, 2);       // parlak çizgi
            _brush.Color = Color.FromArgb(172, 156, 90);
            g.FillRectangle(_brush, 0, top + 18, W, 4);      // çimin toprağa düşen gölgesi
        }

        // ---------- Oyun sırasında ----------

        private void DrawScore(Graphics g, FlappyGame game)
        {
            float scale = 1f + game.ScorePulse * 0.3f; // skor alınınca bir an büyür
            DrawOutlinedText(g, game.Score.ToString(), _titleFamily, _titleStyle, 64, W / 2, 74,
                Color.White, OutlineDark, 4, scale);
        }

        private void DrawLevelBanner(Graphics g, FlappyGame game)
        {
            if (game.LevelBannerTime <= 0) return;

            float elapsed = FlappyGame.LevelBannerDuration - game.LevelBannerTime;
            float fade = Math.Min(1f, elapsed / 0.15f) * Math.Min(1f, game.LevelBannerTime / 0.4f);
            int alpha = (int)(255 * fade);
            float rise = elapsed * 12;
            float pop = 1f + 0.2f * Math.Max(0f, 1f - elapsed / 0.2f);

            DrawOutlinedText(g, $"SEVİYE {game.Level}", _titleFamily, _titleStyle, 32, W / 2, 152 - rise,
                Color.FromArgb(255, 214, 64), OutlineDark, 3, pop, alpha);
            DrawOutlinedText(g, "Hız arttı!", _textFamily, _textStyle, 18, W / 2, 188 - rise,
                Color.White, OutlineDark, 2.5f, 1f, alpha);
        }

        // ---------- Hazır ekranı ----------

        private void DrawReadyScreen(Graphics g, FlappyGame game)
        {
            float bob = MathF.Sin(game.TotalTime * 2f) * 4f;
            DrawOutlinedText(g, "Flappy Bird", _titleFamily, _titleStyle, 52, W / 2, 116 + bob,
                Color.FromArgb(255, 222, 70), OutlineDark, 4);
            DrawOutlinedText(g, "Hazır ol!", _titleFamily, _titleStyle, 26, W / 2, 176,
                Color.FromArgb(255, 140, 50), OutlineDark, 3);

            // Talimat kartı
            var card = new RectangleF(52, 318, 296, 152);
            FillRoundedRect(g, card, 14, Color.FromArgb(220, 255, 251, 232), Color.FromArgb(170, 125, 85, 40), 2);

            // Nabız gibi atan SPACE tuşu
            float pulse = 1f + 0.06f * MathF.Sin(game.TotalTime * 6f);
            float keyWidth = 124 * pulse;
            var keyShadow = new RectangleF(W / 2 - keyWidth / 2, 337, keyWidth, 34);
            var key = new RectangleF(W / 2 - keyWidth / 2, 333, keyWidth, 34);
            FillRoundedRect(g, keyShadow, 8, Color.FromArgb(150, 120, 90, 50), Color.Empty, 0);
            FillRoundedRect(g, key, 8, Color.White, Color.FromArgb(130, 96, 52), 2);
            DrawCenteredText(g, "SPACE", _keyFont, TextDark, W / 2, 350);

            DrawCenteredText(g, "veya fareyle tıkla  →  zıpla", _smallFont, TextDark, W / 2, 390);
            DrawCenteredText(g, "P: duraklat   •   M: ses   •   R: yeni oyun", _tinyFont,
                Color.FromArgb(130, 100, 70), W / 2, 418);
            DrawCenteredText(g, $"Zorluk: {game.Settings.DisplayName} (1/2/3)   •   Rekor: {game.HighScore}",
                _tinyFont, TextDark, W / 2, 446);
        }

        // ---------- Duraklatma ----------

        private void DrawPauseScreen(Graphics g)
        {
            _brush.Color = Color.FromArgb(130, 0, 0, 0);
            g.FillRectangle(_brush, 0, 0, W, FlappyGame.Height);

            // Duraklatma simgesi: iki dikey çubuk
            FillRoundedRect(g, new RectangleF(W / 2 - 26, 200, 18, 56), 5, Color.White, Color.Empty, 0);
            FillRoundedRect(g, new RectangleF(W / 2 + 8, 200, 18, 56), 5, Color.White, Color.Empty, 0);

            DrawOutlinedText(g, "Duraklatıldı", _titleFamily, _titleStyle, 40, W / 2, 300,
                Color.White, OutlineDark, 3.5f);
            DrawOutlinedText(g, "Devam etmek için P veya Esc", _textFamily, _textStyle, 18, W / 2, 345,
                Color.White, OutlineDark, 2.5f);
        }

        // ---------- Oyun sonu ----------

        private void DrawGameOverScreen(Graphics g, FlappyGame game)
        {
            float t = game.StateTime;

            // Ekranı yavaşça karart
            _brush.Color = Color.FromArgb((int)(Math.Min(1f, t / 0.4f) * 90), 0, 0, 0);
            g.FillRectangle(_brush, 0, 0, W, FlappyGame.Height);

            // Başlık yukarıdan zıplayarak gelir
            float titleT = Math.Clamp(t / 0.45f, 0f, 1f);
            float titleY = 108 - (1 - EaseOutBack(titleT)) * 70;
            DrawOutlinedText(g, "Oyun Bitti", _titleFamily, _titleStyle, 46, W / 2, titleY,
                Color.FromArgb(255, 128, 60), OutlineDark, 4, 1f, (int)(255 * Math.Min(1f, t / 0.15f)));

            // Sonuç paneli aşağıdan kayarak gelir
            float panelT = Math.Clamp((t - 0.2f) / 0.5f, 0f, 1f);
            float panelY = 172 + (1 - EaseOutCubic(panelT)) * 460;
            var panel = new RectangleF(40, panelY, 320, 172);
            FillRoundedRect(g, panel, 16, Color.FromArgb(232, 222, 160), Color.FromArgb(120, 88, 40), 3);
            FillRoundedRect(g, RectangleF.Inflate(panel, -8, -8), 10, Color.FromArgb(243, 235, 186),
                Color.FromArgb(205, 186, 124), 1.5f);

            // Sol: madalya
            float medalX = panel.X + 78;
            DrawCenteredText(g, "MADALYA", _labelFont, LabelOrange, medalX, panel.Y + 30);
            DrawMedal(g, game.Medal, medalX, panel.Y + 94, 36, game.TotalTime);
            DrawCenteredText(g, MedalRules.DisplayName(game.Medal), _tinyFont, TextDark, medalX, panel.Y + 148);

            // Sağ: skor (sayarak artar) ve en iyi skor
            float scoreX = panel.X + 236;
            float countT = Math.Clamp((t - 0.7f) / 0.6f, 0f, 1f);
            int shownScore = (int)MathF.Round(game.Score * countT);

            DrawCenteredText(g, "SKOR", _labelFont, LabelOrange, scoreX, panel.Y + 30);
            DrawOutlinedText(g, shownScore.ToString(), _titleFamily, _titleStyle, 34, scoreX, panel.Y + 63,
                Color.White, OutlineDark, 3);
            DrawCenteredText(g, "EN İYİ", _labelFont, LabelOrange, scoreX, panel.Y + 102);
            DrawOutlinedText(g, game.HighScore.ToString(), _titleFamily, _titleStyle, 34, scoreX, panel.Y + 135,
                Color.White, OutlineDark, 3);

            if (game.IsNewRecord && countT >= 1f)
            {
                float pop = 1f + 0.08f * MathF.Sin(game.TotalTime * 8f);
                var badge = new RectangleF(panel.X + 146, panel.Y + 92, 50 * pop, 22 * pop);
                FillRoundedRect(g, badge, 6, Color.FromArgb(230, 60, 50), Color.FromArgb(150, 30, 25), 1.5f);
                DrawCenteredText(g, "YENİ!", _tinyFont, Color.White, badge.X + badge.Width / 2, badge.Y + badge.Height / 2);
            }

            // Alt bilgiler (panel yerine oturduktan sonra)
            if (game.CanRestart)
            {
                int blink = (int)(175 + 80 * MathF.Sin(game.TotalTime * 5f));
                DrawOutlinedText(g, "Space / tıkla: tekrar oyna", _textFamily, _textStyle, 20, W / 2, panel.Bottom + 34,
                    Color.White, OutlineDark, 2.5f, 1f, blink);
                DrawCenteredText(g, $"1/2/3: zorluk değiştir   •   Zorluk: {game.Settings.DisplayName}",
                    _tinyFont, Color.White, W / 2, panel.Bottom + 64);
            }

            if (game.HighScoreSaveFailed)
            {
                DrawCenteredText(g, "(Rekor dosyaya kaydedilemedi)", _tinyFont, Color.LightPink, W / 2, panel.Bottom + 88);
            }
        }

        private void DrawMedal(Graphics g, Medal medal, float cx, float cy, float r, float time)
        {
            var circle = new RectangleF(cx - r, cy - r, r * 2, r * 2);

            if (medal == Medal.None)
            {
                _brush.Color = Color.FromArgb(218, 207, 152);
                g.FillEllipse(_brush, circle);
                _pen.Width = 2;
                _pen.Color = Color.FromArgb(192, 176, 120);
                g.DrawEllipse(_pen, circle);
                DrawCenteredText(g, "10 puan", _tinyFont, Color.FromArgb(160, 140, 90), cx, cy);
                return;
            }

            (Color light, Color dark) = medal switch
            {
                Medal.Bronze => (Color.FromArgb(238, 176, 116), Color.FromArgb(160, 92, 42)),
                Medal.Silver => (Color.FromArgb(248, 248, 252), Color.FromArgb(150, 156, 168)),
                Medal.Gold => (Color.FromArgb(255, 236, 120), Color.FromArgb(212, 146, 16)),
                _ => (Color.FromArgb(236, 250, 255), Color.FromArgb(132, 170, 210)) // platin
            };

            using (var gradient = new LinearGradientBrush(RectangleF.Inflate(circle, 1, 1), light, dark, 45f))
            {
                g.FillEllipse(gradient, circle);
            }
            _pen.Width = 3;
            _pen.Color = dark;
            g.DrawEllipse(_pen, circle);

            float inner = r * 0.72f;
            _pen.Width = 2;
            _pen.Color = Color.FromArgb(150, Color.White);
            g.DrawEllipse(_pen, cx - inner, cy - inner, inner * 2, inner * 2);

            _brush.Color = Color.FromArgb(235, Color.White);
            FillStar(g, cx, cy, inner * 0.8f, inner * 0.34f);

            // Madalyanın kenarında dönen küçük parıltı
            float angle = time * 2.2f;
            float sx = cx + MathF.Cos(angle) * r * 0.78f;
            float sy = cy + MathF.Sin(angle) * r * 0.78f;
            float twinkle = 4 + 2 * MathF.Sin(time * 9f);
            _brush.Color = Color.FromArgb(240, Color.White);
            g.FillEllipse(_brush, sx - twinkle, sy - 1.2f, twinkle * 2, 2.4f);
            g.FillEllipse(_brush, sx - 1.2f, sy - twinkle, 2.4f, twinkle * 2);
        }

        // ---------- Yardımcı çizimler ----------

        /// <summary>
        /// Yazıyı vektör yol (GraphicsPath) olarak çizer: önce gölge, sonra kalın kontur, en son dolgu.
        /// Böylece yazı her arka planda okunur ve büyütülünce bozulmaz.
        /// </summary>
        private void DrawOutlinedText(Graphics g, string text, FontFamily family, FontStyle style, float size,
                                      float cx, float cy, Color fill, Color outline, float outlineWidth,
                                      float scale = 1f, int alpha = 255)
        {
            alpha = Math.Clamp(alpha, 0, 255);
            if (alpha == 0) return;

            using var path = new GraphicsPath();
            path.AddString(text, family, (int)style, size, new PointF(0, 0), StringFormat.GenericTypographic);

            RectangleF bounds = path.GetBounds();
            if (bounds.Width <= 0) return;

            // Yazının merkezini (cx, cy) noktasına getir ve ölçekle
            using (var matrix = new Matrix())
            {
                matrix.Translate(cx - (bounds.X + bounds.Width / 2) * scale, cy - (bounds.Y + bounds.Height / 2) * scale);
                matrix.Scale(scale, scale);
                path.Transform(matrix);
            }

            float shadowOffset = outlineWidth * 0.7f;
            _pen.Width = outlineWidth * 2;

            // Gölge
            using (var down = new Matrix())
            {
                down.Translate(0, shadowOffset);
                path.Transform(down);
            }
            _pen.Color = Color.FromArgb(alpha * 80 / 255, 0, 0, 0);
            g.DrawPath(_pen, path);

            using (var up = new Matrix())
            {
                up.Translate(0, -shadowOffset);
                path.Transform(up);
            }

            // Kontur + dolgu
            _pen.Color = Color.FromArgb(alpha, outline);
            g.DrawPath(_pen, path);
            _brush.Color = Color.FromArgb(alpha, fill);
            g.FillPath(_brush, path);
        }

        private void DrawCenteredText(Graphics g, string text, Font font, Color color, float cx, float cy)
        {
            _brush.Color = color;
            g.DrawString(text, font, _brush, new RectangleF(cx - 200, cy - 20, 400, 40), _center);
        }

        private void FillRoundedRect(Graphics g, RectangleF rect, float radius, Color fill, Color border, float borderWidth)
        {
            using GraphicsPath path = RoundedRect(rect, radius);

            _brush.Color = fill;
            g.FillPath(_brush, path);

            if (borderWidth > 0 && border.A > 0)
            {
                _pen.Width = borderWidth;
                _pen.Color = border;
                g.DrawPath(_pen, path);
            }
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
            var path = new GraphicsPath();
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>5 köşeli yıldız: dış ve iç yarıçaplı 10 noktalı çokgen.</summary>
        private void FillStar(Graphics g, float cx, float cy, float outer, float inner)
        {
            var points = new PointF[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = -MathF.PI / 2 + i * MathF.PI / 5;
                float radius = i % 2 == 0 ? outer : inner;
                points[i] = new PointF(cx + MathF.Cos(angle) * radius, cy + MathF.Sin(angle) * radius);
            }
            g.FillPolygon(_brush, points);
        }

        private static float EaseOutCubic(float t) => 1 - MathF.Pow(1 - t, 3);

        /// <summary>Hedefi biraz geçip geri dönen yumuşak geçiş ("zıplayarak yerine oturma").</summary>
        private static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1;
            return 1 + c3 * MathF.Pow(t - 1, 3) + c1 * MathF.Pow(t - 1, 2);
        }

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);

        /// <summary>İstenen yazı tipi yüklü değilse sıradakini dener; hiçbiri yoksa sistemin varsayılanını kullanır.</summary>
        private static (FontFamily Family, FontStyle Style) LoadFamily(params string[] names)
        {
            foreach (string name in names)
            {
                try
                {
                    var family = new FontFamily(name);
                    if (family.IsStyleAvailable(FontStyle.Bold) && !name.Contains("Black")) return (family, FontStyle.Bold);
                    if (family.IsStyleAvailable(FontStyle.Regular)) return (family, FontStyle.Regular);
                    family.Dispose();
                }
                catch (ArgumentException)
                {
                    // bu bilgisayarda yüklü değil, sıradakini dene
                }
            }

            FontFamily fallback = FontFamily.GenericSansSerif;
            return (fallback, fallback.IsStyleAvailable(FontStyle.Bold) ? FontStyle.Bold : FontStyle.Regular);
        }

        public void Dispose()
        {
            _keyFont.Dispose();
            _smallFont.Dispose();
            _tinyFont.Dispose();
            _labelFont.Dispose();
            _brush.Dispose();
            _pen.Dispose();
            _dirtBrush.Dispose();
            _center.Dispose();
        }
    }
}
