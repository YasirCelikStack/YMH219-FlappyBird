namespace FlappyBird
{
    /// <summary>
    /// En yüksek skoru uygulamanın klasöründeki highscore.txt dosyasında saklar.
    /// Dosya yoksa veya okunamazsa rekor 0 kabul edilir; oyun çökmez.
    /// </summary>
    public class HighScoreStore
    {
        private readonly string _filePath = Path.Combine(AppContext.BaseDirectory, "highscore.txt");

        public int Load()
        {
            try
            {
                if (!File.Exists(_filePath)) return 0;

                string text = File.ReadAllText(_filePath).Trim();
                return int.TryParse(text, out int value) && value >= 0 ? value : 0;
            }
            catch (IOException)
            {
                return 0;
            }
            catch (UnauthorizedAccessException)
            {
                return 0;
            }
        }

        /// <summary>Rekoru dosyaya yazar. Başarılıysa true döner.</summary>
        public bool Save(int score)
        {
            try
            {
                File.WriteAllText(_filePath, score.ToString());
                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
