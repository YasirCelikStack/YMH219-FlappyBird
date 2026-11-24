namespace FlappyBird
{
    /// <summary>
    /// Oyundaki tüm nesnelerin (kuş, borular) ortak atası.
    /// Her nesnenin bir konumu ve boyutu vardır; her karede güncellenir ve çizilir.
    /// </summary>
    public abstract class GameObject
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Width { get; protected set; }
        public float Height { get; protected set; }

        public RectangleF Bounds => new RectangleF(X, Y, Width, Height);

        /// <summary>Her zamanlayıcı adımında (karede) nesnenin konumunu günceller.</summary>
        public abstract void Update();

        /// <summary>Nesneyi verilen Graphics üzerine çizer.</summary>
        public abstract void Draw(Graphics g);

        /// <summary>Verilen dikdörtgenle çarpışıyor mu? Alt sınıflar farklı davranabilir (polymorphism).</summary>
        public virtual bool Intersects(RectangleF other) => Bounds.IntersectsWith(other);
    }
}
