using System.Drawing.Drawing2D;

namespace FlappyBird
{
    /// <summary>Parçacığın çizim şekli.</summary>
    public enum ParticleShape
    {
        Puff,     // büyüyerek kaybolan yumuşak duman (zıplama, toz)
        Feather,  // dönerek düşen tüy (çarpışma)
        Spark     // parlayan yıldız (skor)
    }

    /// <summary>
    /// Kısa ömürlü küçük görsel efekt. GameObject'ten türer: konumu vardır, güncellenir ve çizilir.
    /// Ömrü bitince (Life &lt;= 0) ParticleSystem tarafından listeden silinir.
    /// </summary>
    public class Particle : GameObject
    {
        // Tüm parçacıklar tek bir fırçayı paylaşır; her çizimde sadece rengi değiştirilir (her karede yeni fırça oluşturmamak için).
        private static readonly SolidBrush SharedBrush = new(Color.White);

        private readonly float _maxLife;
        private readonly float _gravity;
        private readonly float _spin;
        private readonly Color _color;
        private float _rotation;

        public float VelocityX { get; private set; }
        public float VelocityY { get; private set; }
        public float Life { get; private set; }
        public ParticleShape Shape { get; }
        public bool IsDead => Life <= 0;

        public Particle(float x, float y, float velocityX, float velocityY, float size, float life,
                        Color color, ParticleShape shape, float gravity = 0, float spin = 0)
        {
            X = x;
            Y = y;
            Width = size;
            Height = size;
            VelocityX = velocityX;
            VelocityY = velocityY;
            Life = life;
            _maxLife = life;
            _color = color;
            Shape = shape;
            _gravity = gravity;
            _spin = spin;
        }

        public override void Update(float dt)
        {
            Life -= dt;
            VelocityY += _gravity * dt;
            X += VelocityX * dt;
            Y += VelocityY * dt;
            _rotation += _spin * dt;

            // Hava sürtünmesi: parçacıklar zamanla yavaşlar
            float drag = 1f - Math.Min(1f, 1.5f * dt);
            VelocityX *= drag;
        }

        public override void Draw(Graphics g)
        {
            float t = Math.Clamp(Life / _maxLife, 0f, 1f); // 1 → 0 (doğdu → öldü)
            int alpha = (int)(_color.A * t);
            if (alpha <= 0) return;

            SharedBrush.Color = Color.FromArgb(alpha, _color);

            switch (Shape)
            {
                case ParticleShape.Puff:
                    float size = Width * (1.6f - 0.6f * t); // kaybolurken büyür
                    g.FillEllipse(SharedBrush, X - size / 2, Y - size / 2, size, size);
                    break;

                case ParticleShape.Feather:
                    GraphicsState state = g.Save();
                    g.TranslateTransform(X, Y);
                    g.RotateTransform(_rotation);
                    g.FillEllipse(SharedBrush, -Width / 2, -Width / 5, Width, Width / 2.5f);
                    g.Restore(state);
                    break;

                case ParticleShape.Spark:
                    float r = Width * (0.5f + 0.5f * t);
                    float thin = r / 4;
                    g.FillEllipse(SharedBrush, X - r, Y - thin, r * 2, thin * 2); // yatay ışın
                    g.FillEllipse(SharedBrush, X - thin, Y - r, thin * 2, r * 2); // dikey ışın
                    break;
            }
        }
    }

    /// <summary>
    /// Parçacıkları üretir, günceller, çizer ve ömrü bitenleri siler.
    /// Oyun sadece "burada çarpışma efekti oluştur" der; ayrıntılar bu sınıftadır.
    /// </summary>
    public class ParticleSystem
    {
        private const int MaxParticles = 300; // bellek ve hız için üst sınır

        private readonly List<Particle> _particles = new();
        private readonly Random _random = new();

        public int Count => _particles.Count;

        public void Update(float dt)
        {
            foreach (Particle particle in _particles)
            {
                particle.Update(dt);
            }
            _particles.RemoveAll(p => p.IsDead);
        }

        public void Draw(Graphics g)
        {
            foreach (Particle particle in _particles)
            {
                particle.Draw(g);
            }
        }

        public void Clear() => _particles.Clear();

        /// <summary>Zıplarken kuşun arkasından çıkan küçük hava bulutları.</summary>
        public void EmitFlapPuff(float x, float y)
        {
            for (int i = 0; i < 4; i++)
            {
                Add(new Particle(x, y + Range(-4, 4), Range(-110, -40), Range(30, 90), Range(6, 10), Range(0.25f, 0.4f),
                    Color.FromArgb(200, 255, 255, 255), ParticleShape.Puff));
            }
        }

        /// <summary>Çarpışmada her yöne saçılan tüyler.</summary>
        public void EmitCrash(float x, float y)
        {
            Color[] colors =
            {
                Color.FromArgb(255, 238, 120),
                Color.FromArgb(242, 150, 32),
                Color.FromArgb(255, 255, 240)
            };

            for (int i = 0; i < 16; i++)
            {
                float angle = Range(0, MathF.PI * 2);
                float speed = Range(80, 260);
                Add(new Particle(x, y, MathF.Cos(angle) * speed, MathF.Sin(angle) * speed - 60, Range(8, 13), Range(0.8f, 1.4f),
                    colors[i % colors.Length], ParticleShape.Feather, gravity: 420, spin: Range(-400, 400)));
            }
        }

        /// <summary>Skor alınınca parlayan yıldızlar.</summary>
        public void EmitSparkle(float x, float y)
        {
            for (int i = 0; i < 8; i++)
            {
                float angle = i * MathF.PI / 4 + Range(-0.2f, 0.2f);
                float speed = Range(60, 140);
                Add(new Particle(x, y, MathF.Cos(angle) * speed, MathF.Sin(angle) * speed, Range(6, 9), Range(0.35f, 0.55f),
                    Color.FromArgb(255, 255, 225, 90), ParticleShape.Spark));
            }
        }

        /// <summary>Yere düşünce kalkan toz.</summary>
        public void EmitDust(float x, float y)
        {
            for (int i = 0; i < 10; i++)
            {
                Add(new Particle(x + Range(-14, 14), y, Range(-90, 90), Range(-80, -20), Range(8, 14), Range(0.4f, 0.7f),
                    Color.FromArgb(190, 205, 185, 120), ParticleShape.Puff, gravity: 120));
            }
        }

        private void Add(Particle particle)
        {
            if (_particles.Count < MaxParticles) _particles.Add(particle);
        }

        private float Range(float min, float max) => min + (float)_random.NextDouble() * (max - min);
    }
}
