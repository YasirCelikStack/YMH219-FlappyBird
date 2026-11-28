namespace FlappyBird
{
    /// <summary>
    /// Oyundaki tüm nesnelerin (kuş, borular, parçacıklar) ortak atası.
    /// Her nesnenin bir konumu ve boyutu vardır; her adımda güncellenir ve çizilir.
    /// </summary>
    public abstract class GameObject
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Width { get; protected set; }
        public float Height { get; protected set; }

        public RectangleF Bounds => new(X, Y, Width, Height);

        /// <summary>
        /// Nesnenin durumunu ilerletir.
        /// <paramref name="dt"/>: son güncellemeden bu yana geçen süre (saniye).
        /// Hızlar "piksel/saniye" cinsinden tutulur ve konum = hız × dt ile hesaplanır;
        /// böylece oyun hızlı ya da yavaş her bilgisayarda aynı hızda akar (delta time).
        /// </summary>
        public abstract void Update(float dt);

        /// <summary>Nesneyi verilen Graphics üzerine çizer.</summary>
        public abstract void Draw(Graphics g);

        /// <summary>Verilen dikdörtgenle çarpışıyor mu? Alt sınıflar farklı davranabilir (polymorphism).</summary>
        public virtual bool Intersects(RectangleF other) => Bounds.IntersectsWith(other);
    }
}
