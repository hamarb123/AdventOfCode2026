namespace Day5;

public class Program
{
	// Entry point
	const int day = 5;
	static void Main(string[] args)
	{
		bool checkSamples = true;
		bool twoParts = true;
		bool? runBenchmarks = null;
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
		var (i1, i2, i3, i4, i5, i6) = GetAllInputVariants(input);

		if (checkSamples)
		{
			var samples = AdventOfCodeSupport.GetSamples(part, day);
			foreach (var (sampleInput, sampleResult) in samples)
			{
				var (si1, si2, si3, si4, si5, si6) = GetAllInputVariants(sampleInput);

				PuzzleResult actual = default;
				try
				{
					if (part == 1) actual = Part1(si1, si2, si3, si4, si5, si6);
					else if (part == 2) actual = Part2(si1, si2, si3, si4, si5, si6);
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
			if (part == 1) result = Part1(i1, i2, i3, i4, i5, i6);
			else if (part == 2) result = Part2(i1, i2, i3, i4, i5, i6);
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
			var config = BenchmarkDotNet.Configs.ManualConfig.CreateEmpty()
				.AddColumnProvider(BenchmarkDotNet.Columns.DefaultColumnProviders.Instance)
				.AddLogger(new BDNLogger())
				.WithOptions(BenchmarkDotNet.Configs.ConfigOptions.DisableLogFile);

			if (part == 1) BenchmarkDotNet.Running.BenchmarkRunner.Run<Benchmarks1>(config);
			else if (part == 2) BenchmarkDotNet.Running.BenchmarkRunner.Run<Benchmarks2>(config);
			else throw new ArgumentException("Invalid part number.");
		}
		return result.ToString();
	}

	private static (string Input, string InputStringOriginal, string InputStringPartiallyNormalized, byte[] InputUtf8, byte[] InputStringOriginalUtf8, byte[] InputStringPartiallyNormalizedUtf8) GetAllInputVariants(string input)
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

		return (inputLf, input, inputLf2, inputLfUtf8, inputUtf8, inputLf2Utf8);
	}

	[BenchmarkDotNet.Attributes.MemoryDiagnoser(false)]
	public class Benchmarks1
	{
		public string I1 = null!, I2 = null!, I3 = null!;
		public byte[] I4 = null!, I5 = null!, I6 = null!;

		[BenchmarkDotNet.Attributes.GlobalSetup]
		public void Setup() => (I1, I2, I3, I4, I5, I6) = GetAllInputVariants(AdventOfCodeSupport.GetInput(day) ?? throw new Exception("Input not found."));

		[BenchmarkDotNet.Attributes.Benchmark]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public PuzzleResult Part1Bench() => Part1(I1, I2, I3, I4, I5, I6);
	}

	[BenchmarkDotNet.Attributes.MemoryDiagnoser(false)]
	public class Benchmarks2
	{
		public string I1 = null!, I2 = null!, I3 = null!;
		public byte[] I4 = null!, I5 = null!, I6 = null!;

		[BenchmarkDotNet.Attributes.GlobalSetup]
		public void Setup() => (I1, I2, I3, I4, I5, I6) = GetAllInputVariants(AdventOfCodeSupport.GetInput(day) ?? throw new Exception("Input not found."));

		[BenchmarkDotNet.Attributes.Benchmark]
		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public PuzzleResult Part2Bench() => Part2(I1, I2, I3, I4, I5, I6);
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static BigInteger Part1(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		var buttons = input.Split(' ');
		HashSet<BigInteger> reached = [0];
		PriorityQueue<(BigInteger, int), int> d = new();
		static BigInteger ApplyButton(BigInteger current, string button)
		{
			if (button == "[bksp]")
			{
				if (current == 0) return 0;
				if (current < 10) return 0;
				return BigInteger.Parse(current.ToString()[..^1]);
			}
			if (button == "[oct]")
			{
				if (current == 0) return 0;
				string s = "";
				while (current > 0)
				{
					s = (current % 8).ToString() + s;
					current /= 8;
				}
				return BigInteger.Parse(s);
			}
			if (button is ['[', { } a, '-', '>', { } b, ']'])
			{
				return BigInteger.Parse(current.ToString().Replace("" + a, "" + b));
			}
			if (button is ['[', '/', { } c, ']'])
			{
				return current / (c - '0');
			}
			if (button is ['[', '*', { } d, ']'])
			{
				return current * (d - '0');
			}
			if (button is ['[', { } e, ']'])
			{
				return current * 10 + (e - '0');
			}
			throw new Exception("invalid: " + button);
		}
		foreach (var button in buttons)
		{
			var x = ApplyButton(0, button);
			if (!reached.Add(x)) continue;
			d.Enqueue((x, 1), 1);
		}
		while (d.Count > 0)
		{
			var (x, p) = d.Dequeue();
			if (p >= 3) continue;
			p++;
			foreach (var button in buttons)
			{
				var y = ApplyButton(x, button);
				if (!reached.Add(y)) continue;
				d.Enqueue((y, p), p);
			}
		}
		return reached.Aggregate((BigInteger)0, (x, y) => x + y);
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static BigInteger Part2(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		var buttons = input.Split(' ');
		HashSet<BigInteger> reached = [0];
		PriorityQueue<(BigInteger, int), int> d = new();
		static BigInteger? ApplyButton(BigInteger current, string button)
		{
			BigInteger? result = null;
			if (button == "[bksp]")
			{
				if (current == 0) return 0;
				if (current < 10) return 0;
				result = BigInteger.Parse(current.ToString()[..^1]);
			}
			if (button == "[oct]")
			{
				if (current == 0) return 0;
				string s = "";
				while (current > 0)
				{
					s = (current % 8).ToString() + s;
					current /= 8;
				}
				result = BigInteger.Parse(s);
			}
			if (button is ['[', { } a, '-', '>', { } b, ']'])
			{
				result = BigInteger.Parse(current.ToString().Replace("" + a, "" + b));
			}
			if (button is ['[', '/', { } c, ']'])
			{
				result = current / (c - '0');
			}
			if (button is ['[', '*', { } d, ']'])
			{
				result = current * (d - '0');
			}
			if (button is ['[', { } e, ']'])
			{
				result = current * 10 + (e - '0');
			}
			if (result == null) throw new Exception("invalid: " + button);
			if (result > 9999) return null;
			return result;
		}
		foreach (var button in buttons)
		{
			var x = ApplyButton(0, button);
			if (x is null) continue;
			if (!reached.Add(x.Value)) continue;
			d.Enqueue((x.Value, 1), 1);
		}
		while (d.Count > 0)
		{
			var (x, p) = d.Dequeue();
			//if (p >= 3) continue;
			p++;
			foreach (var button in buttons)
			{
				var y = ApplyButton(x, button);
				if (y is null) continue;
				if (!reached.Add(y.Value)) continue;
				d.Enqueue((y.Value, p), p);
			}
		}
		return reached.Aggregate((BigInteger)0, (x, y) => x + y);
	}
}
