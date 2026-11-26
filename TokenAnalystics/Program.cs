using Microsoft.ML.Tokenizers;

namespace TokenAnalystics;

partial class Program
{

    static void Main()
    {
        IEnumerable<Pair> tests = Data.LoadTests();
        Tokenizer legacyTokenizer = TiktokenTokenizer.CreateForModel("gpt-4");   // cl100k_base
        Tokenizer modernTokenizer = TiktokenTokenizer.CreateForModel("gpt-4o");  // o200k_base - note the difference with the model name, but the tokenizer is the same as gpt-4o-mini

        int totalOrigModern = 0, totalOptModern = 0;

        foreach (var test in tests)
        {
            int origLegacy = legacyTokenizer.CountTokens(test.Original);
            int optLegacy = legacyTokenizer.CountTokens(test.Optimized);

            int origModern = modernTokenizer.CountTokens(test.Original);
            int optModern = modernTokenizer.CountTokens(test.Optimized);

            totalOrigModern += origModern;
            totalOptModern += optModern;

            int savedModern = origModern - optModern;
            double pctModern = origModern > 0 ? ((double)savedModern / origModern) * 100 : 0;
            double pctLegacy = origLegacy > 0 ? ((double)(origLegacy - optLegacy) / origLegacy) * 100 : 0;

            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("==================================================");
            Console.WriteLine($"      {test.TestTitle}");
            Console.WriteLine("==================================================");
            if (!string.IsNullOrEmpty(test.Explanation))
            {
                Console.WriteLine($"Explanation:\n{test.Explanation.FormatString("\n", 55)}\n");
            }
            Console.ResetColor();

            if (origModern > 0 && origLegacy > 0)
                Console.WriteLine($"{test.OriginalDescriptor} (gpt-4o / gpt-4):  {origModern} / {origLegacy}");
            
            if (optModern > 0 && optLegacy > 0)
                Console.WriteLine($"{test.ComparedToDescriptor} (gpt-4o / gpt-4): {optModern} / {optLegacy}");

            Console.ForegroundColor = ConsoleColor.Green;

            if (optModern > 0 && optLegacy > 0)
                Console.WriteLine($"\nTokens Saved (gpt-4o):           {savedModern}");

            if (optModern > 0)
                Console.WriteLine($"Context Reduction (gpt-4o):      {pctModern:F2}% (vs {pctLegacy:F2}% on gpt-4)");
            Console.ResetColor();
            Console.WriteLine();
        }

        int totalSaved = totalOrigModern - totalOptModern;
        double totalPct = totalOrigModern > 0 ? ((double)totalSaved / totalOrigModern) * 100 : 0;
        Console.WriteLine($"OVERALL (gpt-4o): {totalOrigModern} -> {totalOptModern} tokens (-{totalSaved} | {totalPct:F2}%)");
    }

}

