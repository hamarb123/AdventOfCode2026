using System.Globalization;

namespace Day11;

public class Program
{
	// Entry point
	const int day = 11;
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
		// Original solution:
		// BigInteger acc = 2026;
		// Add semicolon to all in between lines.
		// Replace 'acc = (.+) if (.+);' with 'if ($2) acc = $1;'
		// return acc;

		List<Instruction> instrs = [];
		foreach (var l in input.EnumerateLines())
		{
			var l2 = l["acc = ".Length..];
			BigInteger x;
			bool isAdd;
			if (l2.StartsWith("acc + "))
			{
				l2 = l2["acc + ".Length..];
				isAdd = true;
				if (!BigInteger.TryParsePartial(l2, NumberStyles.Integer, CultureInfo.InvariantCulture, out x, out var c))
				{
					throw new Exception();
				}
				l2 = l2[c..];
				l2 = l2.TrimStart();
			}
			else
			{
				isAdd = false;
				if (!BigInteger.TryParsePartial(l2, NumberStyles.Integer, CultureInfo.InvariantCulture, out x, out var c))
				{
					throw new Exception();
				}
				l2 = l2[c..];
				l2 = l2.TrimStart();
				if (!l2.StartsWith("- acc"))
				{
					throw new Exception();
				}
				l2 = l2["- acc".Length..];
				l2 = l2.TrimStart();
			}
			bool gt = false;
			BigInteger? comparand = null;
			if (l2.Length > 0)
			{
				if (l2.StartsWith("if acc < "))
				{
					gt = false;
					comparand = BigInteger.Parse(l2["if acc < ".Length..]);
				}
				else if (l2.StartsWith("if acc > "))
				{
					gt = true;
					comparand = BigInteger.Parse(l2["if acc > ".Length..]);
				}
				else
				{
					throw new Exception();
				}
			}
			instrs.Add((isAdd, comparand is { }) switch
			{
				(false, false) => new NegInstruction(x),
				(true, false) => new AddInstruction(x),
				(false, true) => new NegIfInstruction(x, (BigInteger)comparand!, gt),
				(true, true) => new AddIfInstruction(x, (BigInteger)comparand!, gt),
			});
		}

		BigInteger r = 2026;
		foreach (var i in instrs) r = i.RunForwards(r);
		return r;
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static BigInteger Part2(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		List<Instruction> instrs = [];
		foreach (var l in input.EnumerateLines())
		{
			var l2 = l["acc = ".Length..];
			BigInteger x;
			bool isAdd;
			if (l2.StartsWith("acc + "))
			{
				l2 = l2["acc + ".Length..];
				isAdd = true;
				if (!BigInteger.TryParsePartial(l2, NumberStyles.Integer, CultureInfo.InvariantCulture, out x, out var c))
				{
					throw new Exception();
				}
				l2 = l2[c..];
				l2 = l2.TrimStart();
			}
			else
			{
				isAdd = false;
				if (!BigInteger.TryParsePartial(l2, NumberStyles.Integer, CultureInfo.InvariantCulture, out x, out var c))
				{
					throw new Exception();
				}
				l2 = l2[c..];
				l2 = l2.TrimStart();
				if (!l2.StartsWith("- acc"))
				{
					throw new Exception();
				}
				l2 = l2["- acc".Length..];
				l2 = l2.TrimStart();
			}
			bool gt = false;
			BigInteger? comparand = null;
			if (l2.Length > 0)
			{
				if (l2.StartsWith("if acc < "))
				{
					gt = false;
					comparand = BigInteger.Parse(l2["if acc < ".Length..]);
				}
				else if (l2.StartsWith("if acc > "))
				{
					gt = true;
					comparand = BigInteger.Parse(l2["if acc > ".Length..]);
				}
				else
				{
					throw new Exception();
				}
			}
			instrs.Add((isAdd, comparand is { }) switch
			{
				(false, false) => new NegInstruction(x),
				(true, false) => new AddInstruction(x),
				(false, true) => new NegIfInstruction(x, (BigInteger)comparand!, gt),
				(true, true) => new AddIfInstruction(x, (BigInteger)comparand!, gt),
			});
		}

		List<(BigInteger Min, BigInteger Max)> e = [(2026, 2026)];
		List<(BigInteger Min, BigInteger Max)> other = [];
		/*
		foreach (var i in ((IEnumerable<Instruction>)instrs).Reverse())
		{
			var crp = i.CriticalResultPoints;
			foreach (var (min, max) in e)
			{
				if (!crp.Any((x) => x >= min && x <= max))
				{
					var a1 = i.RunBackwards(min, out var b1);
					var a2 = i.RunBackwards(max, out var b2);
					if (a1 is { }) other.Add((BigInteger.Min(a1.Value, a2!.Value), BigInteger.Max(a1.Value, a2!.Value)));
					if (b1 is { }) other.Add((BigInteger.Min(b1.Value, b2!.Value), BigInteger.Max(b1.Value, b2!.Value)));
				}
				else
				{
					crp.Sort();
					using PooledList<(BigInteger Min, BigInteger Max)> li = new();
					var x = min;
					while (x <= max)
					{
						if (crp.Contains(x))
						{
							li.Add((x, x));
							x++;
							continue;
						}
						var idx = crp.IndexOfAnyInRange(x + 1, max);
						if (idx < 0)
						{
							li.Add((x, max));
							break;
						}
						else
						{
							var y = crp[idx];
							li.Add((x, y - 1));
							x = y;
						}
					}
					foreach (var (min2, max2) in li.Span)
					{
						var a1 = i.RunBackwards(min2, out var b1);
						var a2 = i.RunBackwards(max2, out var b2);
						try
						{
							if (a1 is { }) other.Add((BigInteger.Min(a1.Value, a2!.Value), BigInteger.Max(a1.Value, a2!.Value)));
							if (b1 is { }) other.Add((BigInteger.Min(b1.Value, b2!.Value), BigInteger.Max(b1.Value, b2!.Value)));
						}
						catch (Exception ex)
						{
							throw new Exception(i.GetType().Name, ex);
						}
					}
				}
			}
			e.Clear();
			other.Sort((x, y) => BigInteger.Compare(x.Min, y.Min));
			if (other.Count == 0) return 0;
			var curMin = other[0].Min;
			var curMax = other[0].Max;
			foreach (var (min, max) in other)
			{
				if (min - 1 <= curMax)
				{
					curMax = BigInteger.Max(curMax, max);
				}
				else
				{
					e.Add((curMin, curMax));
					curMin = min;
					curMax = max;
				}
			}
			e.Add((curMin, curMax));
			other.Clear();
		}
		*/
		foreach (var i in ((IEnumerable<Instruction>)instrs).Reverse())
		{
			var crp = i.CriticalResultPoints;
			foreach (var (min, max) in Utils.EnumerateIntervalsWithCriticalSplits(e, crp))
			{
				var a1 = i.RunBackwards(min, out var b1);
				var a2 = i.RunBackwards(max, out var b2);
				if (a1 is { }) other.Add((BigInteger.Min(a1.Value, a2!.Value), BigInteger.Max(a1.Value, a2!.Value)));
				if (b1 is { }) other.Add((BigInteger.Min(b1.Value, b2!.Value), BigInteger.Max(b1.Value, b2!.Value)));
			}
			Utils.MergeRanges(other, e);
			other.Clear();
		}

		return e.Aggregate((BigInteger)0, (x, y) => x + y.Max - y.Min + 1);
	}

