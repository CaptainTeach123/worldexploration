#nullable enable
using System;
using System.Globalization;

namespace LongNight.Session
{
    /// <summary>What a player types to find a host: "192.168.0.5", "example.org:9000" or "[::1]:9000".</summary>
    public readonly struct ServerAddress
    {
        public readonly string Host;
        public readonly int Port;

        public ServerAddress(string host, int port) { Host = host; Port = port; }

        public static bool TryParse(string? text, out ServerAddress address)
        {
            address = default;
            text = (text ?? "").Trim();
            int scheme = text.IndexOf("://", StringComparison.Ordinal);
            if (scheme >= 0) text = text.Substring(scheme + 3);
            text = text.TrimEnd('/');
            if (text.Length == 0) return false;
            string host = text;
            string? port = null;
            if (text[0] == '[')
            {
                int close = text.IndexOf(']');
                if (close < 0) return false;
                host = text.Substring(1, close - 1);
                if (close + 1 < text.Length) { if (text[close + 1] != ':') return false; port = text.Substring(close + 2); }
            }
            else
            {
                int colon = text.IndexOf(':');
                // More than one colon is an IPv6 address without a port.
                if (colon >= 0 && colon == text.LastIndexOf(':')) { host = text.Substring(0, colon); port = text.Substring(colon + 1); }
            }
            int number = Pipe.DefaultPort;
            if (port != null && (!int.TryParse(port, NumberStyles.None, CultureInfo.InvariantCulture, out number) || number < 1 || number > 65535)) return false;
            if (Uri.CheckHostName(host) == UriHostNameType.Unknown) return false;
            address = new ServerAddress(host, number);
            return true;
        }

        public override string ToString() => Port == Pipe.DefaultPort ? Host : Host.Contains(":") ? $"[{Host}]:{Port}" : $"{Host}:{Port}";
    }
}
