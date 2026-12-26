using System.Drawing;
using System.Runtime.InteropServices;
using Microsoft.Win32;

#pragma warning disable CA1416

namespace ERLC
{
    public static class Screen
    {
        private const int DesktopHorzres = 118;
        private const int DesktopVertres = 117;

        public static int ScreenWidth;
        public static int ScreenHeight;

        private static readonly object _captureLock = new();
        private static readonly FastScreenCapture _pixelCapture;
        private static readonly FastScreenCapture _fullScreenCapture;
        private static FastScreenCapture? _regionCapture;

        [DllImport("user32.dll")]
        static extern IntPtr GetDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        static extern IntPtr GetDesktopWindow();

        [DllImport("user32.dll")]
        static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [DllImport("gdi32.dll", EntryPoint = "GetDeviceCaps")]
        static extern int GetDeviceCaps(IntPtr hdc, int nIndex);

        static Screen()
        {
            IntPtr desktopWnd = GetDesktopWindow();
            IntPtr desktopDc = GetDC(desktopWnd);
            try
            {
                ScreenWidth = GetDeviceCaps(desktopDc, DesktopHorzres);
                ScreenHeight = GetDeviceCaps(desktopDc, DesktopVertres);
            }
            finally
            {
                ReleaseDC(desktopWnd, desktopDc);
            }

            _pixelCapture = new FastScreenCapture(1, 1);
            _fullScreenCapture = new FastScreenCapture(ScreenWidth, ScreenHeight);
        }

        public static Bitmap TakeScreenshot()
        {
            Bitmap nBitmap = new Bitmap(ScreenWidth, ScreenHeight);
            using Graphics g = Graphics.FromImage(nBitmap);
            g.CopyFromScreen(0, 0, 0, 0, nBitmap.Size);
            return nBitmap;
        }

        public static (int, int) LocateColor(Color color, int tolerance = 0)
        {
            byte targetR = color.R;
            byte targetG = color.G;
            byte targetB = color.B;

            lock (_captureLock)
            {
                _fullScreenCapture.Capture(0, 0);
                byte[] buf = _fullScreenCapture.Buffer;
                int width = _fullScreenCapture.Width;
                int height = _fullScreenCapture.Height;

                for (int y = 0; y < height; y++)
                {
                    int rowOffset = y * width * 4;
                    for (int x = 0; x < width; x++)
                    {
                        int idx = rowOffset + (x * 4);
                        byte b = buf[idx];
                        byte g = buf[idx + 1];
                        byte r = buf[idx + 2];

                        if (Math.Abs(r - targetR) <= tolerance &&
                            Math.Abs(g - targetG) <= tolerance &&
                            Math.Abs(b - targetB) <= tolerance)
                        {
                            return (x, y);
                        }
                    }
                }
            }

            return (0, 0);
        }

        public static (int, int) FindColorInArea(Color color1, Color color2, int tolerance, int fromX, int toX, int fromY, int toY)
        {
            fromX = Math.Clamp(fromX, 0, ScreenWidth);
            toX = Math.Clamp(toX, 0, ScreenWidth);
            fromY = Math.Clamp(fromY, 0, ScreenHeight);
            toY = Math.Clamp(toY, 0, ScreenHeight);

            int width = toX - fromX;
            int height = toY - fromY;
            if (width <= 0 || height <= 0)
                return (0, 0);

            byte r1 = color1.R, g1 = color1.G, b1 = color1.B;
            byte r2 = color2.R, g2 = color2.G, b2 = color2.B;

            lock (_captureLock)
            {
                if (_regionCapture == null)
                    _regionCapture = new FastScreenCapture(width, height);
                else
                    _regionCapture.EnsureSize(width, height);

                _regionCapture.Capture(fromX, fromY);
                byte[] buf = _regionCapture.Buffer;

                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        int idx = (y * width + x) * 4;
                        byte b = buf[idx];
                        byte g = buf[idx + 1];
                        byte r = buf[idx + 2];

                        if ((Math.Abs(r - r1) <= tolerance && Math.Abs(g - g1) <= tolerance && Math.Abs(b - b1) <= tolerance) ||
                            (Math.Abs(r - r2) <= tolerance && Math.Abs(g - g2) <= tolerance && Math.Abs(b - b2) <= tolerance))
                        {
                            return (fromX + x, fromY + y);
                        }
                    }
                }
            }

            return (0, 0);
        }

        public static Color GetHighestColorInArea(int fromX, int toX, int fromY, int toY)
        {
            fromX = Math.Clamp(fromX, 0, ScreenWidth);
            toX = Math.Clamp(toX, 0, ScreenWidth);
            fromY = Math.Clamp(fromY, 0, ScreenHeight);
            toY = Math.Clamp(toY, 0, ScreenHeight);

            int width = toX - fromX;
            int height = toY - fromY;
            if (width <= 0 || height <= 0)
                return Color.Black;

            byte maxR = 0, maxG = 0, maxB = 0;

            lock (_captureLock)
            {
                if (_regionCapture == null)
                    _regionCapture = new FastScreenCapture(width, height);
                else
                    _regionCapture.EnsureSize(width, height);

                _regionCapture.Capture(fromX, fromY);
                byte[] buf = _regionCapture.Buffer;

                for (int x = 0; x < width; x++)
                {
                    for (int y = 0; y < height; y++)
                    {
                        int idx = (y * width + x) * 4;
                        byte b = buf[idx];
                        byte g = buf[idx + 1];
                        byte r = buf[idx + 2];

                        if (r > maxR && g > maxG && b > maxB)
                        {
                            maxR = r;
                            maxG = g;
                            maxB = b;
                        }
                    }
                }
            }

            return Color.FromArgb(255, maxR, maxG, maxB);
        }

        public static Color GetColorAtPixel(int x, int y)
        {
            lock (_captureLock)
            {
                _pixelCapture.Capture(x, y);
                var (r, g, b) = _pixelCapture.GetPixelFast(0, 0);
                return Color.FromArgb(255, r, g, b);
            }
        }

        public static bool AreColorsClose(Color color1, Color color2, int maxDiff)
        {
            return Math.Abs(color1.R - color2.R) <= maxDiff &&
                   Math.Abs(color1.G - color2.G) <= maxDiff &&
                   Math.Abs(color1.B - color2.B) <= maxDiff;
        }

        public static double GetScale()
        {
            try
            {
                var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Desktop\WindowMetrics");

                if (key != null)
                {
                    object? scaleValue = key.GetValue("AppliedDPI");
                    if (scaleValue != null)
                    {
                        int dpi = Convert.ToInt32(scaleValue);
                        double scale = 1;
                        if (dpi != 96)
                        {
                            scale = (dpi / 96f);
                        }

                        return scale;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
            }

            return 1;
        }

        // Default values are set for the Scale & Layout Setting (100%)
        public static double SystemScaleMultiplier = Screen.GetScale();
    }
}
