using System;
using System.Globalization;

namespace PatrickGamedev.Core
{
    public sealed class IntStrings
    {
        private readonly string[] _strings;
        private readonly string _underflowText;
        private readonly string _overflowText;

        public IntStrings(string format, int count, string underflowText, string overflowText)
            : this(Build(format, count), underflowText, overflowText)
        {
        }

        private IntStrings(string[] strings, string underflowText, string overflowText)
        {
            if (underflowText == null)
            {
                throw new ArgumentNullException(nameof(underflowText));
            }
            if (overflowText == null)
            {
                throw new ArgumentNullException(nameof(overflowText));
            }
            _strings = strings;
            _underflowText = underflowText;
            _overflowText = overflowText;
        }

        public int Count => _strings.Length;

        public static IntStrings Clamped(string format, int count)
        {
            var strings = Build(format, count);
            return new IntStrings(strings, strings[0], strings[strings.Length - 1]);
        }

        public string Of(int value)
        {
            if (value < 0)
            {
                return _underflowText;
            }
            return value < _strings.Length ? _strings[value] : _overflowText;
        }

        private static string[] Build(string format, int count)
        {
            if (format == null)
            {
                throw new ArgumentNullException(nameof(format));
            }
            if (count < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(count), "The table needs at least one entry.");
            }
            var strings = new string[count];
            var culture = CultureInfo.InvariantCulture;
            for (var i = 0; i < count; i++)
            {
                strings[i] = string.Format(culture, format, i);
            }
            return strings;
        }
    }
}
