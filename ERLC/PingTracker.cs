using System;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;

namespace ERLC
{
    public static class PingTracker
    {
        private static readonly Regex ConnectionAcceptedRegex = new(
            @"Connection accepted from (\d{1,3}(?:\.\d{1,3}){3})\|",
            RegexOptions.Compiled);

        private static readonly Regex UdmuxRegex = new(
            @"UDMUX (?:server |Address = )(\d{1,3}(?:\.\d{1,3}){3})",
            RegexOptions.Compiled);

        public static int CurrentPingMs { get; private set; } = 50;
        public static string LastServerIp { get; private set; } = "Unknown";
        public static bool IsManualOverride { get; private set; } = false;
        public static string StatusText => IsManualOverride
            ? $"{CurrentPingMs} ms (Manual)"
            : (LastServerIp != "Unknown" ? $"{CurrentPingMs} ms (Auto: {LastServerIp})" : $"{CurrentPingMs} ms (Default)");

        public static void SetManualPing(int pingMs)
        {
            CurrentPingMs = Math.Clamp(pingMs, 0, 1000);
            IsManualOverride = true;
        }

        public static void ClearManualOverride()
        {
            IsManualOverride = false;
            RefreshPing();
        }

        /// <summary>
        /// Reads the latest Roblox log file to find the active game server IP and measures RTT ping.
        /// </summary>
        public static int RefreshPing()
        {
            if (IsManualOverride)
                return CurrentPingMs;

            string? serverIp = GetLatestRobloxServerIp();
            if (string.IsNullOrEmpty(serverIp))
                return CurrentPingMs;

            LastServerIp = serverIp;
            int? measured = MeasurePingMs(serverIp, samples: 3);
            if (measured.HasValue)
            {
                CurrentPingMs = Math.Clamp(measured.Value, 1, 1000);
            }

            return CurrentPingMs;
        }

        private static string? GetLatestRobloxServerIp()
        {
            try
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string logsDir = Path.Combine(localAppData, "Roblox", "logs");

                if (!Directory.Exists(logsDir))
                    return null;

                var logFiles = Directory.GetFiles(logsDir, "*.log")
                    .OrderByDescending(File.GetLastWriteTimeUtc)
                    .Take(3);

                foreach (string logPath in logFiles)
                {
                    string? ip = ExtractLastServerIpFromLog(logPath);
                    if (!string.IsNullOrEmpty(ip))
                        return ip;
                }
            }
            catch
            {
                // Ignore log read errors and keep fallback ping
            }

            return null;
        }

        private static string? ExtractLastServerIpFromLog(string filePath)
        {
            string? lastIp = null;

            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(fs);

            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                Match m = ConnectionAcceptedRegex.Match(line);
                if (m.Success)
                {
                    lastIp = m.Groups[1].Value;
                    continue;
                }

                Match u = UdmuxRegex.Match(line);
                if (u.Success)
                {
                    lastIp = u.Groups[1].Value;
                }
            }

            return lastIp;
        }

        private static int? MeasurePingMs(string ipAddress, int samples = 3)
        {
            using var pinger = new Ping();
            long total = 0;
            int count = 0;

            for (int i = 0; i < samples; i++)
            {
                try
                {
                    PingReply reply = pinger.Send(ipAddress, 500);
                    if (reply.Status == IPStatus.Success)
                    {
                        total += reply.RoundtripTime;
                        count++;
                    }
                }
                catch
                {
                    // Server may block ICMP
                }
            }

            return count > 0 ? (int)(total / count) : null;
        }
    }
}
