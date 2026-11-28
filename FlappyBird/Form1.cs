using System.Diagnostics;

namespace FlappyBird
{
    public partial class Form1 : Form
    {
        private const float MaxFrameTime = 0.05f;  // pencere takılırsa (sürükleme vb.) oyun bir anda ileri "ışınlanmasın"
        private const float MaxStepTime = 1f / 240f; // fizik adımı en fazla bu kadar uzun: zıplama yüksekliği her bilgisayarda aynı

        private readonly FlappyGame _game = new();
        private readonly GameRenderer _renderer = new();
        private readonly SoundEffects _sounds = new();

        // Oyun döngüsü: Timer ~100 kez/saniye tetiklenir; gerçek geçen süre Stopwatch ile ölçülür (delta time)
        private readonly System.Windows.Forms.Timer _gameTimer = new() { Interval = 10 };
        private readonly Stopwatch _clock = new();
        private double _lastTime;

        private readonly GameCanvas _canvas = new() { Dock = DockStyle.Fill };
        private readonly ToolStrip _toolStrip = new() { GripStyle = ToolStripGripStyle.Hidden };
        private readonly ToolStripButton _btnNewGame = new("Yeni Oyun (F2)");
        private readonly ToolStripDropDownButton _ddDifficulty = new();
        private readonly ToolStripButton _btnSound = new();
        private readonly ToolStripLabel _lblInfo = new() { Alignment = ToolStripItemAlignment.Right };

        // Space basılı tutulduğunda KeyDown tekrar tekrar gelir; her basışta sadece bir kez zıplasın.
        private bool _flapKeyHeld;
        private string _lastToolbarState = "";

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
            _btnSound.Click += (s, e) => ToggleSound();

            // Oyun ses istediğinde çal (oyun mantığı sesin nasıl çalındığını bilmez)
            _game.SoundRequested += sound => _sounds.Play(sound);

            // Pencere arka plana geçince (Alt+Tab) oyun kendiliğinden duraklasın
            Deactivate += (s, e) => _game.Pause();

            _gameTimer.Tick += GameTimer_Tick;
            FormClosed += Form1_FormClosed;

            TimerResolution.Begin();
            _clock.Start();
            _gameTimer.Start();

            UpdateToolbar();
        }

        private void BuildUi()
        {
            Text = "Flappy Bird - YMH219";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            foreach (Difficulty difficulty in Enum.GetValues<Difficulty>())
            {
                var item = new ToolStripMenuItem($"{DifficultySettings.For(difficulty).DisplayName}   ({(int)difficulty + 1})")
                {
                    Tag = difficulty
                };
                item.Click += (s, e) => ChangeDifficulty(difficulty);
                _ddDifficulty.DropDownItems.Add(item);
            }

            _toolStrip.Items.AddRange(new ToolStripItem[]
            {
                _btnNewGame,
                new ToolStripSeparator(),
                _ddDifficulty,
                new ToolStripSeparator(),
                _btnSound,
                _lblInfo
            });

            // Dock sırası: Fill olan önce, Top olan sonra eklenir.
            Controls.Add(_canvas);
            Controls.Add(_toolStrip);

            ClientSize = new Size(FlappyGame.Width, FlappyGame.Height + _toolStrip.Height);
        }

        // ---------- Oyun döngüsü ----------

        private void GameTimer_Tick(object? sender, EventArgs e)
        {
            // 1) Son kareden bu yana gerçekte ne kadar zaman geçti?
            double now = _clock.Elapsed.TotalSeconds;
            float dt = Math.Min((float)(now - _lastTime), MaxFrameTime);
            _lastTime = now;

            // 2) Geçen süreyi küçük eşit adımlara bölerek oyunu ilerlet (fizik kararlı kalır)
            int steps = Math.Max(1, (int)MathF.Ceiling(dt / MaxStepTime));
            float step = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                _game.Update(step);
            }

            // 3) Yeniden çiz ve bilgi çubuğunu güncelle
            _canvas.Invalidate();
            UpdateToolbar();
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
                case Keys.Up:
                case Keys.W:
                    if (!_flapKeyHeld)
                    {
                        _flapKeyHeld = true;
                        _game.Flap();
                    }
                    break;

                case Keys.P:
                case Keys.Escape:
                    _game.TogglePause();
                    break;

                case Keys.R:
                case Keys.F2:
                    NewGame();
                    break;

                case Keys.D1:
                case Keys.NumPad1:
                    ChangeDifficulty(Difficulty.Easy);
                    break;

                case Keys.D2:
                case Keys.NumPad2:
                    ChangeDifficulty(Difficulty.Normal);
                    break;

                case Keys.D3:
                case Keys.NumPad3:
                    ChangeDifficulty(Difficulty.Hard);
                    break;

                case Keys.M:
                    ToggleSound();
                    break;

                default:
                    return; // bilinmeyen tuş: normal işlensin
            }

            // Tuş oyunda kullanıldı: başka bir kontrole (ör. araç çubuğu) gitmesin
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        private void Form1_KeyUp(object? sender, KeyEventArgs e)
        {
            if (e.KeyCode is Keys.Space or Keys.Up or Keys.W)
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

        // ---------- Komutlar ----------

        private void NewGame()
        {
            _game.Reset();
            _flapKeyHeld = false;
        }

        private void ChangeDifficulty(Difficulty difficulty)
        {
            // Oyun sürerken zorluk değişmez (hile olmasın); hazır ekranında veya oyun bitince değişir
            _game.SetDifficulty(difficulty);
        }

        private void ToggleSound()
        {
            _sounds.IsMuted = !_sounds.IsMuted;
        }

        private void UpdateToolbar()
        {
            bool canChangeDifficulty = _game.State is GameState.Ready or GameState.GameOver;
            string soundText = !_sounds.IsAvailable ? "Ses: Yok"
                             : _sounds.IsMuted ? "Ses: Kapalı (M)"
                             : "Ses: Açık (M)";

            // Değişmediyse araç çubuğunu boşuna yeniden çizdirme
            string state = $"{_game.Difficulty}|{canChangeDifficulty}|{soundText}|{_game.HighScore}|{_game.Level}";
            if (state == _lastToolbarState) return;
            _lastToolbarState = state;

            _ddDifficulty.Text = $"Zorluk: {_game.Settings.DisplayName}";
            _ddDifficulty.Enabled = canChangeDifficulty;
            foreach (ToolStripMenuItem item in _ddDifficulty.DropDownItems.OfType<ToolStripMenuItem>())
            {
                item.Checked = item.Tag is Difficulty d && d == _game.Difficulty;
            }

            _btnSound.Text = soundText;
            _lblInfo.Text = $"Rekor: {_game.HighScore}   Seviye: {_game.Level}";
        }

        private void Form1_FormClosed(object? sender, FormClosedEventArgs e)
        {
            _gameTimer.Stop();
            TimerResolution.End();
            _sounds.Dispose();
            _renderer.Dispose();
        }
    }
}
