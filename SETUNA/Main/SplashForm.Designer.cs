using System.Windows.Forms;

namespace SETUNA.Main
{
    partial class SplashForm
    {
        public readonly Timer SplashTimer = new Timer { Interval = 2200 };

        protected override void Dispose(bool disposing)
        {
            if (disposing) SplashTimer.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            ClientSize = new System.Drawing.Size(480, 220);
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
        }
    }
}
