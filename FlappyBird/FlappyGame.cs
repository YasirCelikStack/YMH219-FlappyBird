namespace FlappyBird
{
    /// <summary>
    /// Oyunun tüm kuralları ve durumu: kuş, borular, skor, hız, zorluk, çarpışma, rekor.
    /// Bu sınıf çizimle, formla veya sesle ilgilenmez; sadece oyun mantığını yönetir.
    /// Ses gerektiğinde SoundRequested olayını tetikler, görsel efektler için değerler (FlashAlpha vb.) sunar.
    /// </summary>
    public class FlappyGame
    {
        // Oyun alanının mantıksal boyutu (piksel). Pencere büyüklüğünden bağımsızdır; çizerken ölçeklenir.
        public const int Width = 400;
        public const int Height = 600;
        public const int GroundHeight = 80;

        /// <summary>"SEVİYE X" yazısının ekranda kalma süresi (saniye).</summary>
        public const float LevelBannerDuration = 1.6f;

        /// <summary>Zemin desenlerinin tekrar aralığı (piksel).</summary>
        public const float GroundPatternWidth = 48f;

        private const int PipeCount = 3;            // ekranda dönen engel sayısı (föy: en az 2)
        private const int ScorePerLevel = 5;        // her 5 puanda seviye atlanır
        private const int ScorePerTheme = 10;       // her 10 puanda gündüz → gün batımı → gece ...
        private const float RestartDelay = 0.6f;    // oyun bitince yanlışlıkla hemen yeniden başlamasın
        private const float MaxGapChange = 170f;    // art arda iki boşluk arasındaki en büyük yükseklik farkı (adillik)

        private readonly Random _random = new();
        private readonly List<PipePair> _pipes = new();
        private readonly HighScoreStore _highScoreStore = new();

        private float _lastGapY;
        private bool _dieSoundPlayed;

        public Bird Bird { get; }
        public IReadOnlyList<PipePair> Pipes => _pipes;
        public Scenery Scenery { get; }
        public ParticleSystem Particles { get; } = new();

        public GameState State { get; private set; }
        public bool IsPaused { get; private set; }
        public Difficulty Difficulty { get; private set; } = Difficulty.Normal;
        public DifficultySettings Settings => DifficultySettings.For(Difficulty);

        public int Score { get; private set; }
        public int HighScore { get; private set; }
        public bool IsNewRecord { get; private set; }
        public bool HighScoreSaveFailed { get; private set; }
        public Medal Medal => MedalRules.For(Score);
        public float Speed { get; private set; }
        public int Level => 1 + Score / ScorePerLevel;

        /// <summary>Zemin desenlerinin kayma miktarı (zemin hareket ediyormuş gibi görünsün diye).</summary>
        public float GroundOffset { get; private set; }

        // ---------- Görsel efekt değerleri (çizici okur) ----------

        /// <summary>Çarpışma anındaki beyaz parlamanın görünürlüğü (0..1).</summary>
        public float FlashAlpha { get; private set; }

        /// <summary>Ekran sarsıntısının şiddeti (piksel).</summary>
        public float ShakeAmount { get; private set; }

        /// <summary>Skor alınınca skor yazısının büyüyüp küçülmesi (1 → 0).</summary>
        public float ScorePulse { get; private set; }

        /// <summary>"SEVİYE X" yazısının ekranda kalacağı süre (saniye).</summary>
        public float LevelBannerTime { get; private set; }

        /// <summary>Şu anki duruma girildiğinden beri geçen süre (animasyonlar için).</summary>
        public float StateTime { get; private set; }

        /// <summary>Oyun açıldığından beri geçen süre (yanıp sönme gibi sürekli animasyonlar için).</summary>
        public float TotalTime { get; private set; }

        public bool CanRestart => State == GameState.GameOver && StateTime >= RestartDelay;

        public static float PlayAreaHeight => Height - GroundHeight;

        /// <summary>Oyun bir ses çalınmasını istediğinde tetiklenir (form dinler ve çalar).</summary>
        public event Action<GameSound>? SoundRequested;

        public FlappyGame()
        {
            Bird = new Bird(90, PlayAreaHeight / 2 - 20);
            Scenery = new Scenery(Width, PlayAreaHeight);

            for (int i = 0; i < PipeCount; i++)
            {
                _pipes.Add(new PipePair(0, PlayAreaHeight, 0, Settings.GapSize));
            }

            Reset();
        }

        // ---------- Komutlar (formdan çağrılır) ----------

        /// <summary>Yeni oyun: her şeyi başlangıç durumuna getirir ve "Hazır" ekranına döner.</summary>
        public void Reset()
        {
            Bird.Reset();
            Score = 0;
            IsNewRecord = false;
            HighScoreSaveFailed = false;
            HighScore = _highScoreStore.Get(Difficulty);
            Speed = Settings.StartSpeed;
            GroundOffset = 0;
            FlashAlpha = 0;
            ShakeAmount = 0;
            ScorePulse = 0;
            LevelBannerTime = 0;
            IsPaused = false;
            _dieSoundPlayed = false;

            _lastGapY = (PlayAreaHeight - Settings.GapSize) / 2;
            for (int i = 0; i < _pipes.Count; i++)
            {
                _pipes[i].Reposition(Width + 140 + i * Settings.PipeSpacing, NextGapY(0), Settings.GapSize);
            }

            Particles.Clear();
            Scenery.ResetTheme();
            ChangeState(GameState.Ready);
        }

        /// <summary>Zorluğu değiştirir. Oyun sürerken değiştirilemez (false döner).</summary>
        public bool SetDifficulty(Difficulty difficulty)
        {
            if (State == GameState.Playing || State == GameState.Dying) return false;

            Difficulty = difficulty;
            Reset();
            return true;
        }

        /// <summary>Oyuncu zıplama tuşuna bastı. Duruma göre oyunu başlatır, zıplatır veya yeniden başlatır.</summary>
        public void Flap()
        {
            if (IsPaused) return;

            switch (State)
            {
                case GameState.Ready:
                    ChangeState(GameState.Playing);
                    DoFlap();
                    break;

                case GameState.Playing:
                    DoFlap();
                    break;

                case GameState.GameOver:
                    if (CanRestart) Reset();
                    break;
            }
        }

        /// <summary>P / Esc: sadece oyun sırasında duraklatılabilir.</summary>
        public void TogglePause()
        {
            if (State == GameState.Playing) IsPaused = !IsPaused;
        }

        /// <summary>Pencere arka plana geçince otomatik duraklatmak için.</summary>
        public void Pause()
        {
            if (State == GameState.Playing) IsPaused = true;
        }

        // ---------- Oyun döngüsü ----------

        /// <summary>Oyunu dt saniye ilerletir. Form her karede çağırır.</summary>
        public void Update(float dt)
        {
            TotalTime += dt;
            if (IsPaused) return;

            StateTime += dt;
            UpdateEffects(dt);
            Particles.Update(dt);

            switch (State)
            {
                case GameState.Ready:
                    Bird.Hover(dt);
                    ScrollWorld(dt, Settings.StartSpeed);
                    break;

                case GameState.Playing:
                    UpdatePlaying(dt);
                    break;

                case GameState.Dying:
                    UpdateDying(dt);
                    break;

                case GameState.GameOver:
                    Scenery.Update(dt, 0); // sadece bulutlar süzülür
                    break;
            }
        }

        private void UpdatePlaying(float dt)
        {
            Bird.Update(dt);
            ScrollWorld(dt, Speed);

            foreach (PipePair pipe in _pipes)
            {
                pipe.Speed = Speed;
                pipe.Update(dt);

                // Boru kuşun arkasında kaldıysa ve daha önce sayılmadıysa: skor +1
                if (!pipe.Passed && pipe.X + pipe.Width < Bird.X)
                {
                    pipe.Passed = true;
                    OnScored();
                }
            }

            // Ekrandan çıkan boruyu en sağdaki borunun arkasına taşı
            foreach (PipePair pipe in _pipes)
            {
                if (pipe.IsOffScreen)
                {
                    float rightMostX = _pipes.Max(p => p.X);
                    float amplitude = Score >= Settings.MovingPipesFromScore ? Settings.MoveAmplitude : 0;
                    float phase = (float)(_random.NextDouble() * Math.PI * 2);
                    pipe.Reposition(rightMostX + Settings.PipeSpacing, NextGapY(amplitude), Settings.GapSize, amplitude, phase);
                }
            }

            // Zemine çarpma
            if (Bird.Y + Bird.Height >= PlayAreaHeight)
            {
                Bird.Y = PlayAreaHeight - Bird.Height;
                Crash(hitGround: true);
                return;
            }

            // Borulara çarpma (daire-dikdörtgen kontrolü)
            if (_pipes.Any(pipe => pipe.IntersectsCircle(Bird.CenterX, Bird.CenterY, Bird.HitRadius)))
            {
                Crash(hitGround: false);
            }
        }

        /// <summary>Boruya çarpan kuş yere düşer; yere değince oyun biter.</summary>
        private void UpdateDying(float dt)
        {
            Bird.Update(dt);
            Scenery.Update(dt, 0);

            if (!_dieSoundPlayed && StateTime > 0.25f)
            {
                _dieSoundPlayed = true;
                SoundRequested?.Invoke(GameSound.Die);
            }

            if (Bird.Y + Bird.Height >= PlayAreaHeight)
            {
                Bird.Y = PlayAreaHeight - Bird.Height;
                Particles.EmitDust(Bird.CenterX, PlayAreaHeight);
                ShakeAmount = Math.Max(ShakeAmount, 4);
                EndGame();
            }
        }

        private void ScrollWorld(float dt, float speed)
        {
            GroundOffset = (GroundOffset + speed * dt) % GroundPatternWidth;
            Scenery.Update(dt, speed);
        }

        private void DoFlap()
        {
            Bird.Flap();
            Particles.EmitFlapPuff(Bird.X + 4, Bird.CenterY + 4);
            SoundRequested?.Invoke(GameSound.Flap);
        }

        private void OnScored()
        {
            Score++;
            ScorePulse = 1;
            Particles.EmitSparkle(Width / 2f, 74); // skor yazısının etrafında parlasın
            Scenery.SetTheme(Score / ScorePerTheme);

            if (Score % ScorePerLevel == 0)
            {
                // Seviye atlandı: hızlan, ekranda "SEVİYE X" göster
                Speed = Math.Min(Settings.StartSpeed + (Level - 1) * Settings.SpeedPerLevel, Settings.MaxSpeed);
                LevelBannerTime = LevelBannerDuration;
                SoundRequested?.Invoke(GameSound.LevelUp);
            }
            else
            {
                SoundRequested?.Invoke(GameSound.Score);
            }
        }

        private void Crash(bool hitGround)
        {
            Bird.IsAlive = false;
            FlashAlpha = 0.85f;
            ShakeAmount = 10;
            Particles.EmitCrash(Bird.CenterX, Bird.CenterY);
            SoundRequested?.Invoke(GameSound.Hit);

            if (hitGround)
            {
                Particles.EmitDust(Bird.CenterX, PlayAreaHeight);
                EndGame();
            }
            else
            {
                Bird.Velocity = Math.Min(Bird.Velocity, -150); // çarpınca hafifçe sekip düşsün
                ChangeState(GameState.Dying);
            }
        }

        private void EndGame()
        {
            ChangeState(GameState.GameOver);

            if (Score > HighScore)
            {
                HighScore = Score;
                IsNewRecord = true;
                HighScoreSaveFailed = !_highScoreStore.Save(Difficulty, HighScore);
            }
        }

        private void UpdateEffects(float dt)
        {
            FlashAlpha = Math.Max(0, FlashAlpha - dt * 3f);
            ShakeAmount = Math.Max(0, ShakeAmount - dt * 30f);
            ScorePulse = Math.Max(0, ScorePulse - dt * 4f);
            LevelBannerTime = Math.Max(0, LevelBannerTime - dt);
        }

        private void ChangeState(GameState state)
        {
            State = state;
            StateTime = 0;
        }

        /// <summary>
        /// Yeni boşluğun yüksekliği: rastgele ama bir öncekinden çok uzak değil (imkânsız geçişler olmasın).
        /// Hareketli borularda boşluk salınırken ekran dışına taşmasın diye kenar payı genişletilir.
        /// </summary>
        private float NextGapY(float moveAmplitude)
        {
            float margin = 50 + moveAmplitude;
            float min = margin;
            float max = PlayAreaHeight - Settings.GapSize - margin;

            float low = Math.Max(min, _lastGapY - MaxGapChange);
            float high = Math.Min(max, _lastGapY + MaxGapChange);
            if (low > high) (low, high) = (min, max);

            _lastGapY = low + (float)_random.NextDouble() * (high - low);
            return _lastGapY;
        }
    }
}
