namespace Day6;

public class Program
{
	// Entry point
	const int day = 6;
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
	static int Part1(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		Dictionary<int, HashSet<int>> connections = [];
		foreach (var line in input.EnumerateLines())
		{
			var idx = line.IndexOf('-');
			var l = line[..idx];
			var r = line[(idx + 1)..];
			var i = int.Parse(l);
			if (!connections.TryGetValue(i, out var list)) connections.Add(i, list = []);
			foreach (var n in r.ToString().FindNumbers<int>())
			{
				if (!connections.TryGetValue(n, out var list2)) connections.Add(n, list2 = []);
				list.Add(n);
				list2.Add(i);
			}
		}
		while (connections.Count > 1)
		{
			var onEdgeOrCorner = connections.Where((x) => x.Value.Count < 4).Select((x) => x.Key).ToArray();
			foreach (var i in onEdgeOrCorner)
			{
				var list = connections[i];
				foreach (var n in list)
				{
					connections[n].Remove(i);
				}
				connections.Remove(i);
			}
		}
		return connections.Single().Key;
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static string Part2(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		Dictionary<int, HashSet<int>> connections = [];
		foreach (var line in input.EnumerateLines())
		{
			var idx = line.IndexOf('-');
			var l = line[..idx];
			var r = line[(idx + 1)..];
			var i = int.Parse(l);
			if (!connections.TryGetValue(i, out var list)) connections.Add(i, list = []);
			foreach (var n in r.ToString().FindNumbers<int>())
			{
				if (!connections.TryGetValue(n, out var list2)) connections.Add(n, list2 = []);
				list.Add(n);
				list2.Add(i);
			}
		}
		/*
		var d1 = Utils.Dijkstra((x, d) => connections[x].Select((y) => (y, d + 1)), (x) => x == 2026, null, [(1, 0)]).Distance;
		var d2 = Utils.Dijkstra((x, d) => connections[x].Select((y) => (y, d + 1)), (x) => x == 2026, null, [(2, 0)]).Distance;
		var d3 = Utils.Dijkstra((x, d) => connections[x].Select((y) => (y, d + 1)), (x) => x == 2026, null, [(3, 0)]).Distance;
		var p1 = Enumerable.Range(-d1, d1 * 2 + 1).SelectMany((x) => Enumerable.Range(-d1, d1 * 2 + 1).Select((y) => new Point(47 + x, 30 + y))).Where((pt) => int.Abs(pt.X - 47) + int.Abs(pt.Y - 30) == d1 && int.Abs(pt.X - 29) + int.Abs(pt.Y - 59) == d2 && int.Abs(pt.X - 56) + int.Abs(pt.Y - 35) == d3).ToArray();
		var p2 = p1.Where((p) => Enumerable.Range(0, 1 << (2 * connections[2026].Count)).SelectMany((x) =>
		{
			var n = connections[2026];
			var i1 = x % 4;
			var i2 = x / 4 % 4;
			var i3 = x / 16 % 4;
			var i4 = x / 64 % 4;
			var pts = n.Select((x, i) => (x, i switch
			{
				0 => i1,
				1 => i2,
				2 => i3,
				3 => i4,
			} switch
			{
				0 => p + new Size(0, 1),
				1 => p + new Size(0, -1),
				2 => p + new Size(1, 0),
				3 => p + new Size(-1, 0),
			})).ToArray();
			if (pts.Distinct().Count() != pts.Length) return [];
			return (IEnumerable<(int ID, Point Point)[]>)[pts];
		}).Any((pts) => pts.All((q) =>
		{
			var d1 = Utils.Dijkstra((x, d) => connections[x].Select((y) => (y, d + 1)), (x) => x == q.ID, null, [(1, 0)]).Distance;
			var d2 = Utils.Dijkstra((x, d) => connections[x].Select((y) => (y, d + 1)), (x) => x == q.ID, null, [(2, 0)]).Distance;
			var d3 = Utils.Dijkstra((x, d) => connections[x].Select((y) => (y, d + 1)), (x) => x == q.ID, null, [(3, 0)]).Distance;
			return int.Abs(q.Point.X - 47) + int.Abs(q.Point.Y - 30) == d1 && int.Abs(q.Point.X - 29) + int.Abs(q.Point.Y - 59) == d2 && int.Abs(q.Point.X - 56) + int.Abs(q.Point.Y - 35) == d3;
		}))).ToArray();
		return string.Join(" ", p2.Select((p) => $"{p.X},{p.Y}"));
		*/
		Dictionary<int, HashSet<int>> connectionsCopy = new(connections.Select((x) => new KeyValuePair<int, HashSet<int>>(x.Key, [.. x.Value])));
		List<(int ID, bool Edge)[]> eachStage = [];
		while (connections.Count > 0)
		{
			var onEdgeOrCorner = connections.Where((x) => x.Value.Count < 4).Select((x) => (x.Key, x.Value.Count == 3)).ToArray();
			if (onEdgeOrCorner.Count((x) => !x.Item2) != (connections.Count == 1 ? 1 : 4)) throw new Exception();
			foreach (var (i, _) in onEdgeOrCorner)
			{
				var list = connections[i];
				foreach (var n in list)
				{
					connections[n].Remove(i);
				}
				connections.Remove(i);
			}
			eachStage.Add(onEdgeOrCorner);
		}
		Dictionary<int, Point> locations = [];
		var middle = eachStage[^1][0].ID;
		locations[middle] = new(0, 0);
		var aroundMiddle = eachStage[^2];
		var right = aroundMiddle.First((x) => x.Edge).ID;
		locations[right] = new(1, 0);
		var bottom = aroundMiddle.First((x) => x.Edge && x.ID != right && connectionsCopy[x.ID].Any((y) => y != middle && connectionsCopy[y].Contains(right))).ID;
		locations[bottom] = new(0, 1);
		var top = aroundMiddle.Single((x) => x.Edge && x.ID != right && x.ID != bottom && connectionsCopy[x.ID].Any((y) => y != middle && connectionsCopy[y].Contains(right))).ID;
		locations[top] = new(0, -1);
		var left = aroundMiddle.Single((x) => x.Edge && x.ID != right && x.ID != bottom && x.ID != top && x.ID != right).ID;
		locations[left] = new(-1, 0);
		foreach (var (x, e) in aroundMiddle)
		{
			if (e) continue;
			var edges = connectionsCopy[x].Where(locations.ContainsKey).ToArray();
			if (edges.Length != 2) throw new Exception();
			var pos = edges.Aggregate(new Point(), (x, y) => new(x.X + locations[y].X, x.Y + locations[y].Y));
			locations[x] = pos;
		}
		var d = 1;
		foreach (var layer in ((IEnumerable<(int ID, bool Edge)[]>)eachStage).Reverse().Skip(2))
		{
			foreach (var (x, e) in layer)
			{
				if (!e) continue;
				var neighbor = connectionsCopy[x].Single((y) => locations.TryGetValue(y, out var pt) && int.Abs(pt.X) <= d && int.Abs(pt.Y) <= d);
				var nPt = locations[neighbor];
				if (int.Abs(nPt.X) == int.Abs(nPt.Y)) continue;
				if (int.Abs(nPt.X) == d)
				{
					nPt.X += int.Sign(nPt.X);
				}
				else
				{
					nPt.Y += int.Sign(nPt.Y);
				}
				locations[x] = nPt;
			}
			foreach (var (x, e) in layer)
			{
				if (e) continue;
				var edges = connectionsCopy[x].Where((y) => connectionsCopy[y].Count(locations.ContainsKey) == 2).ToArray();
				if (edges.Length != 2) throw new Exception();
				var nonCornerEdgeN = edges.Select((y) => connectionsCopy[y].Single((z) => locations.TryGetValue(z, out var pt) && (int.Abs(pt.X) != d || int.Abs(pt.Y) != d))).ToArray();
				var cornerEdge = locations[connectionsCopy[edges[0]].Where(locations.ContainsKey).Intersect(connectionsCopy[edges[1]].Where(locations.ContainsKey)).Single()];
				var pt1 = locations[nonCornerEdgeN[0]];
				var pt2 = locations[nonCornerEdgeN[1]];
				if (int.Abs(pt1.X) < d) pt1.X = cornerEdge.X;
				else pt1.Y = cornerEdge.Y;
				if (int.Abs(pt2.X) < d) pt2.X = cornerEdge.X;
				else pt2.Y = cornerEdge.Y;
				locations[edges[0]] = pt1;
				locations[edges[1]] = pt2;
				locations[x] = new Point(cornerEdge.X + int.Sign(cornerEdge.X), cornerEdge.Y + int.Sign(cornerEdge.Y));
			}
			d++;
		}
		if (locations.Select((x) => x.Value).Distinct().Count() != locations.Count) throw new Exception();
		if (locations.Any((x) => int.Abs(x.Value.X) > d || int.Abs(x.Value.Y) > d)) throw new Exception();
		var offset = (Size)new Point(47, 30) - (Size)locations[1];
		foreach (var i in locations.Keys)
		{
			locations[i] += offset;
		}
		var locationss = Enumerable.Range(0, 8).Select((x) =>
		{
			var flip = x >= 4;
			var rot = x % 4;
			Dictionary<int, Point> newLocations = [with(locations)];
			if (flip)
			{
				foreach (var i in locations.Keys)
				{
					var pt = newLocations[i];
					newLocations[i] = new Point(47 * 2 - pt.X, pt.Y);
				}
			}
			if (rot >= 2)
			{
				foreach (var i in locations.Keys)
				{
					var pt = newLocations[i];
					newLocations[i] = new Point(47 * 2, 30 * 2) - (Size)pt;
				}
			}
			if (rot % 2 == 1)
			{
				foreach (var i in locations.Keys)
				{
					var pt = newLocations[i];
					pt -= (Size)new Point(47, 30);
					pt = new(pt.Y, -pt.X);
					pt += (Size)new Point(47, 30);
					newLocations[i] = pt;
				}
			}
			return newLocations;
		});
		locations = locationss.Single((x) => x[2] == new Point(29, 59) && x[3] == new Point(56, 35));
		var p = locations[2026];
		return $"{p.X},{p.Y}";
	}
}
