using System.Drawing;

#pragma warning disable CA1416

namespace ERLC.Robberies;
public class ATM
{
    private const int StartTime = 2;

    private static Color BorderColor = ColorTranslator.FromHtml("#1B2A35");

    static int borderSizeX = (int)(822 * Screen.SystemScaleMultiplier);
    static int borderSizeY = (int)(548 * Screen.SystemScaleMultiplier);

    private static int centerX = 0, centerY = 0;
    private static int borderX = 0, borderY = 0;

    private static Color GetColorToFind()
    {
        int fromX = (centerX) + (int)(10 * Screen.SystemScaleMultiplier);
        int toX = fromX + (int)(210 * Screen.SystemScaleMultiplier);
        int fromY = borderY + (int)(80 * Screen.SystemScaleMultiplier);
        int toY = borderY + (int)(100 * Screen.SystemScaleMultiplier);

        return Screen.GetHighestColorInArea(fromX, toX, fromY, toY);
    }

    public static void StartProcess()
    {
        int pingMs = PingTracker.RefreshPing();
        int switchDelay = 500 + Math.Clamp(pingMs, 0, 300);

        Console.WriteLine($"i ~ Starting process in {StartTime} (Ping: {PingTracker.StatusText}, Switch Delay: {switchDelay}ms)");
        Roblox.FocusRoblox();

        Thread.Sleep(StartTime * 1000);

        (borderX, borderY) = Screen.LocateColor(BorderColor);
        if (borderX == 0 && borderY == 0)
        {
            Console.WriteLine("! ~ Could not find ATM Firewall's Frame!");
            Thread.Sleep(1000);
            return;
        }

        centerX = borderX + (borderSizeX / 2);
        centerY = borderY + (borderSizeY / 2);

        // Dimension of the frame with the codes
        int fromX = borderX + 82;
        int toX   = (borderX + borderSizeX) - 84;

        int fromY = centerY - 128;
        int toY   = (borderY + borderSizeY) - 73;

        while (true)
        {
            try
            {
                (borderX, borderY) = Screen.LocateColor(BorderColor);

                if (borderX == 0 && borderY == 0)
                {
                    Console.WriteLine("! ~ Could not find ATM Firewall's Frame!");
                    Thread.Sleep(1000);
                    break;
                }

                Color colorToFind = GetColorToFind();
                var (foundColorPosX, foundColorPosY) = Screen.FindColorInArea(
                    colorToFind, colorToFind,
                    2,
                    fromX, toX,
                    fromY, toY
                );

                if (foundColorPosX == 0 && foundColorPosY == 0)
                {
                    Console.WriteLine("! ~ Could not find Color position in ATM's Firewall Frame!");
                    break;
                }

                Console.WriteLine($"i ~ Color to detect : {colorToFind.R},{colorToFind.G},{colorToFind.B}");
                Mouse.SetMousePos(foundColorPosX, foundColorPosY);

                while (true)
                {
                    Color textColor = Screen.GetColorAtPixel(foundColorPosX, foundColorPosY);

                    if (!Screen.AreColorsClose(textColor, colorToFind, 5))
                    {
                        Mouse.LeftClick();
                        Console.WriteLine("i ~ Clicked...");
                        break;
                    }
                }

                Console.WriteLine($"i ~ Switching to the new Color in {switchDelay}ms...");
                Thread.Sleep(switchDelay);
            }
            catch (ArgumentOutOfRangeException Ex)
            {
                Console.WriteLine($"! ~ Exception during automation: {Ex.Message}\n\nDid you select the correct minigame?");
                return;
            }
        }

        Console.WriteLine("i ~ Robbing Finished!");
    }
}
