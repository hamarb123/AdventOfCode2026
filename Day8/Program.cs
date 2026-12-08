namespace Day8;

public class Program
{
	// Entry point
	const int day = 8;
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
	static string Part1(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		ReadOnlySpan<char> seed = default;
		int start = 0, length = 0;
		foreach (var line in input.EnumerateLines())
		{
			if (line.StartsWith("Seed: ", StringComparison.Ordinal))
			{
				seed = line["Seed: ".Length..];
			}
			if (line.StartsWith("Password start: ", StringComparison.Ordinal))
			{
				start = int.Parse(line["Password start: ".Length..]);
			}
			if (line.StartsWith("Password length: ", StringComparison.Ordinal))
			{
				length = int.Parse(line["Password length: ".Length..]);
			}
		}

		using PooledList<char> sb = new();
		sb.AddRange(seed);
		int n = 1;
		while (sb.Count < start + length)
		{
			char[] tmp = ArrayPool<char>.Shared.Rent(n);
			sb.Span.Slice(n - 1, n).CopyTo(tmp);
			tmp.AsSpan(0, n).Reverse();
			sb.AddRange(tmp.AsSpan(0, n));
			ArrayPool<char>.Shared.Return(tmp);
			n++;
		}

		return sb.Span.Slice(start - 1, length).ToString();
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static string Part2(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		ReadOnlySpan<char> seed = default;
		int start = 0, length = 0;
		foreach (var line in input.EnumerateLines())
		{
			if (line.StartsWith("Seed: ", StringComparison.Ordinal))
			{
				seed = line["Seed: ".Length..];
			}
			if (line.StartsWith("Password start: ", StringComparison.Ordinal))
			{
				start = int.Parse(line["Password start: ".Length..]);
			}
			if (line.StartsWith("Password length: ", StringComparison.Ordinal))
			{
				length = int.Parse(line["Password length: ".Length..]);
			}
		}

		var toReadEnd = 100000000000000L + start + length - 1;
		var max = 2 * (int)double.Ceiling(double.Sqrt(8 * ((double)toReadEnd + 1) - 1) * 0.5) + 1;

		using PooledList<char> sb = new();
		sb.AddRange(seed);
		int n = 1;
		while (sb.Count < max)
		{
			char[] tmp = ArrayPool<char>.Shared.Rent(n);
			sb.Span.Slice(n - 1, n).CopyTo(tmp);
			tmp.AsSpan(0, n).Reverse();
			sb.AddRange(tmp.AsSpan(0, n));
			ArrayPool<char>.Shared.Return(tmp);
			n++;
		}

		var done = (long)sb.Count;
		using PooledList<char> output = new();
		while (done + n <= toReadEnd - length)
		{
			done += n;
			n++;
		}
		while (output.Count < length)
		{
			char[] cs = ArrayPool<char>.Shared.Rent(n);
			sb.Span.Slice(n - 1, n).CopyTo(cs);
			cs.AsSpan(0, n).Reverse();
			var copyStart = toReadEnd - length - done;
			var copyEnd = (long)n;
			if (copyEnd - copyStart > length - output.Count) copyEnd = copyStart + length - output.Count;
			output.AddRange(cs.AsSpan(0, n)[int.CreateChecked(copyStart)..int.CreateChecked(copyEnd)]);
			ArrayPool<char>.Shared.Return(cs);
			done += n;
			n++;
		}

		return output.Span.ToString();
	}
}
