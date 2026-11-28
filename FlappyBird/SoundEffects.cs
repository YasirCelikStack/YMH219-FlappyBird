using System.Media;

namespace FlappyBird
{
    /// <summary>
    /// Oyunun ses efektleri. Ses dosyası kullanılmaz: her ses açılışta kodla (sinüs/üçgen dalga + gürültü)
    /// üretilir, bellekte WAV biçimine çevrilir ve SoundPlayer ile çalınır.
    /// Ses aygıtı yoksa veya bir hata olursa oyun çökmez, sadece sessiz çalışır.
    /// Not: SoundPlayer aynı anda tek ses çalar; yeni ses öncekini keser (kısa efektler için yeterli).
    /// </summary>
    public sealed class SoundEffects : IDisposable
    {
        private const int SampleRate = 22050; // saniyedeki örnek sayısı (efektler için yeterli kalite)

        private enum Wave { Sine, Triangle, Square }

        private readonly Dictionary<GameSound, SoundPlayer> _players = new();
        private readonly List<MemoryStream> _streams = new();

        public bool IsMuted { get; set; }

        /// <summary>Sesler hazırlanamadıysa veya çalınamıyorsa false.</summary>
        public bool IsAvailable { get; private set; } = true;

        public SoundEffects()
        {
            try
            {
                Register(GameSound.Flap, Tone(420, 760, 0.09f, Wave.Triangle, 0.35f));
                Register(GameSound.Score, Concat(
                    Tone(988, 988, 0.07f, Wave.Sine, 0.35f),
                    Tone(1319, 1319, 0.16f, Wave.Sine, 0.35f)));
                Register(GameSound.Hit, Mix(
                    Noise(0.14f, 0.55f),
                    Tone(160, 60, 0.14f, Wave.Square, 0.3f)));
                Register(GameSound.Die, Tone(620, 140, 0.45f, Wave.Triangle, 0.3f));
                Register(GameSound.LevelUp, Concat(
                    Tone(660, 660, 0.07f, Wave.Square, 0.18f),
                    Tone(880, 880, 0.07f, Wave.Square, 0.18f),
                    Tone(1100, 1100, 0.07f, Wave.Square, 0.18f),
                    Tone(1320, 1320, 0.18f, Wave.Square, 0.18f)));
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or TimeoutException)
            {
                IsAvailable = false;
            }
        }

        public void Play(GameSound sound)
        {
            if (IsMuted || !IsAvailable) return;
            if (!_players.TryGetValue(sound, out SoundPlayer? player)) return;

            try
            {
                player.Play(); // asenkron: oyunu bekletmez
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or System.ComponentModel.Win32Exception)
            {
                IsAvailable = false; // ses aygıtı yok: bundan sonra hiç deneme
            }
        }

        public void Dispose()
        {
            foreach (SoundPlayer player in _players.Values) player.Dispose();
            foreach (MemoryStream stream in _streams) stream.Dispose();
            _players.Clear();
            _streams.Clear();
        }

        // ---------- Ses üretimi ----------

        private void Register(GameSound sound, float[] samples)
        {
            var stream = new MemoryStream(ToWav(samples));
            _streams.Add(stream);

            var player = new SoundPlayer(stream);
            player.Load(); // WAV'ı şimdi hazırla: ilk çalışta gecikme olmasın
            _players[sound] = player;
        }

        /// <summary>
        /// Frekansı başlangıçtan bitişe kayan bir ton üretir (ör. 420 → 760 Hz: "vıııp" sesi).
        /// Zarf (envelope): çok kısa yükselme, sonra yumuşak sönme; böylece "tık" sesi olmaz.
        /// </summary>
        private static float[] Tone(float startHz, float endHz, float duration, Wave wave, float volume)
        {
            int count = (int)(SampleRate * duration);
            var samples = new float[count];
            double phase = 0;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float freq = startHz + (endHz - startHz) * t;
                phase += 2 * Math.PI * freq / SampleRate;

                double cycle = phase / (2 * Math.PI) % 1.0; // 0..1 arası dalga konumu
                float value = wave switch
                {
                    Wave.Sine => (float)Math.Sin(phase),
                    Wave.Triangle => (float)(4 * Math.Abs(cycle - 0.5) - 1),
                    _ => cycle < 0.5 ? 1f : -1f
                };

                samples[i] = value * volume * Envelope(t, count);
            }
            return samples;
        }

        /// <summary>Rastgele gürültü: çarpma "küt" sesi için.</summary>
        private static float[] Noise(float duration, float volume)
        {
            var random = new Random(42);
            int count = (int)(SampleRate * duration);
            var samples = new float[count];
            float smooth = 0;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                smooth += ((float)(random.NextDouble() * 2 - 1) - smooth) * 0.35f; // basit alçak geçiren filtre: daha boğuk
                samples[i] = smooth * volume * Envelope(t, count);
            }
            return samples;
        }

        private static float Envelope(float t, int count)
        {
            float attackSamples = SampleRate * 0.004f;
            float attack = Math.Min(1f, t * count / attackSamples);
            float release = (1f - t) * (1f - t);
            return attack * release;
        }

        private static float[] Concat(params float[][] parts) => parts.SelectMany(p => p).ToArray();

        private static float[] Mix(float[] a, float[] b)
        {
            var result = new float[Math.Max(a.Length, b.Length)];
            for (int i = 0; i < result.Length; i++)
            {
                float va = i < a.Length ? a[i] : 0;
                float vb = i < b.Length ? b[i] : 0;
                result[i] = Math.Clamp(va + vb, -1f, 1f);
            }
            return result;
        }

        /// <summary>Örnekleri 16 bit, tek kanallı (mono) PCM WAV dosyası baytlarına çevirir.</summary>
        private static byte[] ToWav(float[] samples)
        {
            const short channels = 1;
            const short bitsPerSample = 16;
            int dataSize = samples.Length * 2;

            using var stream = new MemoryStream(44 + dataSize);
            using var writer = new BinaryWriter(stream);

            // RIFF başlığı
            writer.Write("RIFF"u8.ToArray());
            writer.Write(36 + dataSize);
            writer.Write("WAVE"u8.ToArray());

            // "fmt " bölümü: ses biçimi bilgisi
            writer.Write("fmt "u8.ToArray());
            writer.Write(16);                                         // bölüm boyutu
            writer.Write((short)1);                                   // 1 = PCM (sıkıştırmasız)
            writer.Write(channels);
            writer.Write(SampleRate);
            writer.Write(SampleRate * channels * bitsPerSample / 8);  // saniyedeki bayt
            writer.Write((short)(channels * bitsPerSample / 8));      // örnek başına bayt
            writer.Write(bitsPerSample);

            // "data" bölümü: ses örnekleri
            writer.Write("data"u8.ToArray());
            writer.Write(dataSize);
            foreach (float sample in samples)
            {
                writer.Write((short)(Math.Clamp(sample, -1f, 1f) * short.MaxValue));
            }

            writer.Flush();
            return stream.ToArray();
        }
    }
}
