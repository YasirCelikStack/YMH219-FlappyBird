namespace FlappyBird
{
    public partial class Form1 : Form
    {
        private readonly FlappyGame _game = new();
        private readonly GameRenderer _renderer = new();

        // Oyun döngüsü: yaklaşık 60 kare/saniye (1000 ms / 16 ms)
        private readonly System.Windows.Forms.Timer _gameTimer = new() { Interval = 16 };

        private readonly GameCanvas _canvas = new() { Dock = DockStyle.Fill };
        private readonly ToolStrip _toolStrip = new() { GripStyle = ToolStripGripStyle.Hidden };
        private readonly ToolStripButton _btnNewGame = new("Yeni Oyun (F2)");
        private readonly ToolStripLabel _lblScore = new();
        private readonly ToolStripLabel _lblHighScore = new();
        private readonly ToolStripLabel _lblLevel = new() { Alignment = ToolStripItemAlignment.Right };

        // Space basılı tutulduğunda KeyDown tekrar tekrar gelir; her basışta sadece bir kez zıplasın.
        private bool _flapKeyHeld;
        private string _lastStatusText = "";

        public Form1()
        {
            InitializeComponent();
            BuildUi();

            KeyPreview = true;
            KeyDown += Form1_KeyDown;
            KeyUp += Form1_KeyUp;

            _canvas.Paint += Canvas_Paint;
            _canvas.MouseDown += Canvas_MouseDown;
            _btnNewGame.Click += (s, e) => NewGame();

            _gameTimer.Tick += GameTimer_Tick;
            _gameTimer.Start();

            FormClosed += (s, e) => _gameTimer.Stop();

            UpdateStatusBar();
        }

        private void BuildUi()
        {
            Text = "Flappy Bird - YMH219";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            _toolStrip.Items.AddRange(new ToolStripItem[]
            {
                _btnNewGame,
                new ToolStripSeparator(),
                _lblScore,
                new ToolStripSeparator(),
                _lblHighScore,
                _lblLevel
            });

            // Dock sırası: Fill olan önce, Top olan sonra eklenir.
            Controls.Add(_canvas);
            Controls.Add(_toolStrip);

            ClientSize = new Size(FlappyGame.Width, FlappyGame.Height + _toolStrip.Height);
        }

        // ---------- Oyun döngüsü ----------

        private void GameTimer_Tick(object? sender, EventArgs e)
        {
            _game.Update();       // 1) oyun durumunu ilerlet
            _canvas.Invalidate(); // 2) paneli yeniden çizdir (Paint olayını tetikler)
            UpdateStatusBar();    // 3) üstteki bilgi çubuğunu güncelle
        }

        private void Canvas_Paint(object? sender, PaintEventArgs e)
        {
            if (_canvas.ClientSize.Width == 0 || _canvas.ClientSize.Height == 0) return; // pencere küçültülmüşse

            // Ekran ölçeği (DPI) farklıysa oyunu panelin gerçek boyutuna göre ölçekle.
            float scaleX = _canvas.ClientSize.Width / (float)FlappyGame.Width;
            float scaleY = _canvas.ClientSize.Height / (float)FlappyGame.Height;
            e.Graphics.ScaleTransform(scaleX, scaleY);

            _renderer.Draw(e.Graphics, _game);
        }

        // ---------- Girişler (klavye / fare) ----------

        private void Form1_KeyDown(object? sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Space:
                    if (!_flapKeyHeld)
                    {
                        _flapKeyHeld = true;
                        _game.Flap();
                    }
                    e.Handled = true;
                    e.SuppressKeyPress = true;
                    break;

                case Keys.R:
                case Keys.F2:
                    NewGame();
                    e.Handled = true;
                    break;
            }
        }

        private void Form1_KeyUp(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                _flapKeyHeld = false;
            }
        }

        private void Canvas_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _game.Flap();
            }
        }

        // ---------- Yardımcılar ----------

        private void NewGame()
        {
            _game.Reset();
            _flapKeyHeld = false;
            UpdateStatusBar();
        }

        private void UpdateStatusBar()
        {
            string status = $"Skor: {_game.Score}|Rekor: {_game.HighScore}|Seviye: {_game.Level}  Hız: {_game.Speed:0.0}";
            if (status == _lastStatusText) return; // değişmediyse boşuna güncelleme

            _lastStatusText = status;
            var parts = status.Split('|');
            _lblScore.Text = parts[0];
            _lblHighScore.Text = parts[1];
            _lblLevel.Text = parts[2];
        }
    }
}
