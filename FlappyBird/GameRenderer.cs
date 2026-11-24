using System.Drawing.Drawing2D;

namespace FlappyBird
{
    /// <summary>
    /// Oyunu ekrana çizer: gökyüzü, borular, zemin, kuş ve yazılar.
    /// Oyun mantığını değiştirmez, sadece FlappyGame'in durumunu okur.
    /// </summary>
    public class GameRenderer
    {
        private static readonly Color SkyColor = Color.FromArgb(112, 197, 206);

        private readonly Font _scoreFont = new("Segoe UI", 36, FontStyle.Bold);
        private readonly Font _titleFont = new("Segoe UI", 28, FontStyle.Bold);
        private readonly Font _infoFont = new("Segoe UI", 13, FontStyle.Bold);

        private readonly Brush _groundBrush = new SolidBrush(Color.FromArgb(222, 216, 149));
        private readonly Brush _grassBrush = new SolidBrush(Color.FromArgb(115, 191, 46));
        private readonly Brush _grassStripeBrush = new SolidBrush(Color.FromArgb(90, 160, 30));
        private readonly Brush _overlayBrush = new SolidBrush(Color.FromArgb(140, 0, 0, 0));
        private readonly Brush _shadowBrush = new SolidBrush(Color.FromArgb(120, 0, 0, 0));

        private readonly StringFormat _center = new()
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Center
        };

        public void Draw(Graphics g, FlappyGame game)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(SkyColor);

            foreach (var pipe in game.Pipes)
            {
                pipe.Draw(g);
            }

            DrawGround(g, game.GroundOffset);
            game.Bird.Draw(g);

            switch (game.State)
            {
                case GameState.Ready:
                    DrawReadyScreen(g);
                    break;
                case GameState.Playing:
                    DrawText(g, game.Score.ToString(), _scoreFont, Brushes.White, 70);
                    break;
                case GameState.GameOver:
                    DrawGameOverScreen(g, game);
                    break;
            }
        }

        private void DrawGround(Graphics g, float offset)
        {
            float top = FlappyGame.PlayAreaHeight;
            g.FillRectangle(_groundBrush, 0, top, FlappyGame.Width, FlappyGame.GroundHeight);
            g.FillRectangle(_grassBrush, 0, top, FlappyGame.Width, 14);

            // Kayan çizgiler: zeminin hareket ettiği hissini verir
            for (float x = -offset; x < FlappyGame.Width; x += 24)
            {
                g.FillRectangle(_grassStripeBrush, x, top, 12, 14);
            }
        }

        private void DrawReadyScreen(Graphics g)
        {
            DrawText(g, "FLAPPY BIRD", _titleFont, Brushes.White, 150);
            DrawText(g, "SPACE veya fare tıkı: zıpla", _infoFont, Brushes.White, 230);
            DrawText(g, "R / F2: yeni oyun", _infoFont, Brushes.White, 260);
        }

        private void DrawGameOverScreen(Graphics g, FlappyGame game)
        {
            g.FillRectangle(_overlayBrush, 0, 0, FlappyGame.Width, FlappyGame.Height);

            DrawText(g, "GAME OVER", _titleFont, Brushes.OrangeRed, 190);
            DrawText(g, $"Skor: {game.Score}", _infoFont, Brushes.White, 250);
            DrawText(g, $"En yüksek: {game.HighScore}", _infoFont, Brushes.White, 280);

            if (game.IsNewRecord)
            {
                DrawText(g, "Yeni rekor!", _infoFont, Brushes.Gold, 310);
            }

            if (game.HighScoreSaveFailed)
            {
                DrawText(g, "(Rekor dosyaya kaydedilemedi)", _infoFont, Brushes.LightPink, 335);
            }

            DrawText(g, "Yeniden başlamak için R / F2", _infoFont, Brushes.White, 370);
        }

        /// <summary>Yazıyı yatayda ortalayıp, okunması için hafif gölgeyle çizer.</summary>
        private void DrawText(Graphics g, string text, Font font, Brush brush, float centerY)
        {
            var rect = new RectangleF(0, centerY - 30, FlappyGame.Width, 60);
            var shadowRect = rect;
            shadowRect.Offset(2, 2);

            g.DrawString(text, font, _shadowBrush, shadowRect, _center);
            g.DrawString(text, font, brush, rect, _center);
        }
    }
}
