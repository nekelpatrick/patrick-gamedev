using System;
using System.Globalization;

namespace PatrickGamedev.Core
{
    public static class CommandLine
    {
        private static string[] _args;

        private static string[] Args => _args ?? (_args = Environment.GetCommandLineArgs());

        public static bool Has(string name)
        {
            return Has(Args, name);
        }

        public static string Value(string name)
        {
            return Value(Args, name);
        }

        public static float Float(string name, float fallback)
        {
            return Float(Args, name, fallback);
        }

        public static int Int(string name, int fallback)
        {
            return Int(Args, name, fallback);
        }

        public static bool Has(string[] args, string name)
        {
            for (var i = 0; i < args.Length; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public static string Value(string[] args, string name)
        {
            for (var i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    var value = args[i + 1].Trim('"');
                    return IsFlag(value) ? null : value;
                }
            }
            return null;
        }

        public static bool IsFlag(string text)
        {
            if (string.IsNullOrEmpty(text) || text[0] != '-' || text.Length < 2)
            {
                return false;
            }
            return !double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
        }

        public static float Float(string[] args, string name, float fallback)
        {
            return float.TryParse(Value(args, name), NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && !float.IsNaN(value) && !float.IsInfinity(value) ? value : fallback;
        }

        public static int Int(string[] args, string name, int fallback)
        {
            return int.TryParse(Value(args, name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : fallback;
        }
    }
}
