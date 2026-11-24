namespace FlappyBird
{
    /// <summary>
    /// Oyuncunun kontrol ettiği kuş. Yer çekimiyle düşer, Flap() ile yukarı zıplar.
    /// </summary>
    public class Bird : GameObject
    {
        private const float Gravity = 0.5f;       // her karede hıza eklenen aşağı ivme
        private const float FlapStrength = -8f;   // zıplayınca verilen yukarı hız (negatif = yukarı)
        private const float MaxFallSpeed = 12f;   // düşüş hızının üst sınırı

        private readonly float _startX;
        private readonly float _startY;

        /// <summary>Dikey hız. Pozitifse aşağı, negatifse yukarı hareket eder.</summary>
        public float Velocity { get; private set; }

        /// <summary>Çarpışma için kuştan biraz küçük kutu; oyun daha adil hissettirir.</summary>
        public RectangleF HitBox => new RectangleF(X + 3, Y + 3, Width - 6, Height - 6);

        public Bird(float startX, float startY)
        {
            _startX = startX;
            _startY = startY;
            Width = 34;
            Height = 24;
            Reset();
        }

        public void Reset()
        {
            X = _startX;
            Y = _startY;
            Velocity = 0;
        }

        public void Flap()
        {
            Velocity = FlapStrength;
        }

        public override void Update()
        {
            Velocity = Math.Min(Velocity + Gravity, MaxFallSpeed);
            Y += Velocity;

            // Tavandan dışarı çıkmasın
            if (Y < 0)
            {
                Y = 0;
                Velocity = 0;
            }
        }

        public override void Draw(Graphics g)
        {
            var state = g.Save();

            // Kuşu hızına göre döndür: yükselirken burnu yukarı, düşerken aşağı bakar.
            float angle = Math.Clamp(Velocity * 4f, -25f, 70f);
            g.TranslateTransform(X + Width / 2, Y + Height / 2);
            g.RotateTransform(angle);

            float left = -Width / 2;
            float top = -Height / 2;

            g.FillEllipse(Brushes.Gold, left, top, Width, Height);                    // gövde
            g.DrawEllipse(Pens.DarkGoldenrod, left, top, Width, Height);
            g.FillEllipse(Brushes.Orange, left + 4, top + Height / 2 - 2, 14, 9);     // kanat
            g.FillEllipse(Brushes.White, left + Width - 14, top + 3, 10, 10);         // göz
            g.FillEllipse(Brushes.Black, left + Width - 9, top + 6, 4, 4);            // göz bebeği

            PointF[] beak =                                                           // gaga
            {
                new PointF(left + Width - 3, top + Height / 2 - 2),
                new PointF(left + Width + 8, top + Height / 2 + 2),
                new PointF(left + Width - 3, top + Height / 2 + 6)
            };
            g.FillPolygon(Brushes.OrangeRed, beak);

            g.Restore(state);
        }
    }
}
