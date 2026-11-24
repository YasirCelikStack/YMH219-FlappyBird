namespace FlappyBird
{
    /// <summary>
    /// Oyunun çizildiği panel. Çift tamponlama (double buffering) açık olduğu için
    /// her karede yeniden çizilirken ekran titremez.
    /// </summary>
    public class GameCanvas : Panel
    {
        public GameCanvas()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint |
                     ControlStyles.OptimizedDoubleBuffer, true);
            UpdateStyles();
        }
    }
}
