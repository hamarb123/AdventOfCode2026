using Google.OrTools.LinearSolver;

namespace Day7;

public class Program
{
	// Entry point
	const int day = 7;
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
		List<Instruction> instrs = [];
		foreach (var line in input.EnumerateLines())
		{
			var idx = line.IndexOf(' ');
			var name = line[..idx].ToString();
			var line2 = line[(idx + 1)..];
			if (line2.StartsWith("is at "))
			{
				var coords = line2["is at ".Length..];
				var idx2 = coords.IndexOf(',');
				instrs.Add(new AtInstruction(name, new(int.Parse(coords[..idx2]), int.Parse(coords[(idx2 + 1)..]))));
			}
			else if (line2.StartsWith("is between "))
			{
				var betweens = line2["is between ".Length..];
				var idx2 = betweens.IndexOf(" and ");
				instrs.Add(new BetweenInstruction(name, betweens[..idx2].ToString(), betweens[(idx2 + 5)..].ToString()));
			}
			else
			{
				var x = line2["is ".Length..];
				var idx2 = x.IndexOf(" from ");
				var idx3 = x.IndexOf(',');
				var y = x[..idx2];
				instrs.Add(new OffsetInstruction(name, x[(idx2 + 6)..].ToString(), new(int.Parse(y[..idx3]), int.Parse(y[(idx3 + 1)..]))));
			}
		}

