namespace InflueConnect.Creators.Domain.Validation;

internal static partial class GraphemeCounter
{
    private const int BreakMask = 15;
    private const int IndicMask = 48;
    private const int IndicConsonant = 16;
    private const int IndicExtend = 32;
    private const int IndicLinker = 48;
    private const int ExtendedPictographic = 64;

    private enum Break
    {
        Other, CR, LF, Control, Extend, ZWJ, RegionalIndicator, Prepend, SpacingMark, L, V, T, LV, LVT
    }

    // UAX #29 extended grapheme boundaries, pinned to the same Unicode data as the web counter.
    public static int Count(string text)
    {
        var count = 0;
        var previous = Break.Control;
        var oddRegionalRun = false;
        var pictographPrefix = false;
        var afterEmojiJoiner = false;
        var indicSequence = 0;

        foreach (var rune in text.EnumerateRunes())
        {
            var properties = ReadProperties(rune.Value);
            var current = (Break)(properties & BreakMask);
            var indic = properties & IndicMask;
            var pictograph = (properties & ExtendedPictographic) != 0;
            var joinsPrevious = (indicSequence == IndicLinker && indic == IndicConsonant)
                || (afterEmojiJoiner && pictograph)
                || (oddRegionalRun && current == Break.RegionalIndicator);

            if (HasBoundary(previous, current, joinsPrevious))
            {
                count++;
            }

            indicSequence = indic switch
            {
                IndicConsonant => IndicConsonant,
                IndicLinker when indicSequence != 0 => IndicLinker,
                IndicExtend => indicSequence,
                _ => 0
            };
            afterEmojiJoiner = pictographPrefix && current == Break.ZWJ;
            pictographPrefix = pictograph || (pictographPrefix && current == Break.Extend);
            oddRegionalRun = current == Break.RegionalIndicator && !oddRegionalRun;
            previous = current;
        }

        return count;
    }

    private static bool HasBoundary(Break previous, Break current, bool joinsPrevious)
    {
        // Rule order matters, especially controls before combining marks.
        if (previous == Break.CR && current == Break.LF) return false;
        if (IsControl(previous) || IsControl(current)) return true;
        if (previous == Break.L && current is Break.L or Break.V or Break.LV or Break.LVT) return false;
        if (previous is Break.LV or Break.V && current is Break.V or Break.T) return false;
        if (previous is Break.LVT or Break.T && current == Break.T) return false;
        if (current is Break.Extend or Break.ZWJ or Break.SpacingMark || previous == Break.Prepend) return false;
        return !joinsPrevious;
    }

    private static bool IsControl(Break value) => value is Break.CR or Break.LF or Break.Control;

    private static int ReadProperties(int codePoint)
    {
        if (codePoint is >= 0xAC00 and <= 0xD7A3)
        {
            return (codePoint - 0xAC00) % 28 == 0 ? (int)Break.LV : (int)Break.LVT;
        }

        var low = 0;
        var high = Properties.Length / 3 - 1;
        while (low <= high)
        {
            var middle = (low + high) / 2;
            var offset = middle * 3;
            if (codePoint < Properties[offset]) high = middle - 1;
            else if (codePoint > Properties[offset + 1]) low = middle + 1;
            else return Properties[offset + 2];
        }

        return 0;
    }
}
