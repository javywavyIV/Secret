using System;
using System.Collections.Generic;
using System.Diagnostics;
using ERLC;
using ERLC.Robberies;

class Program
{
    static void Main(string[] args)
    {
        Console.Title = "ER:LC AutoRob Tool";
        Console.TreatControlCAsInput = false;

        if (!Roblox.IsRobloxRunning())
        {
            Console.WriteLine("i ~ Waiting for Roblox to open...");

            while (!Roblox.IsRobloxRunning())
            {
                Thread.Sleep(500);
            }
        }

        PingTracker.RefreshPing();

        while (true)
        {
            string startMessage = String.Join(Environment.NewLine,
                "\t// Choose a Robbery Method:",
                "\n\t\t[1] LockPick        [3] Auto ATM",
                "\t\t[2] Glass Cutting   [4] Car Crowbar",
                "\t\t[5] Exit            [6] Refresh / Set Ping",

                "\n\tDISCLAIMER: Use this tool responsibly and in accordance with ER:LC's terms of service.",
                "\tWe, the developers and contributors of this tool are not responsible",
                "\tfor any consequences resulting from the misuse of the tool.",

                "\n\tMake sure you downloaded the program from the original github link available below.",
                "\tThis program is free - if you bought it, you got scammed.",
                "\thttps://github.com/IceMinisterq/ERLC-Auto-Rob-Tool",

                "\n\t> Last Update: 16/03/24",
                "\t> Version    : 1.1.1 (Fast Capture + Ping Sync)",
                "\t> By Ketami & Liker",
                $"\t> Screen Scale Factor : {Screen.SystemScaleMultiplier}",
                $"\t> Active Ping         : {PingTracker.StatusText}"
            );

            Console.Clear();
            Console.Write(startMessage + "\n\n$ ~ Choice: ");

            string option = Console.ReadKey().KeyChar.ToString();
            Console.Write("\n\n");

            switch (option)
            {
                case "1":
                    LockPicking.StartProcess();
                    break;
                case "2":
                    GlassCutting.StartProcess();
                    break;
                case "3":
                    ATM.StartProcess();
                    break;
                case "4":
                    Crowbar.StartProcess();
                    break;
                case "5":
                    Environment.Exit(0);
                    break;
                case "6":
                    ConfigurePing();
                    continue;
                default:
                    Console.WriteLine("! ~ Choose a correct option!");
                    break;
            }

            Thread.Sleep(1500);
        }
    }

    static void ConfigurePing()
    {
        Console.WriteLine("i ~ Enter your ping in ms (or press Enter to auto-detect from Roblox logs):");
        Console.Write("$ ~ Ping (ms): ");
        string? input = Console.ReadLine()?.Trim();

        if (string.IsNullOrEmpty(input))
        {
            PingTracker.ClearManualOverride();
            Console.WriteLine($"i ~ Auto-detected ping: {PingTracker.StatusText}");
        }
        else if (int.TryParse(input, out int manualPing) && manualPing >= 0)
        {
            PingTracker.SetManualPing(manualPing);
            Console.WriteLine($"i ~ Manual ping set to: {PingTracker.StatusText}");
        }
        else
        {
            Console.WriteLine("! ~ Invalid number.");
        }

        Thread.Sleep(1000);
    }
}