		Dictionary<string, Point> memo = [];
		return Evaluate("SHOVEL") switch
		{
			{ } p => $"{p.X},{p.Y}",
		};
		Point Evaluate(string name)
		{
			if (memo.TryGetValue(name, out var result)) return result;
			foreach (var i in instrs)
			{
				if (i.Name == name)
				{
					switch (i)
					{
						case AtInstruction a:
						{
							result = a.P;
							goto done;
						}
						case OffsetInstruction of:
						{
							result = Evaluate(of.Other) + (Size)of.P;
							goto done;
						}
						case BetweenInstruction b:
						{
							result = Evaluate(b.Other1) + (Size)Evaluate(b.Other2);
							result.X /= 2;
							result.Y /= 2;
							goto done;
						}
					}
				}
			}
			throw new Exception();
			done:
			memo.Add(name, result);
			return result;
		}
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static string Part2(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		List<Instruction> instrs = [];
		foreach (var line in input.EnumerateLines())
		{
			var idx = line.IndexOf(' ');
			var name = line[..idx].ToString();
			var line2 = line[(idx + 1)..];
			if (line2.StartsWith("is at "))
			{
				var coords = line2["is at ".Length..];
				var idx2 = coords.IndexOf(',');
				instrs.Add(new AtInstruction(name, new(int.Parse(coords[..idx2]), int.Parse(coords[(idx2 + 1)..]))));
			}
			else if (line2.StartsWith("is between "))
			{
				var betweens = line2["is between ".Length..];
				var idx2 = betweens.IndexOf(" and ");
				instrs.Add(new BetweenInstruction(name, betweens[..idx2].ToString(), betweens[(idx2 + 5)..].ToString()));
			}
			else
			{
				var x = line2["is ".Length..];
				var idx2 = x.IndexOf(" from ");
				var idx3 = x.IndexOf(',');
				var y = x[..idx2];
				instrs.Add(new OffsetInstruction(name, x[(idx2 + 6)..].ToString(), new(int.Parse(y[..idx3]), int.Parse(y[(idx3 + 1)..]))));
			}
		}

		/*
		List<(string, (((BigRational, BigRational), string)[], (BigRational, BigRational)))> rules = [];
		foreach (var i in instrs)
		{
			switch (i)
			{
				case AtInstruction a:
				{
					(BigRational, BigRational) p = a.P switch { var x => (x.X, x.Y) };
					rules.Add((a.Name, ([], p)));
					continue;
				}
				case OffsetInstruction of:
				{
					(BigRational, BigRational) offset = of.P switch { var x => (x.X, x.Y) };
					rules.Add((of.Name, ([((1, 1), of.Other)], offset)));
					continue;
				}
				case BetweenInstruction b:
				{
					rules.Add((b.Name, ([((1, 1), b.Other1), (((BigRational)1 / 2, (BigRational)1 / 2), b.Other2)], (0, 0))));
					continue;
				}
			}
		}
		Dictionary<string, Point> memo = [];
		return Evaluate("X", []) switch
		{
			{ } p => $"{p.X},{p.Y}",
		};
		Point Evaluate(string name, List<Instruction> rulesInUse)
		{
			if (memo.TryGetValue(name, out var result)) return result;
			List<Exception> ex = [];
			foreach (var i in instrs)
			{
				if (rulesInUse.Contains(i)) continue;
				if (i.Name == name)
				{
					switch (i)
					{
						case AtInstruction a:
						{
							result = a.P;
							goto done;
						}
						case OffsetInstruction of:
						{
							try
							{
								rulesInUse.Add(of);
								result = Evaluate(of.Other, rulesInUse) + (Size)of.P;
								goto done;
							}
							catch (Exception e)
							{
								ex.Add(e);
								continue;
							}
							finally
							{
								rulesInUse.RemoveAt(rulesInUse.Count - 1);
							}
						}
						case BetweenInstruction b:
						{
							try
							{
								rulesInUse.Add(b);
								result = Evaluate(b.Other1, rulesInUse) + (Size)Evaluate(b.Other2, rulesInUse);
								result.X /= 2;
								result.Y /= 2;
								goto done;
							}
							catch (Exception e)
							{
								ex.Add(e);
								continue;
							}
							finally
							{
								rulesInUse.RemoveAt(rulesInUse.Count - 1);
							}
						}
					}
				}
			}
			foreach (var i in instrs.OfType<OffsetInstruction>())
			{
				if (rulesInUse.Contains(i)) continue;
				if (i.Other != name) continue;
				try
				{
					rulesInUse.Add(i);
					var main = Evaluate(i.Name, rulesInUse);
					result = main - (Size)i.P;
					goto done;
				}
				catch (Exception e)
				{
					ex.Add(e);
					continue;
				}
				finally
				{
					rulesInUse.RemoveAt(rulesInUse.Count - 1);
				}
			}
			foreach (var i in instrs.OfType<BetweenInstruction>())
			{
				if (rulesInUse.Contains(i)) continue;
				if (i.Other1 == name)
				{
					try
					{
						rulesInUse.Add(i);
						var main = Evaluate(i.Name, rulesInUse);
						var other = Evaluate(i.Other2, rulesInUse);
						result = (Point)(2 * (Size)main - (Size)other);
						goto done;
					}
					catch (Exception e)
					{
						ex.Add(e);
						continue;
					}
					finally
					{
						rulesInUse.RemoveAt(rulesInUse.Count - 1);
					}
				}
				else if (i.Other2 == name)
				{
					try
					{
						rulesInUse.Add(i);
						var main = Evaluate(i.Name, rulesInUse);
						var other = Evaluate(i.Other1, rulesInUse);
						result = (Point)(2 * (Size)main - (Size)other);
						goto done;
					}
					catch (Exception e)
					{
						ex.Add(e);
						continue;
					}
					finally
					{
						rulesInUse.RemoveAt(rulesInUse.Count - 1);
					}
				}
			}
			throw new AggregateException($"Failed to evaluate {name}", ex);
			done:
			memo.Add(name, result);
			return result;
		}
		*/

		List<(string, (((double, double), string)[], (double, double)))> rules = [];
		foreach (var i in instrs)
		{
			switch (i)
			{
				case AtInstruction a:
				{
					(double, double) p = a.P switch { var x => (x.X, x.Y) };
					rules.Add((a.Name, ([], p)));
					continue;
				}
				case OffsetInstruction of:
				{
					(double, double) offset = of.P switch { var x => (x.X, x.Y) };
					rules.Add((of.Name, ([((1, 1), of.Other)], offset)));
					continue;
				}
				case BetweenInstruction b:
				{
					rules.Add((b.Name, ([((1, 1), b.Other1), (((double)1 / 2, (double)1 / 2), b.Other2)], (0, 0))));
					continue;
				}
			}
		}
		var names = rules.SelectMany((x) => (IEnumerable<string>)[x.Item1, .. x.Item2.Item1.Select((x) => x.Item2)]).Distinct().ToArray();
		Solver solver = Solver.CreateSolver("GLOP");
		Variable[] vx = [.. names.Select((x, i) => solver.MakeIntVar(double.NegativeInfinity, double.PositiveInfinity, "x" + i))];
		Variable[] vy = [.. names.Select((x, i) => solver.MakeIntVar(double.NegativeInfinity, double.PositiveInfinity, "y" + i))];
		foreach (var i in instrs)
		{
			switch (i)
			{
				case AtInstruction a:
				{
					var Vx = vx[names.IndexOf(a.Name)];
					var Vy = vy[names.IndexOf(a.Name)];
					solver.Add(Vx == a.P.X);
					solver.Add(Vy == a.P.Y);
					continue;
				}
				case OffsetInstruction of:
				{
					var Vx1 = vx[names.IndexOf(of.Name)];
					var Vy1 = vy[names.IndexOf(of.Name)];
					var Vx2 = vx[names.IndexOf(of.Other)];
					var Vy2 = vy[names.IndexOf(of.Other)];
					solver.Add(Vx1 == Vx2 + of.P.X);
					solver.Add(Vy1 == Vy2 + of.P.Y);
					continue;
				}
				case BetweenInstruction b:
				{
					var Vx1 = vx[names.IndexOf(b.Name)];
					var Vy1 = vy[names.IndexOf(b.Name)];
					var Vx2 = vx[names.IndexOf(b.Other1)];
					var Vy2 = vy[names.IndexOf(b.Other1)];
					var Vx3 = vx[names.IndexOf(b.Other2)];
					var Vy3 = vy[names.IndexOf(b.Other2)];
					solver.Add(Vx1 == (Vx2 + Vx3) * 0.5);
					solver.Add(Vy1 == (Vy2 + Vy3) * 0.5);
					continue;
				}
			}
		}
		var xx = vx[names.IndexOf("X")];
		var xy = vy[names.IndexOf("X")];
		var s = solver.Solve();
		if (s != Solver.ResultStatus.OPTIMAL) throw new Exception($"{s}");
		return $"{xx.SolutionValue()},{xy.SolutionValue()}";
	}

	record Instruction(string Name);
	record AtInstruction(string Name, Point P) : Instruction(Name);
	record OffsetInstruction(string Name, string Other, Point P) : Instruction(Name);
	record BetweenInstruction(string Name, string Other1, string Other2) : Instruction(Name);
}
