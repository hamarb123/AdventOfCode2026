namespace Template;

class Program
{
	// Entry point
	static void Main(string[] args)
	{
		bool checkSamples = true;
		bool twoParts = true;
		bool? runBenchmarks = null;
		int day = 0;
		int solvedPart = AdventOfCodeSupport.GetSolvedParts(day).Append(0).Max();
		var input = AdventOfCodeSupport.GetInput(day) ?? throw new Exception("Input not found.");

		// If no cookies, just run the parts sequentially:
		if (!AdventOfCodeSupport.HasCookie)
		{
			var part1 = RunPart(checkSamples, runBenchmarks ?? false, 1, day, input);
			if (part1 is null) Console.WriteLine("Part 1 NYI.");
			if (twoParts)
			{
				var part2 = RunPart(checkSamples, runBenchmarks ?? false, 2, day, input);
				if (part2 is null) Console.WriteLine("Part 2 NYI.");
			}
			return;
		}

		// Run first part if all completed, or if none completed.
		if (solvedPart != 1 || !twoParts)
		{
			var result = RunPart(checkSamples, runBenchmarks ?? (solvedPart > 0), 1, day, input);
			if (result is { })
			{
				if (solvedPart < 1)
				{
					AdventOfCodeSupport.SubmitAnswer(result, 1, day);
				}
			}
			else
			{
				Console.WriteLine("Part 1 NYI.");
			}
		}

		// Run second part if all completed, or first completed.
		if (twoParts && solvedPart != 0)
		{
			var result = RunPart(checkSamples, runBenchmarks ?? (solvedPart > 1), 2, day, input);
			if (result is { })
			{
				if (solvedPart < 2)
				{
					AdventOfCodeSupport.SubmitAnswer(result, 2, day);
				}
			}
			else
			{
				Console.WriteLine("Part 2 NYI.");
			}
		}
	}

	// Run part helper
	private static string? RunPart(bool checkSamples, bool runBenchmarks, int part, int day, string input)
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

		var inputLfUtf8 = Encoding.UTF8.GetBytes(inputLf);
		var inputUtf8 = Encoding.UTF8.GetBytes(input);
		var inputLf2Utf8 = Encoding.UTF8.GetBytes(inputLf2);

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

				var sampleInputLfUtf8 = Encoding.UTF8.GetBytes(sampleInputLf);
				var sampleInputUtf8 = Encoding.UTF8.GetBytes(sampleInput);
				var sampleInputLf2Utf8 = Encoding.UTF8.GetBytes(sampleInputLf2);

				PuzzleResult actual = default;
				try
				{
					if (part == 1) actual = Part1(sampleInputLf, sampleInput, sampleInputLf2, sampleInputLfUtf8, sampleInputUtf8, sampleInputLf2Utf8);
					else if (part == 2) actual = Part2(sampleInputLf, sampleInput, sampleInputLf2, sampleInputLfUtf8, sampleInputUtf8, sampleInputLf2Utf8);
					else throw new ArgumentException("Invalid part number.");
				}
				catch (NotImplementedException)
				{
					return null;
				}

				if (actual.ToString() != sampleResult)
				{
					Console.WriteLine($"Failed on sample input {sampleInput}\nActual:  {actual.ToString()}\nExpected: {sampleResult}".ReplaceLineEndings());
					return null;
				}
			}
		}

		Stopwatch sw = Stopwatch.StartNew();
		PuzzleResult result;
		try
		{
			if (part == 1) result = Part1(inputLf, input, inputLf2, inputLfUtf8, inputUtf8, inputLf2Utf8);
			else if (part == 2) result = Part2(inputLf, input, inputLf2, inputLfUtf8, inputUtf8, inputLf2Utf8);
			else throw new ArgumentException("Invalid part number.");
		}
		catch (NotImplementedException)
		{
			return null;
		}
		sw.Stop();
		Console.WriteLine($"Part {part}: {result.ToString()}");
		Console.WriteLine(sw.Elapsed.TotalSeconds + "s");
		if (runBenchmarks)
		{
			long allocatedStart = GC.GetTotalAllocatedBytes(precise: true), allocatedTotal;
			sw.Reset();
			try
			{
				sw.Start();
				if (part == 1) result = Part1(inputLf, input, inputLf2, inputLfUtf8, inputUtf8, inputLf2Utf8);
				else if (part == 2) result = Part2(inputLf, input, inputLf2, inputLfUtf8, inputUtf8, inputLf2Utf8);
				else throw new ArgumentException("Invalid part number.");
				sw.Stop();
				result.ConsumeVolatilely();
			}
			catch (NotImplementedException)
			{
				goto exitBenchmarks;
			}
			if (sw.Elapsed.TotalSeconds > 10.0)
			{
				allocatedTotal = GC.GetTotalAllocatedBytes(precise: true) - allocatedStart;
				Console.WriteLine($"Re-run gives: {sw.Elapsed.TotalNanoseconds:N0}ns, {allocatedTotal:N0}B.");
				goto exitBenchmarks;
			}
			sw.Reset();
			sw.Start();
			while (sw.Elapsed.TotalSeconds < 5.0)
			{
				try
				{
					if (part == 1) result = Part1(inputLf, input, inputLf2, inputLfUtf8, inputUtf8, inputLf2Utf8);
					else if (part == 2) result = Part2(inputLf, input, inputLf2, inputLfUtf8, inputUtf8, inputLf2Utf8);
					else throw new ArgumentException("Invalid part number.");
					result.ConsumeVolatilely();
				}
				catch (NotImplementedException)
				{
					goto exitBenchmarks;
				}
			}
			sw.Stop();
			sw.Reset();
			var runs = 0;
			allocatedStart = GC.GetTotalAllocatedBytes(precise: true);
			sw.Start();
			try
			{
				while (runs == 0 || sw.ElapsedMilliseconds < 2500)
				{
					runs++;
					if (part == 1) result = Part1(inputLf, input, inputLf2, inputLfUtf8, inputUtf8, inputLf2Utf8);
					else if (part == 2) result = Part2(inputLf, input, inputLf2, inputLfUtf8, inputUtf8, inputLf2Utf8);
					else throw new ArgumentException("Invalid part number.");
					result.ConsumeVolatilely();
				}
			}
			catch (NotImplementedException)
			{
				goto exitBenchmarks;
			}
			sw.Stop();
			allocatedTotal = GC.GetTotalAllocatedBytes(precise: true) - allocatedStart;
			Console.WriteLine($"{runs} re-runs give: {sw.Elapsed.TotalNanoseconds / runs:N0}ns, {allocatedTotal / runs:N0}B.");
			exitBenchmarks:;
		}
		return result.ToString();
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static string Part1(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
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
	static string Part2(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		throw new NotImplementedException();
	}
}
