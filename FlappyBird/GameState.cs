namespace FlappyBird
{
    /// <summary>Oyunun içinde bulunabileceği durumlar.</summary>
    public enum GameState
    {
        Ready,    // başlamayı bekliyor (kuş yerinde süzülür)
        Playing,  // oynanıyor
        Dying,    // boruya çarptı, kuş yere düşüyor
        GameOver  // oyun bitti, sonuç paneli gösteriliyor
    }

    /// <summary>Oyunun çalınmasını istediği ses. Oyun sesi kendisi çalmaz; form bu olayı dinler.</summary>
    public enum GameSound
    {
        Flap,
        Score,
        Hit,
        Die,
        LevelUp
    }

    /// <summary>Oyun sonunda skora göre kazanılan madalya.</summary>
    public enum Medal
    {
        None,
        Bronze,
        Silver,
        Gold,
        Platinum
    }

    public static class MedalRules
    {
        /// <summary>Skora göre madalya: 10 bronz, 20 gümüş, 30 altın, 40 ve üstü platin.</summary>
        public static Medal For(int score) => score switch
        {
            >= 40 => Medal.Platinum,
            >= 30 => Medal.Gold,
            >= 20 => Medal.Silver,
            >= 10 => Medal.Bronze,
            _ => Medal.None
        };

        public static string DisplayName(Medal medal) => medal switch
        {
            Medal.Bronze => "Bronz",
            Medal.Silver => "Gümüş",
            Medal.Gold => "Altın",
            Medal.Platinum => "Platin",
            _ => "Yok"
        };
    }
}
