using System.Drawing;

namespace ERLC.Robberies;
public class LockPicking
{
    private const int StartTime = 1;
    private static Color LineColor = ColorTranslator.FromHtml("#FFC903");

    public static void StartProcess()
    {
        int pingMs = PingTracker.RefreshPing();
        int postClickDelay = 110 + Math.Clamp(pingMs, 0, 250);

        Console.WriteLine($"i ~ Starting process in {StartTime} (Ping: {PingTracker.StatusText}, Delay: {postClickDelay}ms)");
        Roblox.FocusRoblox();

        Thread.Sleep(StartTime * 1000);

        int barSizeOffset = (int)Math.Floor(83 * Screen.SystemScaleMultiplier);

        var (linePosX, linePosY) = Screen.LocateColor(LineColor, 0);
        if (linePosX == 0 && linePosY == 0)
        {
            Console.WriteLine("! ~ LockPicking line could not be found!");
            return;
        }

        Console.WriteLine($"i ~ Found Line at {linePosX}, {linePosY}");

        // Capture a single 1x15 vertical strip per frame covering both (linePosY - 4) and (linePosY + 10)
        using var stripCapture = new FastScreenCapture(1, 15);

        for (int rectI = 1; rectI < 7; rectI++)
        {
            int x = linePosX + (barSizeOffset * rectI);

            while (true)
            {
                stripCapture.Capture(x, linePosY - 4);
                var (r2, g2, b2) = stripCapture.GetPixelFast(0, 0);   // linePosY - 4
                var (r1, g1, b1) = stripCapture.GetPixelFast(0, 14);  // linePosY + 10

                if (r1 > 140 && g1 > 140 && b1 > 140 &&
                    r2 > 140 && g2 > 140 && b2 > 140)
                {
                    Mouse.LeftClick();
                    Mouse.SetMousePos(x, linePosY);
                    Console.WriteLine("Switching to next bar");

                    Thread.Sleep(postClickDelay);
                    break;
                }
            }
        }

        Console.WriteLine("i ~ Robbing Finished!");
    }
}
