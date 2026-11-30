namespace Day11;

class Program
{
    // Entry point
    static void Main(string[] args)
    {
        bool checkSamples = true;
        bool twoParts = true;
        int day = 11;
        int solvedPart = AdventOfCodeSupport.GetSolvedParts(day).Append(0).Max();
        var input = AdventOfCodeSupport.GetInput(day) ?? throw new Exception("Input not found.");

        // Run first part if all completed, or if none completed.
        if (solvedPart != 1 || !twoParts)
        {
            var result = RunPart(checkSamples, 1, day, input);
            if (result is { })
            {
                if (solvedPart < 1)
                {
                    AdventOfCodeSupport.SubmitAnswer(result, 1, day);
                }
            }
        }

        // Run second part if all completed, or first completed.
        if (twoParts && solvedPart != 0)
        {
            var result = RunPart(checkSamples, 2, day, input);
            if (result is { })
            {
                if (solvedPart < 2)
                {
                    AdventOfCodeSupport.SubmitAnswer(result, 2, day);
                }
            }
        }
    }

    // Run part helper
    private static string? RunPart(bool checkSamples, int part, int day, string input)
    {
        var inputLf = input.ReplaceLineEndings("\n").Trim();
        var inputLf2 = input.ReplaceLineEndings("\n");

        while (true)
        {
            var idx = inputLf2.LastIndexOf('\n');
            if (idx < 0) break;
            if (inputLf2.AsSpan(idx).Trim().Length == 0) inputLf2 = inputLf2[..idx];
            else break;
        }

        if (checkSamples)
        {
            var samples = AdventOfCodeSupport.GetSamples(part, day);
            foreach (var (sampleInput, sampleResult) in samples)
            {
                var sampleInputLf = sampleInput.ReplaceLineEndings("\n").Trim();
                var sampleInputLf2 = sampleInput.ReplaceLineEndings("\n");

                while (true)
                {
                    var idx = sampleInputLf2.LastIndexOf('\n');
                    if (idx < 0) break;
                    if (sampleInputLf2.AsSpan(idx).Trim().Length == 0) sampleInputLf2 = sampleInputLf2[..idx];
                    else break;
                }

                string? actual = null;
                try
                {
                    if (part == 1) actual = Part1(sampleInputLf, sampleInput, sampleInputLf2);
                    else if (part == 2) actual = Part2(sampleInputLf, sampleInput, sampleInputLf2);
                    else throw new ArgumentException("Invalid part number.");
                }
                catch (NotImplementedException)
                {
                    return null;
                }

                if (actual != sampleResult)
                {
                    Console.WriteLine($"Failed on sample input {sampleInput}\nActual:  {actual}\nExpected: {sampleResult}".ReplaceLineEndings());
                    return null;
                }
            }
        }

        Stopwatch sw = Stopwatch.StartNew();
        string result;
        try
        {
            if (part == 1) result = Part1(inputLf, input, inputLf2);
            else if (part == 2) result = Part2(inputLf, input, inputLf2);
            else throw new ArgumentException("Invalid part number.");
        }
        catch (NotImplementedException)
        {
            return null;
        }
        sw.Stop();
        Console.WriteLine($"Part {part}: {result}");
        Console.WriteLine(sw.Elapsed.TotalSeconds + "s");
        return result;
    }

    // Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
    static string Part1(string input, string inputStringOriginal, string inputStringPartiallyNormalized)
    {
        string result = ""; // Result string
        PooledList<char> l = new(stackalloc char[128]); // Buffer
        var g = Utils.ReadGrid(input, ref l, out var w, out var h); // Read input as a grid with auto width & height detection
        var g2 = g.ToArray(); // Grid as array
        var grid = new Grid<char>(g2, w, h); // Grid as helper type

        throw new NotImplementedException();

        done:
        l.Dispose();
        return result;
    }

    // Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
    static string Part2(string input, string inputStringOriginal, string inputStringPartiallyNormalized)
    {
        throw new NotImplementedException();
    }
}
