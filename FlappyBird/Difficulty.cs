namespace FlappyBird
{
    /// <summary>Zorluk seviyesi.</summary>
    public enum Difficulty
    {
        Easy,
        Normal,
        Hard
    }

    /// <summary>
    /// Bir zorluk seviyesinin tüm ayarları. Oyun kuralları sabit sayılar yerine bu nesneden okunur;
    /// yeni bir zorluk eklemek için sadece burada yeni bir satır yazmak yeterlidir.
    /// </summary>
    /// <param name="DisplayName">Arayüzde görünen ad.</param>
    /// <param name="GapSize">Üst ve alt boru arasındaki boşluk (piksel).</param>
    /// <param name="PipeSpacing">İki engel arasındaki yatay mesafe (piksel).</param>
    /// <param name="StartSpeed">Başlangıç kayma hızı (piksel/saniye).</param>
    /// <param name="SpeedPerLevel">Her seviyede eklenen hız (piksel/saniye).</param>
    /// <param name="MaxSpeed">Hızın üst sınırı (piksel/saniye).</param>
    /// <param name="MovingPipesFromScore">Bu skordan sonra borular yukarı-aşağı hareket etmeye başlar.</param>
    /// <param name="MoveAmplitude">Hareketli boruların en fazla ne kadar yukarı/aşağı kayacağı (piksel).</param>
    public record DifficultySettings(
        string DisplayName,
        float GapSize,
        float PipeSpacing,
        float StartSpeed,
        float SpeedPerLevel,
        float MaxSpeed,
        int MovingPipesFromScore,
        float MoveAmplitude)
    {
        public static readonly DifficultySettings Easy = new("Kolay", 175, 240, 150, 12, 250, 20, 30);
        public static readonly DifficultySettings Normal = new("Normal", 155, 225, 170, 15, 310, 10, 40);
        public static readonly DifficultySettings Hard = new("Zor", 138, 210, 200, 18, 370, 5, 50);

        public static DifficultySettings For(Difficulty difficulty) => difficulty switch
        {
            Difficulty.Easy => Easy,
            Difficulty.Hard => Hard,
            _ => Normal
        };
    }
}
