using System;
using System.Runtime.InteropServices;

namespace ERLC
{
    public sealed class FastScreenCapture : IDisposable
    {
        private const int SRCCOPY = 0x00CC0020;

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hwnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleBitmap(IntPtr hdc, int width, int height);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(
            IntPtr hdcDest, int xDest, int yDest, int width, int height,
            IntPtr hdcSrc, int xSrc, int ySrc, int rop);

        [StructLayout(LayoutKind.Sequential)]
        private struct BITMAPINFOHEADER
        {
            public uint biSize;
            public int biWidth;
            public int biHeight;
            public ushort biPlanes;
            public ushort biBitCount;
            public uint biCompression;
            public uint biSizeImage;
            public int biXPelsPerMeter;
            public int biYPelsPerMeter;
            public uint biClrUsed;
            public uint biClrImportant;
        }

        [DllImport("gdi32.dll")]
        private static extern int GetDIBits(
            IntPtr hdc, IntPtr hbmp, uint uStartScan, uint cScanLines,
            [Out] byte[] lpvBits, ref BITMAPINFOHEADER lpbmi, uint uUsage);

        private int _width;
        private int _height;
        private IntPtr _memDc;
        private IntPtr _hBitmap;
        private IntPtr _oldBitmap;
        private byte[] _buffer = Array.Empty<byte>();
        private BITMAPINFOHEADER _bmi;
        private bool _disposed;

        public int Width => _width;
        public int Height => _height;
        public byte[] Buffer => _buffer;

        public FastScreenCapture(int width, int height)
        {
            Allocate(width, height);
        }

        public void EnsureSize(int width, int height)
        {
            if (_width == width && _height == height)
                return;

            ReleaseResources();
            Allocate(width, height);
        }

        private void Allocate(int width, int height)
        {
            _width = Math.Max(1, width);
            _height = Math.Max(1, height);

            IntPtr screenDc = GetDC(IntPtr.Zero);
            try
            {
                _memDc = CreateCompatibleDC(screenDc);
                _hBitmap = CreateCompatibleBitmap(screenDc, _width, _height);
                _oldBitmap = SelectObject(_memDc, _hBitmap);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screenDc);
            }

            _buffer = new byte[_width * _height * 4];

            _bmi = new BITMAPINFOHEADER
            {
                biSize = (uint)Marshal.SizeOf<BITMAPINFOHEADER>(),
                biWidth = _width,
                biHeight = -_height, // Negative = top-down BGRA bitmap
                biPlanes = 1,
                biBitCount = 32,
                biCompression = 0 // BI_RGB
            };
        }

        public void Capture(int x, int y)
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            try
            {
                BitBlt(_memDc, 0, 0, _width, _height, screenDc, x, y, SRCCOPY);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screenDc);
            }

            GetDIBits(_memDc, _hBitmap, 0, (uint)_height, _buffer, ref _bmi, 0);
        }

        public (byte R, byte G, byte B) GetPixelFast(int x, int y)
        {
            int idx = (y * _width + x) * 4;
            return (_buffer[idx + 2], _buffer[idx + 1], _buffer[idx]);
        }

        private void ReleaseResources()
        {
            if (_memDc != IntPtr.Zero)
            {
                if (_oldBitmap != IntPtr.Zero)
                {
                    SelectObject(_memDc, _oldBitmap);
                    _oldBitmap = IntPtr.Zero;
                }
                if (_hBitmap != IntPtr.Zero)
                {
                    DeleteObject(_hBitmap);
                    _hBitmap = IntPtr.Zero;
                }
                DeleteDC(_memDc);
                _memDc = IntPtr.Zero;
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            ReleaseResources();
        }
    }
}
