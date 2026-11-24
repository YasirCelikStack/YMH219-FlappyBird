namespace FlappyBird
{
    /// <summary>
    /// Üst ve alt borudan oluşan bir engel. Aradaki boşluktan (gap) kuş geçer.
    /// Sağdan sola hareket eder; ekrandan çıkınca oyun tarafından sağa yeniden yerleştirilir.
    /// </summary>
    public class PipePair : GameObject
    {
        private const float CapHeight = 20f;

        private static readonly Brush PipeBrush = new SolidBrush(Color.FromArgb(83, 177, 58));
        private static readonly Pen PipePen = new Pen(Color.FromArgb(40, 100, 30), 2);

        private readonly float _areaHeight; // zemin hariç oynanabilir alanın yüksekliği

        /// <summary>Boşluğun üst kenarının Y konumu.</summary>
        public float GapY { get; private set; }
        public float GapSize { get; }

        /// <summary>Her karede sola kayma miktarı (piksel). Oyun hızına göre ayarlanır.</summary>
        public float Speed { get; set; }

        /// <summary>Kuş bu engeli geçti mi? (Skoru bir kez artırmak için.)</summary>
        public bool Passed { get; set; }

        public RectangleF TopRect => new RectangleF(X, 0, Width, GapY);
        public RectangleF BottomRect => new RectangleF(X, GapY + GapSize, Width, _areaHeight - (GapY + GapSize));
        public bool IsOffScreen => X + Width < 0;

        public PipePair(float x, float areaHeight, float gapY, float gapSize, float width = 70)
        {
            X = x;
            Y = 0;
            Width = width;
            Height = areaHeight;
            _areaHeight = areaHeight;
            GapY = gapY;
            GapSize = gapSize;
        }

        /// <summary>Ekrandan çıkan boruyu yeni bir konuma ve yeni bir boşluk yüksekliğine taşır.</summary>
        public void Reposition(float newX, float newGapY)
        {
            X = newX;
            GapY = newGapY;
            Passed = false;
        }

        public override void Update()
        {
            X -= Speed;
        }

        // Boru çifti iki ayrı dikdörtgenden oluşur; ikisinden birine değmek çarpışmadır.
        public override bool Intersects(RectangleF other)
        {
            return TopRect.IntersectsWith(other) || BottomRect.IntersectsWith(other);
        }

        public override void Draw(Graphics g)
        {
            DrawPipe(g, TopRect, capAtBottom: true);
            DrawPipe(g, BottomRect, capAtBottom: false);
        }

        private static void DrawPipe(Graphics g, RectangleF r, bool capAtBottom)
        {
            if (r.Height <= 0) return;

            g.FillRectangle(PipeBrush, r);
            g.DrawRectangle(PipePen, r.X, r.Y, r.Width, r.Height);

            // Borunun ağız kısmı (biraz daha geniş kapak)
            var cap = new RectangleF(r.X - 4, capAtBottom ? r.Bottom - CapHeight : r.Y, r.Width + 8, CapHeight);
            g.FillRectangle(PipeBrush, cap);
            g.DrawRectangle(PipePen, cap.X, cap.Y, cap.Width, cap.Height);
        }
    }
}
