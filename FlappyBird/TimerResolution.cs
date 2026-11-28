using System.Runtime.InteropServices;

namespace FlappyBird
{
    /// <summary>
    /// Windows'un zamanlayıcı çözünürlüğünü geçici olarak 1 ms'ye indirir.
    /// Varsayılan çözünürlük yaklaşık 15,6 ms olduğu için WinForms Timer en fazla ~64 kare/saniye verir;
    /// bu ayarla oyun ~100 kare/saniyeye çıkar ve hareket daha akıcı görünür.
    /// Oyun kapanırken End() ile eski hâline döndürülür.
    /// </summary>
    internal static class TimerResolution
    {
        [DllImport("winmm.dll")]
        private static extern uint timeBeginPeriod(uint milliseconds);

        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint milliseconds);

        private static bool _active;

        public static void Begin()
        {
            try
            {
                _active = timeBeginPeriod(1) == 0;
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                _active = false; // ayar yapılamazsa oyun yine çalışır, sadece biraz daha az akıcı olur
            }
        }

        public static void End()
        {
            if (!_active) return;
            _active = false;

            try
            {
                timeEndPeriod(1);
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
            }
        }
    }
}
