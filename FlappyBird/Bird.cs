using System.Drawing.Drawing2D;

namespace FlappyBird
{
    /// <summary>
    /// Oyuncunun kontrol ettiği kuş. Yer çekimiyle düşer, Flap() ile yukarı zıplar.
    /// Kanat çırpma ve hıza göre dönme animasyonu vardır.
    /// </summary>
    public class Bird : GameObject
    {
        private const float Gravity = 1650f;       // aşağı ivme (piksel/saniye²)
        private const float FlapVelocity = -470f;  // zıplayınca verilen yukarı hız (negatif = yukarı)
        private const float MaxFallSpeed = 720f;   // düşüş hızının üst sınırı (piksel/saniye)

        // Çizim kalemleri ve fırçaları: kuş hep kendi merkezine göre çizildiği için bir kez oluşturulur.
        private static readonly Brush BodyBrush = new LinearGradientBrush(
            new RectangleF(-20, -15, 40, 30), Color.FromArgb(255, 238, 120), Color.FromArgb(242, 150, 32), LinearGradientMode.Vertical);
        private static readonly Brush BellyBrush = new SolidBrush(Color.FromArgb(255, 248, 205));
        private static readonly Brush WingBrush = new LinearGradientBrush(
            new RectangleF(-10, -7, 20, 14), Color.FromArgb(255, 255, 245), Color.FromArgb(250, 215, 120), LinearGradientMode.Vertical);
        private static readonly Brush CheekBrush = new SolidBrush(Color.FromArgb(110, 255, 120, 120));
        private static readonly Brush BeakTopBrush = new SolidBrush(Color.FromArgb(255, 125, 45));
        private static readonly Brush BeakBottomBrush = new SolidBrush(Color.FromArgb(225, 85, 35));
        private static readonly Pen OutlinePen = new(Color.FromArgb(115, 65, 20), 1.8f);

        private readonly float _startX;
        private readonly float _startY;

        private float _wingTime; // kanat animasyonunun zamanı
        private float _bobTime;  // hazır ekranında yukarı-aşağı süzülme zamanı
        private float _angle;    // ekrandaki dönüş açısı (derece)

        /// <summary>Dikey hız (piksel/saniye). Pozitifse aşağı, negatifse yukarı hareket eder.</summary>
        public float Velocity { get; set; }

        /// <summary>Kuş çarptıktan sonra false olur: kanat çırpmaz, burnu aşağı döner.</summary>
        public bool IsAlive { get; set; } = true;

        public float CenterX => X + Width / 2;
        public float CenterY => Y + Height / 2;

        /// <summary>Çarpışma için daire yarıçapı: kuştan biraz küçük, oyun daha adil hissettirir.</summary>
        public float HitRadius => Height / 2 - 2;

        public RectangleF HitBox => new(CenterX - HitRadius, CenterY - HitRadius, HitRadius * 2, HitRadius * 2);

        public Bird(float startX, float startY)
        {
            _startX = startX;
            _startY = startY;
            Width = 38;
            Height = 28;
            Reset();
        }

        public void Reset()
        {
            X = _startX;
            Y = _startY;
            Velocity = 0;
            IsAlive = true;
            _angle = 0;
            _wingTime = 0;
            _bobTime = 0;
        }

        public void Flap()
        {
            Velocity = FlapVelocity;
            _wingTime = 0; // kanat animasyonu baştan başlasın (zıplama hissi)
        }

        /// <summary>Hazır ekranında: yer çekimi yok, kuş yerinde hafifçe süzülür ve kanat çırpar.</summary>
        public void Hover(float dt)
        {
            _bobTime += dt;
            _wingTime += dt;
            Y = _startY + MathF.Sin(_bobTime * 4f) * 7f;
            _angle = 0;
        }

        public override void Update(float dt)
        {
            Velocity = Math.Min(Velocity + Gravity * dt, MaxFallSpeed);
            Y += Velocity * dt;

            // Tavandan dışarı çıkmasın
            if (Y < 0)
            {
                Y = 0;
                if (Velocity < 0) Velocity = 0;
            }

            if (IsAlive) _wingTime += dt;

            // Hedef açı: yükselirken burun 25° yukarı; hızla düşerken burun aşağı (en fazla 90°).
            float target = Velocity < 150f ? -25f : Math.Min(-25f + (Velocity - 150f) * 0.25f, 90f);

            // Yukarı dönüş hızlı, aşağı dönüş daha yavaş: gerçek Flappy Bird hissi
            float turnSpeed = target < _angle ? 900f : 320f;
            _angle = MoveTowards(_angle, target, turnSpeed * dt);
        }

        public override void Draw(Graphics g)
        {
            GraphicsState state = g.Save();

            g.TranslateTransform(CenterX, CenterY);
            g.RotateTransform(_angle);

            float w = Width;
            float h = Height;
            float left = -w / 2;
            float top = -h / 2;

            // Gövde
            g.FillEllipse(BodyBrush, left, top, w, h);
            g.FillEllipse(BellyBrush, left + w * 0.36f, top + h * 0.55f, w * 0.46f, h * 0.38f);
            g.DrawEllipse(OutlinePen, left, top, w, h);

            // Yanak
            g.FillEllipse(CheekBrush, left + w * 0.56f, top + h * 0.52f, 8, 5);

            // Göz
            float eyeX = left + w * 0.60f;
            float eyeY = top + h * 0.08f;
            g.FillEllipse(Brushes.White, eyeX, eyeY, 13, 13);
            g.DrawEllipse(OutlinePen, eyeX, eyeY, 13, 13);
            float pupilX = IsAlive ? eyeX + 6 : eyeX + 4;
            g.FillEllipse(Brushes.Black, pupilX, eyeY + 3.5f, 5.5f, 6.5f);
            g.FillEllipse(Brushes.White, pupilX + 1, eyeY + 4.5f, 2, 2);

            // Gaga: kısa ve tombul, üst ve alt parça
            float right = left + w;
            PointF[] beakTop =
            {
                new(right - 9, top + h * 0.42f),
                new(right + 5, top + h * 0.50f),
                new(right + 6, top + h * 0.58f),
                new(right - 9, top + h * 0.64f)
            };
            PointF[] beakBottom =
            {
                new(right - 9, top + h * 0.64f),
                new(right + 3, top + h * 0.66f),
                new(right - 9, top + h * 0.82f)
            };
            g.FillPolygon(BeakBottomBrush, beakBottom);
            g.DrawPolygon(OutlinePen, beakBottom);
            g.FillPolygon(BeakTopBrush, beakTop);
            g.DrawPolygon(OutlinePen, beakTop);

            // Kanat: canlıyken sinüs dalgasıyla yukarı-aşağı çırpar
            float wingAngle = IsAlive ? MathF.Sin(_wingTime * 18f) * 35f : 25f;
            GraphicsState wingState = g.Save();
            g.TranslateTransform(left + w * 0.30f, top + h * 0.56f);
            g.RotateTransform(wingAngle);
            g.FillEllipse(WingBrush, -9, -5, 17, 10);
            g.DrawEllipse(OutlinePen, -9, -5, 17, 10);
            g.Restore(wingState);

            g.Restore(state);
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            if (Math.Abs(target - current) <= maxDelta) return target;
            return current + Math.Sign(target - current) * maxDelta;
        }
    }
}
