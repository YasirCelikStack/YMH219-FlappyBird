using System.Drawing.Drawing2D;

namespace FlappyBird
{
    /// <summary>
    /// Üst ve alt borudan oluşan bir engel. Aradaki boşluktan (gap) kuş geçer.
    /// Sağdan sola hareket eder; ekrandan çıkınca oyun tarafından sağa yeniden yerleştirilir.
    /// İleri seviyelerde boşluk yukarı-aşağı da hareket edebilir.
    /// </summary>
    public class PipePair : GameObject
    {
        public const float PipeWidth = 70f;
        private const float CapHeight = 26f;
        private const float CapOverhang = 5f;   // ağız kısmı borudan her iki yana bu kadar taşar
        private const float MoveSpeed = 1.7f;   // hareketli borunun salınım hızı (radyan/saniye)

        // Silindir görünümü için soldan sağa açık-koyu yeşil geçişli fırçalar (tüm borular paylaşır)
        private static readonly LinearGradientBrush BodyBrush = CreatePipeBrush(PipeWidth);
        private static readonly LinearGradientBrush CapBrush = CreatePipeBrush(PipeWidth + 2 * CapOverhang);
        private static readonly Pen OutlinePen = new(Color.FromArgb(38, 85, 25), 2f);
        private static readonly Brush HighlightBrush = new SolidBrush(Color.FromArgb(70, 255, 255, 255));
        private static readonly Brush ShadowBrush = new SolidBrush(Color.FromArgb(45, 0, 0, 0));

        private readonly float _areaHeight; // zemin hariç oynanabilir alanın yüksekliği

        private float _baseGapY;
        private float _moveAmplitude;
        private float _movePhase;

        /// <summary>Boşluğun üst kenarının Y konumu.</summary>
        public float GapY { get; private set; }
        public float GapSize { get; private set; }

        /// <summary>Sola kayma hızı (piksel/saniye). Oyun hızına göre ayarlanır.</summary>
        public float Speed { get; set; }

        /// <summary>Kuş bu engeli geçti mi? (Skoru bir kez artırmak için.)</summary>
        public bool Passed { get; set; }

        public bool IsMoving => _moveAmplitude > 0;

        public RectangleF TopRect => new(X, 0, Width, GapY);
        public RectangleF BottomRect => new(X, GapY + GapSize, Width, _areaHeight - (GapY + GapSize));
        public bool IsOffScreen => X + Width + CapOverhang < 0;

        public PipePair(float x, float areaHeight, float gapY, float gapSize)
        {
            X = x;
            Y = 0;
            Width = PipeWidth;
            Height = areaHeight;
            _areaHeight = areaHeight;
            GapY = gapY;
            _baseGapY = gapY;
            GapSize = gapSize;
        }

        /// <summary>Boruyu yeni bir konuma taşır. moveAmplitude &gt; 0 ise boşluk yukarı-aşağı salınır.</summary>
        public void Reposition(float newX, float newGapY, float gapSize, float moveAmplitude = 0, float movePhase = 0)
        {
            X = newX;
            GapY = newGapY;
            _baseGapY = newGapY;
            GapSize = gapSize;
            _moveAmplitude = moveAmplitude;
            _movePhase = movePhase;
            Passed = false;
        }

        public override void Update(float dt)
        {
            X -= Speed * dt;

            if (IsMoving)
            {
                _movePhase += MoveSpeed * dt;
                GapY = _baseGapY + MathF.Sin(_movePhase) * _moveAmplitude;
            }
        }

        // Boru çifti iki ayrı dikdörtgenden oluşur; ikisinden birine değmek çarpışmadır.
        public override bool Intersects(RectangleF other)
        {
            return TopRect.IntersectsWith(other) || BottomRect.IntersectsWith(other);
        }

        /// <summary>
        /// Daire (kuş) ile çarpışma: dairenin merkezine dikdörtgen üzerindeki en yakın nokta bulunur,
        /// uzaklık yarıçaptan küçükse çarpışma vardır. Kutu çarpışmasından daha adildir (köşeler affedilir).
        /// </summary>
        public bool IntersectsCircle(float centerX, float centerY, float radius)
        {
            return CircleHitsRect(centerX, centerY, radius, TopRect) || CircleHitsRect(centerX, centerY, radius, BottomRect);
        }

        private static bool CircleHitsRect(float cx, float cy, float r, RectangleF rect)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return false;

            float nearestX = Math.Clamp(cx, rect.Left, rect.Right);
            float nearestY = Math.Clamp(cy, rect.Top, rect.Bottom);
            float dx = cx - nearestX;
            float dy = cy - nearestY;
            return dx * dx + dy * dy < r * r;
        }

        public override void Draw(Graphics g)
        {
            // Üst boru: gövde + alt uçta ağız
            DrawBody(g, X, 0, GapY - CapHeight);
            DrawCap(g, GapY - CapHeight);

            // Alt boru: üst uçta ağız + gövde
            DrawCap(g, GapY + GapSize);
            float bodyTop = GapY + GapSize + CapHeight;
            DrawBody(g, X, bodyTop, _areaHeight - bodyTop);
        }

        private static void DrawBody(Graphics g, float x, float y, float height)
        {
            if (height <= 0) return;

            BodyBrush.ResetTransform();
            BodyBrush.TranslateTransform(x, 0); // fırçanın renk geçişini borunun konumuna taşı

            g.FillRectangle(BodyBrush, x, y, PipeWidth, height);
            g.FillRectangle(HighlightBrush, x + 12, y, 6, height);
            g.DrawRectangle(OutlinePen, x, y, PipeWidth, height);
        }

        private void DrawCap(Graphics g, float y)
        {
            float x = X - CapOverhang;
            float width = PipeWidth + 2 * CapOverhang;

            CapBrush.ResetTransform();
            CapBrush.TranslateTransform(x, 0);

            g.FillRectangle(CapBrush, x, y, width, CapHeight);
            g.FillRectangle(HighlightBrush, x + 12, y + 3, 7, CapHeight - 6);
            g.FillRectangle(ShadowBrush, x, y + CapHeight - 5, width, 5);
            g.DrawRectangle(OutlinePen, x, y, width, CapHeight);
        }

        private static LinearGradientBrush CreatePipeBrush(float width)
        {
            var brush = new LinearGradientBrush(new RectangleF(0, 0, width, 10), Color.Black, Color.Black, 0f);
            brush.InterpolationColors = new ColorBlend
            {
                Colors = new[]
                {
                    Color.FromArgb(62, 140, 40),
                    Color.FromArgb(135, 214, 82),
                    Color.FromArgb(170, 236, 112),
                    Color.FromArgb(100, 182, 58),
                    Color.FromArgb(52, 118, 34)
                },
                Positions = new[] { 0f, 0.22f, 0.38f, 0.72f, 1f }
            };
            return brush;
        }
    }
}
