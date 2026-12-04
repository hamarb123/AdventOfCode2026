namespace Day4;

public class Program
{
	// Entry point
	const int day = 4;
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
	static int Part1Original(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		var barcodes = input.Split('\n');
		var sum = 0;
		var colors = "roygbv";
		foreach (var barcode in barcodes)
		{
			bool Matches(string test)
			{
				for (int i = 0; i < barcode.Length; i++)
				{
					if (!(test[i % test.Length] == barcode[i] || barcode[i] == '?'))
					{
						return false;
					}
				}
				return true;
			}
			bool MatchesStart(string test)
			{
				for (int i = 0; i < test.Length; i++)
				{
					if (!(test[i % test.Length] == barcode[i] || barcode[i] == '?'))
					{
						return false;
					}
				}
				return true;
			}

			int Try(string current)
			{
				if (current.Length > 0)
				{
					if (Matches(current)) return current.Length;
					if (!MatchesStart(current)) return int.MaxValue;
				}

				if (current.Length < barcode.Length)
				{
					var min = int.MaxValue;
					foreach (var c in colors)
					{
						min = int.Min(Try($"{current}{c}"), min);
					}
					return min;
				}
				else
				{
					return int.MaxValue;
				}
			}

			var x = Try("");
			if (x > 1000) throw new Exception();
			sum += x;
		}

		return sum;
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static int Part2Original(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		var barcode = input.Replace("\n", "");
		char[] pattern = new char[barcode.Length];
		bool Matches(ReadOnlySpan<char> test)
		{
			for (int i = 0; i < barcode.Length; i++)
			{
				if (!(test[i % test.Length] == barcode[i] || barcode[i] == '?'))
				{
					return false;
				}
			}
			return true;
		}
		for (int i = 1; i <= barcode.Length; i++)
		{
			pattern.AsSpan().Fill('r');
			for (int k = 0; k < barcode.Length; k++)
			{
				var pos = k.Mod(i);
				if (barcode[k] != '?')
				{
					pattern[pos] = barcode[k];
				}
			}
			if (Matches(pattern.AsSpan(0, i)))
			{
				return i;
			}
		}
		return -1;
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static int Part1(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		var sum = 0;
		Span<char> pattern = stackalloc char[16];

		foreach (var barcode in input.EnumerateLines())
		{
			if (pattern.Length < barcode.Length) pattern = new char[barcode.Length];
			int result = -1;
			loop:
			for (int i = 1; i <= barcode.Length; i++)
			{
				barcode[0..i].CopyTo(pattern);
				for (int k = i, j = 0; k < barcode.Length; k++, j++)
				{
					if (j >= i) j = 0;
					if (barcode[k] != '?')
					{
						if (pattern[j] != '?' && pattern[j] != barcode[k])
						{
							continue loop;
						}
						pattern[j] = barcode[k];
					}
				}
				result = i;
				break;
			}

			if (result < 0) throw new Exception(barcode.ToString());
			sum += result;
		}

		return sum;
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static int Part2(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		var barcode = input.Replace("\n", "");
		PooledArray<char> patternBuf = new(default, barcode.Length);
		var pattern = patternBuf.Span[..barcode.Length];
		loop:
		for (int i = 1; i <= barcode.Length; i++)
		{
			barcode.AsSpan(0, i).CopyTo(pattern);
			for (int k = i, j = 0; k < barcode.Length; k++, j++)
			{
				if (j >= i) j = 0;
				if (barcode[k] != '?')
				{
					if (pattern[j] != '?' && pattern[j] != barcode[k])
					{
						continue loop;
					}
					pattern[j] = barcode[k];
				}
			}
			patternBuf.Dispose();
			return i;
		}
		patternBuf.Dispose();
		return -1;
	}
}
