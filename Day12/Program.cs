namespace Day12;

public class Program
{
	// Entry point
	const int day = 12;
	static void Main(string[] args)
	{
		bool checkSamples = true;
		bool twoParts = false;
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
	static long Part1(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		Dictionary<char, (Grid<char> Recurse, int? LR, int? LT, int? LB, int? TB, int? TR, int? BR)> rooms = [];
		PooledList<char> l = new(stackalloc char[128]); // Buffer

		int w = 0, h = 0;

		foreach (var room in input.SpanSplit("\n\n\n", true))
		{
			room.SplitByDoubleLF(out var id, out var p2);
			p2.SplitByDoubleLF(out var recurse, out var mundane);

			var r = Utils.ReadGrid(recurse, ref l, out var w2, out var h2); // Read input as a grid with auto width & height detection
			if (w == 0 && h == 0 && h2 == w2) (w, h) = (w2, h2);
			else if (w != w2 || h != h2) throw new Exception();
			var r2 = r.ToArray(); // Grid as array
			var r3 = new Grid<char>(r2, w, h); // Grid as helper type

			var m = Utils.ReadGrid(mundane, ref l, out w2, out h2); // Read input as a grid with auto width & height detection
			if (w != w2 || h != h2) throw new Exception();
			var m2 = m.ToArray(); // Grid as array
			var m3 = new Grid<char>(m2, w, h); // Grid as helper type

			if (m3[w / 2, 0].Value != '.' || m3[w / 2, h - 1].Value != '.' || m3[0, h / 2].Value != '.' || m3[w - 1, h / 2].Value != '.')
			{
				throw new Exception();
			}

			int? lr = null, lt = null, lb = null, tb = null, tr = null, br = null;

			try
			{
				lr = Utils.Dijkstra((x, d) => x.EnumerateNeighbors4().Where((y) => y.Value == '.').Select((y) => (y, d + 1)), (x) => x.X == w - 1 && x.Y == h / 2, null, (m3[0, h / 2].AsStruct(), 0)).Distance;
			}
			catch { }
			try
			{
				lt = Utils.Dijkstra((x, d) => x.EnumerateNeighbors4().Where((y) => y.Value == '.').Select((y) => (y, d + 1)), (x) => x.X == w / 2 && x.Y == 0, null, (m3[0, h / 2].AsStruct(), 0)).Distance;
			}
			catch { }
			try
			{
				lb = Utils.Dijkstra((x, d) => x.EnumerateNeighbors4().Where((y) => y.Value == '.').Select((y) => (y, d + 1)), (x) => x.X == w / 2 && x.Y == h - 1, null, (m3[0, h / 2].AsStruct(), 0)).Distance;
			}
			catch { }
			try
			{
				tb = Utils.Dijkstra((x, d) => x.EnumerateNeighbors4().Where((y) => y.Value == '.').Select((y) => (y, d + 1)), (x) => x.X == w / 2 && x.Y == h - 1, null, (m3[w / 2, 0].AsStruct(), 0)).Distance;
			}
			catch { }
			try
			{
				tr = Utils.Dijkstra((x, d) => x.EnumerateNeighbors4().Where((y) => y.Value == '.').Select((y) => (y, d + 1)), (x) => x.X == w - 1 && x.Y == h / 2, null, (m3[w / 2, 0].AsStruct(), 0)).Distance;
			}
			catch { }
			try
			{
				br = Utils.Dijkstra((x, d) => x.EnumerateNeighbors4().Where((y) => y.Value == '.').Select((y) => (y, d + 1)), (x) => x.X == w - 1 && x.Y == h / 2, null, (m3[w / 2, h - 1].AsStruct(), 0)).Distance;
			}
			catch { }

			rooms[id[6]] = (r3, lr, lt, lb, tb, tr, br);
		}

		// NOTE: apparently we magically know that at every layer there's only 1 exit on each side (at most), despite it not specifying this.

		Dictionary<(char, int), (long? LR, long? LT, long? LB, long? TB, long? TR, long? BR)> lookup = [];
		(long? LR, long? LT, long? LB, long? TB, long? TR, long? BR) GetLengths(char c, int level)
		{
			if (level == 0)
			{
				var v = rooms[c];
				return (v.LR, v.LT, v.LB, v.TB, v.TR, v.BR);
			}
			else
			{
				if (lookup.TryGetValue((c, level), out var v))
				{
					return v;
				}

				var grid = rooms[c].Recurse;

				IEnumerable<((int X, int Y, int Side), long Distance)> GetNeighbors((int X, int Y, int Side) v, long d)
				{
					var c = grid[v.X, v.Y].Value;
					var lengths = GetLengths(c, level - 1);
					if (v.Side is 0 or 1 && lengths.LR is { } a1) yield return ((v.X, v.Y, 1 - v.Side), d + a1);
					if (v.Side is 0 or 2 && lengths.LT is { } a2) yield return ((v.X, v.Y, 2 - v.Side), d + a2);
					if (v.Side is 0 or 3 && lengths.LB is { } a3) yield return ((v.X, v.Y, 3 - v.Side), d + a3);
					if (v.Side is 1 or 2 && lengths.TR is { } a4) yield return ((v.X, v.Y, 3 - v.Side), d + a4);
					if (v.Side is 1 or 3 && lengths.BR is { } a5) yield return ((v.X, v.Y, 4 - v.Side), d + a5);
					if (v.Side is 2 or 3 && lengths.TB is { } a6) yield return ((v.X, v.Y, 5 - v.Side), d + a6);
					if (v.X > 0 && v.Side == 0) yield return ((v.X - 1, v.Y, 1), d + 1);
					if (v.X < w - 1 && v.Side == 1) yield return ((v.X + 1, v.Y, 0), d + 1);
					if (v.Y > 0 && v.Side == 2) yield return ((v.X, v.Y - 1, 3), d + 1);
					if (v.Y < h - 1 && v.Side == 3) yield return ((v.X, v.Y + 1, 2), d + 1);
				}

				(int X, int Y, int Side)[] GetSide(int side)
				{
					if (side < 2)
					{
						return [.. Enumerable.Range(0, h).Select((y) => (side == 0 ? 0 : w - 1, y, side))];
					}
					else
					{
						return [.. Enumerable.Range(0, w).Select((x) => (x, side == 2 ? 0 : h - 1, side))];
					}
				}

				var left = GetSide(0);
				var right = GetSide(1);
				var top = GetSide(2);
				var bottom = GetSide(3);

				long? lr = null, lt = null, lb = null, tb = null, tr = null, br = null;
				try
				{
					lr = Utils.Dijkstra(GetNeighbors, right.Contains, null, [.. left.Select((x) => (x, 0L))]).Distance;
				}
				catch
				{ }
				try
				{
					lt = Utils.Dijkstra(GetNeighbors, top.Contains, null, [.. left.Select((x) => (x, 0L))]).Distance;
				}
				catch
				{ }
				try
				{
					lb = Utils.Dijkstra(GetNeighbors, bottom.Contains, null, [.. left.Select((x) => (x, 0L))]).Distance;
				}
				catch
				{ }
				try
				{
					tb = Utils.Dijkstra(GetNeighbors, bottom.Contains, null, [.. top.Select((x) => (x, 0L))]).Distance;
				}
				catch
				{ }
				try
				{
					tr = Utils.Dijkstra(GetNeighbors, right.Contains, null, [.. top.Select((x) => (x, 0L))]).Distance;
				}
				catch
				{ }
				try
				{
					br = Utils.Dijkstra(GetNeighbors, right.Contains, null, [.. bottom.Select((x) => (x, 0L))]).Distance;
				}
				catch
				{ }

				v = (lr, lt, lb, tb, tr, br);
				lookup[(c, level)] = v;
				return v;
			}
		}

		return GetLengths('T', 9).LR!.Value;
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static string Part2(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		throw new NotImplementedException();
	}
}