	closed class Instruction
	{
		public abstract BigInteger RunForwards(BigInteger value);
		public abstract BigInteger? RunBackwards(BigInteger result, out BigInteger? other);
		public abstract BigInteger[] CriticalResultPoints { get; }
	}

	class AddInstruction(BigInteger addend) : Instruction
	{
		public override BigInteger RunForwards(BigInteger value) => value + addend;
		public override BigInteger? RunBackwards(BigInteger result, out BigInteger? other)
		{
			other = null;
			return result - addend;
		}
		public override BigInteger[] CriticalResultPoints => [];
	}

	class NegInstruction(BigInteger lhs) : Instruction
	{
		public override BigInteger RunForwards(BigInteger value) => lhs - value;
		public override BigInteger? RunBackwards(BigInteger result, out BigInteger? other)
		{
			other = null;
			return lhs - result;
		}
		public override BigInteger[] CriticalResultPoints => [];
	}

	class AddIfInstruction(BigInteger addend, BigInteger comparand, bool gt) : Instruction
	{
		public override BigInteger RunForwards(BigInteger value)
		{
			if (gt)
			{
				if (value > comparand) value += addend;
			}
			else
			{
				if (value < comparand) value += addend;
			}
			return value;
		}

		public override BigInteger? RunBackwards(BigInteger result, out BigInteger? other)
		{
			var other2 = result - addend;
			if (gt ? other2 > comparand : other2 < comparand)
			{
				other = other2;
			}
			else
			{
				other = null;
			}
			if (gt ? result <= comparand : result >= comparand)
			{
				return result;
			}
			else
			{
				return null;
			}
		}

		public override BigInteger[] CriticalResultPoints => [comparand + addend, comparand];
	}

	class NegIfInstruction(BigInteger lhs, BigInteger comparand, bool gt) : Instruction
	{
		public override BigInteger RunForwards(BigInteger value)
		{
			if (gt)
			{
				if (value > comparand) value = lhs - value;
			}
			else
			{
				if (value < comparand) value = lhs - value;
			}
			return value;
		}

		public override BigInteger? RunBackwards(BigInteger result, out BigInteger? other)
		{
			var other2 = lhs - result;
			if (gt ? other2 > comparand : other2 < comparand)
			{
				other = other2;
			}
			else
			{
				other = null;
			}
			if (gt ? result <= comparand : result >= comparand)
			{
				return result;
			}
			else
			{
				return null;
			}
		}

		public override BigInteger[] CriticalResultPoints => [comparand, lhs - comparand];
	}
}
