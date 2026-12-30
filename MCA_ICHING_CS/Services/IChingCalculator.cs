/*
 * Project : MCA MISTIC (MCA_ICHING_CS)
 * File    : IChingCalculator.cs
 * Version : 01.01.141
 * Purpose : Pure King Wen iChing hexagram & trigram calculator (lines 1..6, values 6/7/8/9).
 */
namespace MCA_ICHING_CS.Services
{
    public static class IChingCalculator
    {
        public sealed record TrigramInfo(int Bits, string Symbol, string Pinyin, string NameEn, string NameNl);

        public sealed record HexagramOutcome(
            int[] Lines,
            int PrimaryNumber,
            TrigramInfo LowerTrigram,
            TrigramInfo UpperTrigram,
            int[] ChangingLines,
            int? FutureNumber,
            TrigramInfo? FutureLowerTrigram,
            TrigramInfo? FutureUpperTrigram);

        // Bit encoding (bottom=bit0, middle=bit1, top=bit2): Yang=1, Yin=0
        private static readonly IReadOnlyDictionary<int, TrigramInfo> Trigrams = new Dictionary<int, TrigramInfo>
        {
            [7] = new(7, "☰", "Qián", "Heaven",   "Hemel"),   // 111
            [3] = new(3, "☱", "Duì",  "Lake",     "Meer"),    // bottom=1, mid=1, top=0 -> 1 + 2 + 0 = 3
            [5] = new(5, "☲", "Lí",   "Fire",     "Vuur"),    // bottom=1, mid=0, top=1 -> 1 + 0 + 4 = 5
            [1] = new(1, "☳", "Zhèn", "Thunder",  "Donder"),  // bottom=1, mid=0, top=0 -> 1
            [6] = new(6, "☴", "Xùn",  "Wind",     "Wind"),    // bottom=0, mid=1, top=1 -> 0 + 2 + 4 = 6
            [2] = new(2, "☵", "Kǎn",  "Water",    "Water"),   // bottom=0, mid=1, top=0 -> 2
            [4] = new(4, "☶", "Gèn",  "Mountain", "Berg"),    // bottom=0, mid=0, top=1 -> 4
            [0] = new(0, "☷", "Kūn",  "Earth",    "Aarde"),   // 000
        };

        // King Wen matrix indexed by [upperBits, lowerBits] (bits 0..7 as defined above)
        private static readonly int[,] KingWenTable = new int[8, 8]
        {
            // lower: 0(Kun) 1(Zhen) 2(Kan) 3(Dui) 4(Gen) 5(Li) 6(Xun) 7(Qian)
            /* 0 Kun  */ {  2, 24,  7, 19, 15, 36, 46, 11 },
            /* 1 Zhen */ { 16, 51, 40, 54, 62, 55, 32, 34 },
            /* 2 Kan  */ {  8,  3, 29, 60, 39, 63, 48,  5 },
            /* 3 Dui  */ { 45, 17, 47, 58, 31, 49, 28, 43 },
            /* 4 Gen  */ { 23, 27,  4, 41, 52, 22, 18, 26 },
            /* 5 Li   */ { 35, 21, 64, 38, 56, 30, 50, 14 },
            /* 6 Xun  */ { 20, 42, 59, 61, 53, 37, 57,  9 },
            /* 7 Qian */ { 12, 25,  6, 10, 33, 13, 44,  1 },
        };

        public static HexagramOutcome? Evaluate(int[] lines)
        {
            if (lines == null || lines.Length != 6)
            {
                return null;
            }

            foreach (int v in lines)
            {
                if (v < 6 || v > 9)
                {
                    return null;
                }
            }

            static int ToYangBit(int val) => (val == 7 || val == 9) ? 1 : 0;
            static int ToFutureYangBit(int val) => val switch
            {
                6 => 1, // Changing Yin -> Yang
                7 => 1,
                8 => 0,
                9 => 0, // Changing Yang -> Yin
                _ => 0
            };

            int lowerBits = ToYangBit(lines[0]) + (ToYangBit(lines[1]) << 1) + (ToYangBit(lines[2]) << 2);
            int upperBits = ToYangBit(lines[3]) + (ToYangBit(lines[4]) << 1) + (ToYangBit(lines[5]) << 2);
            int primary = KingWenTable[upperBits, lowerBits];

            var changing = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                if (lines[i] == 6 || lines[i] == 9)
                {
                    changing.Add(i + 1);
                }
            }

            int? futureNum = null;
            TrigramInfo? futureLower = null;
            TrigramInfo? futureUpper = null;

            if (changing.Count > 0)
            {
                int fLower = ToFutureYangBit(lines[0]) + (ToFutureYangBit(lines[1]) << 1) + (ToFutureYangBit(lines[2]) << 2);
                int fUpper = ToFutureYangBit(lines[3]) + (ToFutureYangBit(lines[4]) << 1) + (ToFutureYangBit(lines[5]) << 2);
                futureNum = KingWenTable[fUpper, fLower];
                futureLower = Trigrams[fLower];
                futureUpper = Trigrams[fUpper];
            }

            return new HexagramOutcome(
                lines,
                primary,
                Trigrams[lowerBits],
                Trigrams[upperBits],
                changing.ToArray(),
                futureNum,
                futureLower,
                futureUpper);
        }
    }
}