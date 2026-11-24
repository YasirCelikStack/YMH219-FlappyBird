namespace FlappyBird
{
    /// <summary>
    /// Oyunun tüm kuralları ve durumu: kuş, borular, skor, hız, çarpışma.
    /// Bu sınıf çizimle veya formla ilgilenmez; sadece oyun mantığını yönetir.
    /// </summary>
    public class FlappyGame
    {
        // Oyun alanının mantıksal boyutu (piksel)
        public const int Width = 400;
        public const int Height = 600;
        public const int GroundHeight = 80;

        private const int PipeCount = 3;          // ekranda dönen engel sayısı (föy: en az 2)
        private const float PipeSpacing = 230f;   // iki engel arası yatay mesafe
        private const float GapSize = 160f;       // borular arası boşluk
        private const float StartSpeed = 3f;      // başlangıç kayma hızı
        private const float SpeedPerLevel = 0.5f; // her seviyede eklenen hız
        private const float MaxSpeed = 7f;        // hızın üst sınırı

        private readonly Random _random = new();
        private readonly List<PipePair> _pipes = new();
        private readonly HighScoreStore _highScoreStore = new();

        public Bird Bird { get; }
        public IReadOnlyList<PipePair> Pipes => _pipes;

        public GameState State { get; private set; }
        public int Score { get; private set; }
        public int HighScore { get; private set; }
        public bool IsNewRecord { get; private set; }
        public bool HighScoreSaveFailed { get; private set; }
        public float Speed { get; private set; }
        public int Level => 1 + Score / 5;

        /// <summary>Zemin çizgilerinin kayma miktarı (zemin hareket ediyormuş gibi görünsün diye).</summary>
        public float GroundOffset { get; private set; }

        public static float PlayAreaHeight => Height - GroundHeight;

        public FlappyGame()
        {
            Bird = new Bird(80, PlayAreaHeight / 2);
            HighScore = _highScoreStore.Load();

            for (int i = 0; i < PipeCount; i++)
            {
                _pipes.Add(new PipePair(0, PlayAreaHeight, 0, GapSize));
            }

            Reset();
        }

        /// <summary>Yeni oyun: her şeyi başlangıç durumuna getirir.</summary>
        public void Reset()
        {
            Bird.Reset();
            Score = 0;
            IsNewRecord = false;
            HighScoreSaveFailed = false;
            Speed = StartSpeed;
            GroundOffset = 0;

            for (int i = 0; i < _pipes.Count; i++)
            {
                _pipes[i].Reposition(Width + 100 + i * PipeSpacing, RandomGapY());
            }

            State = GameState.Ready;
        }

        /// <summary>Oyuncu zıplama tuşuna bastı. Hazır durumdaysa oyunu da başlatır.</summary>
        public void Flap()
        {
            if (State == GameState.GameOver) return;

            if (State == GameState.Ready)
            {
                State = GameState.Playing;
            }

            Bird.Flap();
        }

        /// <summary>Oyun döngüsünün bir adımı. Timer her tetiklendiğinde çağrılır.</summary>
        public void Update()
        {
            if (State != GameState.Playing) return;

            Bird.Update();

            foreach (var pipe in _pipes)
            {
                pipe.Speed = Speed;
                pipe.Update();

                // Boru kuşun arkasında kaldıysa ve daha önce sayılmadıysa: skor +1
                if (!pipe.Passed && pipe.X + pipe.Width < Bird.X)
                {
                    pipe.Passed = true;
                    Score++;
                    UpdateSpeed();
                }
            }

            // Ekrandan çıkan boruyu en sağdaki borunun arkasına taşı
            foreach (var pipe in _pipes)
            {
                if (pipe.IsOffScreen)
                {
                    float rightMostX = _pipes.Max(p => p.X);
                    pipe.Reposition(rightMostX + PipeSpacing, RandomGapY());
                }
            }

            GroundOffset = (GroundOffset + Speed) % 24;

            if (CheckCollision())
            {
                EndGame();
            }
        }

        private bool CheckCollision()
        {
            // Zemine çarpma
            if (Bird.Y + Bird.Height >= PlayAreaHeight)
            {
                Bird.Y = PlayAreaHeight - Bird.Height;
                return true;
            }

            // Borulardan birine çarpma
            var hitBox = Bird.HitBox;
            return _pipes.Any(pipe => pipe.Intersects(hitBox));
        }

        private void EndGame()
        {
            State = GameState.GameOver;

            if (Score > HighScore)
            {
                HighScore = Score;
                IsNewRecord = true;
                HighScoreSaveFailed = !_highScoreStore.Save(HighScore);
            }
        }

        /// <summary>Her 5 puanda bir seviye atlanır ve engeller hızlanır (en fazla MaxSpeed).</summary>
        private void UpdateSpeed()
        {
            Speed = Math.Min(StartSpeed + (Level - 1) * SpeedPerLevel, MaxSpeed);
        }

        private float RandomGapY()
        {
            const int margin = 60; // boşluk ekranın en üstüne/en altına yapışmasın
            int min = margin;
            int max = (int)(PlayAreaHeight - GapSize - margin);
            return _random.Next(min, max + 1);
        }
    }
}
