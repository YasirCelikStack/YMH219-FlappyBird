namespace FlappyBird
{
    /// <summary>
    /// Her zorluk seviyesinin en yüksek skorunu uygulamanın klasöründeki highscore.txt dosyasında saklar.
    /// Dosya biçimi (satır başına bir zorluk):
    ///   Easy=12
    ///   Normal=25
    /// Eski sürümün tek sayılık dosyası da okunur (Normal rekoru sayılır).
    /// Dosya yoksa veya okunamazsa rekorlar 0 kabul edilir; oyun çökmez.
    /// </summary>
    public class HighScoreStore
    {
        private readonly string _filePath;
        private readonly Dictionary<Difficulty, int> _scores = new();

        public HighScoreStore(string? filePath = null)
        {
            _filePath = filePath ?? Path.Combine(AppContext.BaseDirectory, "highscore.txt");
            Load();
        }

        public int Get(Difficulty difficulty) => _scores.TryGetValue(difficulty, out int score) ? score : 0;

        /// <summary>Rekoru günceller ve dosyaya yazar. Başarılıysa true döner.</summary>
        public bool Save(Difficulty difficulty, int score)
        {
            _scores[difficulty] = score;

            try
            {
                var lines = _scores.Select(pair => $"{pair.Key}={pair.Value}");
                File.WriteAllLines(_filePath, lines);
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

        private void Load()
        {
            try
            {
                if (!File.Exists(_filePath)) return;

                foreach (string rawLine in File.ReadAllLines(_filePath))
                {
                    string line = rawLine.Trim();
                    int separator = line.IndexOf('=');

                    if (separator > 0)
                    {
                        string name = line[..separator];
                        string value = line[(separator + 1)..];

                        if (Enum.TryParse(name, ignoreCase: true, out Difficulty difficulty)
                            && Enum.IsDefined(difficulty)
                            && int.TryParse(value, out int score) && score >= 0)
                        {
                            _scores[difficulty] = score;
                        }
                    }
                    else if (int.TryParse(line, out int oldScore) && oldScore >= 0)
                    {
                        _scores[Difficulty.Normal] = oldScore; // eski sürümün dosyası
                    }
                }
            }
            catch (IOException)
            {
                // okunamadı: rekorlar 0 kalır
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
