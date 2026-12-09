using Google.OrTools.Sat;

namespace Day9;

public class Program
{
	// Entry point
	const int day = 9;
	static void Main(string[] args)
	{
		bool checkSamples = true;
		bool twoParts = true;
		bool? runBenchmarks = false;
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
		PooledList<char> l = new(stackalloc char[128]); // Buffer
		var g = Utils.ReadGrid(input, ref l, out var w, out var h); // Read input as a grid with auto width & height detection
		var g2 = g.ToArray(); // Grid as array
		var grid = new Grid<char>(g2, w, h); // Grid as helper type

		bool oneFixed = true;
		while (oneFixed)
		{
			oneFixed = false;
			for (int j = 0; j < grid.Height; j++)
			{
				for (int i = 0; i < grid.Width; i++)
				{
					const int Left = 0, Up = 1, Right = 2, Down = 3;
					bool CanConnect(int x, int y, int dir)
					{
						if (x < 0 || y < 0 || x >= grid.Width || y >= grid.Height) return false;
						var v = grid[x, y].Value;
						if (v == '#') return false;
						if (v == '.') return true;
						if (v == '|') return dir is Up or Down;
						if (v == '-') return dir is Left or Right;
						if (v == 'F') return dir is Down or Right;
						if (v == '7') return dir is Down or Left;
						if (v == 'L') return dir is Up or Right;
						if (v == 'J') return dir is Up or Left;
						return false;
					}
					bool DoesConnect(int x, int y, int dir)
					{
						if (x < 0 || y < 0 || x >= grid.Width || y >= grid.Height) return false;
						var v = grid[x, y].Value;
						if (v == '#') return false;
						if (v == '.') return false;
						if (v == '|') return dir is Up or Down;
						if (v == '-') return dir is Left or Right;
						if (v == 'F') return dir is Down or Right;
						if (v == '7') return dir is Down or Left;
						if (v == 'L') return dir is Up or Right;
						if (v == 'J') return dir is Up or Left;
						return false;
					}
					{
						var v = grid[i, j].Value;
						if (v != '.') continue;
						bool canConnectUp = CanConnect(i, j - 1, Down), canConnectDown = CanConnect(i, j + 1, Up), canConnectLeft = CanConnect(i - 1, j, Right), canConnectRight = CanConnect(i + 1, j, Left);
						bool doesConnectUp = DoesConnect(i, j - 1, Down), doesConnectDown = DoesConnect(i, j + 1, Up), doesConnectLeft = DoesConnect(i - 1, j, Right), doesConnectRight = DoesConnect(i + 1, j, Left);
						if ((canConnectUp ? 1 : 0) + (canConnectDown ? 1 : 0) + (canConnectLeft ? 1 : 0) + (canConnectRight ? 1 : 0) == 2)
						{
							var newLetter = (canConnectUp, canConnectDown, canConnectLeft, canConnectRight) switch
							{
								(true, true, _, _) => '|',
								(true, false, true, _) => 'J',
								(true, false, false, true) => 'L',
								(_, true, true, _) => '7',
								(_, true, false, true) => 'F',
								_ => '-',
							};
							grid[i, j].Value = newLetter;
							oneFixed = true;
						}
						else if ((doesConnectUp ? 1 : 0) + (doesConnectDown ? 1 : 0) + (doesConnectLeft ? 1 : 0) + (doesConnectRight ? 1 : 0) == 2)
						{
							var newLetter = (doesConnectUp, doesConnectDown, doesConnectLeft, doesConnectRight) switch
							{
								(true, true, _, _) => '|',
								(true, false, true, _) => 'J',
								(true, false, false, true) => 'L',
								(_, true, true, _) => '7',
								(_, true, false, true) => 'F',
								_ => '-',
							};
							grid[i, j].Value = newLetter;
							oneFixed = true;
						}
					}
				}
			}
		}

		BigInteger sum = 0;
		for (int j = 0; j < grid.Height; j++)
		{
			for (int i = 0; i < grid.Width; i++)
			{
				var v = grid[i, j].Value;
				sum += v switch
				{
					'|' => 2,
					'-' => 3,
					'F' => 5,
					'7' => 7,
					'L' => 11,
					'J' => 13,
					_ => 0,
				} * (1 + (long)i * 1000 + j);
			}
		}
		l.Dispose();
		return sum;
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static BigInteger Part2(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		PooledList<char> l = new(stackalloc char[128]); // Buffer
		var g = Utils.ReadGrid(input, ref l, out var w, out var h); // Read input as a grid with auto width & height detection
		var g2 = g.ToArray(); // Grid as array
		var grid = new Grid<char>(g2, w, h); // Grid as helper type

		/*
		HashSet<(int X, int Y)> visitedPaths = [];
		bool RunGuess(Grid<char> grid, bool placeHash, Func<(Grid<char> Grid, bool IsRecursed), bool>? checker = null)
		{
			if (checker == null) checker = (_) => true;
			const int Left = 0, Up = 1, Right = 2, Down = 3;
			bool CanConnect(int x, int y, int dir)
			{
				if (x < 0 || y < 0 || x >= grid.Width || y >= grid.Height) return false;
				var v = grid[x, y].Value;
				if (v == '#') return false;
				if (v == '.') return true;
				if (v == '|') return dir is Up or Down;
				if (v == '-') return dir is Left or Right;
				if (v == 'F') return dir is Down or Right;
				if (v == '7') return dir is Down or Left;
				if (v == 'L') return dir is Up or Right;
				if (v == 'J') return dir is Up or Left;
				return false;
			}
			bool DoesConnect(int x, int y, int dir)
			{
				if (x < 0 || y < 0 || x >= grid.Width || y >= grid.Height) return false;
				var v = grid[x, y].Value;
				if (v == '#') return false;
				if (v == '.') return false;
				if (v == '|') return dir is Up or Down;
				if (v == '-') return dir is Left or Right;
				if (v == 'F') return dir is Down or Right;
				if (v == '7') return dir is Down or Left;
				if (v == 'L') return dir is Up or Right;
				if (v == 'J') return dir is Up or Left;
				return false;
			}
			bool IsValid()
			{
				visitedPaths.Clear();
				bool anyConnected = false;
				bool anyNotInConnected = false;
				bool anyDot = false;
				for (int j = 0; j < grid.Height; j++)
				{
					for (int i = 0; i < grid.Width; i++)
					{
						bool canConnectUp = CanConnect(i, j - 1, Down), canConnectDown = CanConnect(i, j + 1, Up), canConnectLeft = CanConnect(i - 1, j, Right), canConnectRight = CanConnect(i + 1, j, Left);
						bool doesConnectUp = DoesConnect(i, j - 1, Down), doesConnectDown = DoesConnect(i, j + 1, Up), doesConnectLeft = DoesConnect(i - 1, j, Right), doesConnectRight = DoesConnect(i + 1, j, Left);
						bool canConnectUp2 = CanConnect(i, j, Up), canConnectDown2 = CanConnect(i, j, Down), canConnectLeft2 = CanConnect(i, j, Left), canConnectRight2 = CanConnect(i, j, Right);
						bool doesConnectUp2 = DoesConnect(i, j, Up), doesConnectDown2 = DoesConnect(i, j, Down), doesConnectLeft2 = DoesConnect(i, j, Left), doesConnectRight2 = DoesConnect(i, j, Right);
						if ((doesConnectUp && !canConnectUp2) || (!canConnectUp && doesConnectUp2)) return false;
						if ((doesConnectDown && !canConnectDown2) || (!canConnectDown && doesConnectDown2)) return false;
						if ((doesConnectLeft && !canConnectLeft2) || (!canConnectLeft && doesConnectLeft2)) return false;
						if ((doesConnectRight && !canConnectRight2) || (!canConnectRight && doesConnectRight2)) return false;
						var v = grid[i, j].Value;
						if (v == '.') anyDot = true;
						if (v != '.' && v != '#' && !visitedPaths.Contains((i, j)))
						{
							if (anyConnected) return false;
							int i2 = i, j2 = j;
							v = grid[i2, j2].Value;
							var fromDir = -1;
							bool fail = false;
							bool MoveStep()
							{
								ReadOnlySpan<int> dirs = v switch
								{
									'|' => [Up, Down],
									'-' => [Left, Right],
									'F' => [Down, Right],
									'7' => [Down, Left],
									'L' => [Up, Right],
									'J' => [Up, Left],
									_ => [],
								};
								var idx = dirs.IndexOfAnyExcept(fromDir);
								if (idx < 0) return false;
								i2 += dirs[idx] switch
								{
									Left => -1,
									Right => 1,
									_ => 0,
								};
								j2 += dirs[idx] switch
								{
									Up => -1,
									Down => 1,
									_ => 0,
								};
								if (i2 < 0 || j2 < 0 || i2 >= grid.Width || j2 >= grid.Height)
								{
									fail = true;
									return false;
								}
								if (!visitedPaths.Add((i2, j2))) return false;
								v = grid[i2, j2].Value;
								fromDir = (dirs[idx] + 2) % 4;
								return true;
							}
							while (true)
							{
								if (MoveStep())
								{
									if (i2 == i && j2 == j)
									{
										anyConnected = true;
										break;
									}
								}
								else
								{
									anyNotInConnected = true;
									break;
								}
								if (fail) return false;
							}
							if (anyConnected && anyNotInConnected) return false;
						}
					}
				}
				if (!anyDot) return anyConnected;
				else return true;
			}
			bool oneFixed = true;
			List<(int X, int Y)> missed = [];
			while (oneFixed)
			{
				if (!checker((grid, false))) return false;
				if (!IsValid()) return false;
				oneFixed = false;
				missed.Clear();
				for (int j = 0; j < grid.Height; j++)
				{
					for (int i = 0; i < grid.Width; i++)
					{
						var v = grid[i, j].Value;
						if (v != '.') continue;
						bool canConnectUp = CanConnect(i, j - 1, Down), canConnectDown = CanConnect(i, j + 1, Up), canConnectLeft = CanConnect(i - 1, j, Right), canConnectRight = CanConnect(i + 1, j, Left);
						bool doesConnectUp = DoesConnect(i, j - 1, Down), doesConnectDown = DoesConnect(i, j + 1, Up), doesConnectLeft = DoesConnect(i - 1, j, Right), doesConnectRight = DoesConnect(i + 1, j, Left);
						if ((canConnectUp ? 1 : 0) + (canConnectDown ? 1 : 0) + (canConnectLeft ? 1 : 0) + (canConnectRight ? 1 : 0) == 2)
						{
							var newLetter = (canConnectUp, canConnectDown, canConnectLeft, canConnectRight) switch
							{
								(true, true, _, _) => '|',
								(true, false, true, _) => 'J',
								(true, false, false, true) => 'L',
								(_, true, true, _) => '7',
								(_, true, false, true) => 'F',
								_ => '-',
							};
							grid[i, j].Value = newLetter;
							oneFixed = true;
						}
						else if ((doesConnectUp ? 1 : 0) + (doesConnectDown ? 1 : 0) + (doesConnectLeft ? 1 : 0) + (doesConnectRight ? 1 : 0) == 2)
						{
							var newLetter = (doesConnectUp, doesConnectDown, doesConnectLeft, doesConnectRight) switch
							{
								(true, true, _, _) => '|',
								(true, false, true, _) => 'J',
								(true, false, false, true) => 'L',
								(_, true, true, _) => '7',
								(_, true, false, true) => 'F',
								_ => '-',
							};
							grid[i, j].Value = newLetter;
							oneFixed = true;
						}
						else if ((doesConnectUp ? 1 : 0) + (doesConnectDown ? 1 : 0) + (doesConnectLeft ? 1 : 0) + (doesConnectRight ? 1 : 0) > 2 && placeHash)
						{
							grid[i, j].Value = '#';
							oneFixed = true;
						}
						else if ((canConnectUp ? 1 : 0) + (canConnectDown ? 1 : 0) + (canConnectLeft ? 1 : 0) + (canConnectRight ? 1 : 0) < 2 && placeHash)
						{
							grid[i, j].Value = '#';
							oneFixed = true;
						}
						else
						{
							missed.Add((i, j));
						}
					}
				}
			}
			if (!IsValid()) return false;
			if (missed.Count > 0)
			{
				string guesses = "|-F7LJ";
				HashSet<(int Idx, char C)> s = [];
				HashSet<(int Idx, char C)> thisRun = [];
				Random.Shared.Shuffle(CollectionsMarshal.AsSpan(missed));
				for (int i = 0; i < missed.Count; i++)
				{
					var m = missed[i];
					a:
					foreach (var c in guesses)
					{
						foreach (var x in s)
						{
							if (x.Idx == i && x.C == c) continue a;
						}
						Grid<char> tmp = new([.. grid.Array], grid.Width, grid.Height);
						tmp[m.X, m.Y].Value = c;
						if (RunGuess(tmp, false, (x) =>
						{
							if (!x.IsRecursed)
							{
								for (int j = 0; j < missed.Count; j++)
								{
									if (i == j) continue;
									var c2 = grid[missed[j].X, missed[j].Y].Value;
									if (c2 is '.' or '#') continue;
									thisRun.Add((j, c2));
								}
							}
							return checker((x.Grid, true));
						}) && !tmp.Array.Contains('.'))
						{
							tmp.Array.CopyTo(grid.Array);
							return true;
						}
						foreach (var x in thisRun) s.Add(x);
						thisRun.Clear();
					}
				}
				if (placeHash)
				{
					Grid<char>? minimum = null;
					var minCount = int.MaxValue;
					HashSet<(int, int)> tried = [];
					foreach (var m in missed)
					{
						Grid<char> tmp = new([.. grid.Array], grid.Width, grid.Height);
						tmp[m.X, m.Y].Value = '#';
						if (RunGuess(tmp, true, (x) =>
						{
							foreach (var c in x.Grid)
							{
								if (c.Value == '#' && tried.Contains((c.X, c.Y)))
								{
									return false;
								}
							}
							return checker((x.Grid, true));
						}) && !tmp.Array.Contains('.'))
						{
							var ct = tmp.Array.AsSpan().Count('#');
							if (ct < minCount)
							{
								minCount = ct;
								minimum = tmp;
							}
						}
						tried.Add(m);
					}
					if (minimum is { })
					{
						minimum.Array.CopyTo(grid.Array);
						return true;
					}
				}
				return false;
			}
			else
			{
				return true;
			}
		}

		if (!RunGuess(grid, true)) throw new Exception();
		*/

		CpModel model = new();
		var circuit = model.AddCircuit();
		Grid<GridCell> grid2 = new(new GridCell[grid.Width * grid.Height], grid.Width, grid.Height);
		var id = 0;
		for (int j = 0; j < grid2.Height; j++)
		{
			for (int i = 0; i < grid2.Width; i++)
			{
				var c = grid2[i, j];
				c.Value.ID = id++;
				c.Value.GoingLeft = i > 0 ? model.NewBoolVar($"{i},{j}_go_l") : model.FalseLiteral();
				c.Value.GoingRight = i < grid2.Width - 1 ? model.NewBoolVar($"{i},{j}_go_r") : model.FalseLiteral();
				c.Value.GoingUp = j > 0 ? model.NewBoolVar($"{i},{j}_go_u") : model.FalseLiteral();
				c.Value.GoingDown = j < grid2.Height - 1 ? model.NewBoolVar($"{i},{j}_go_d") : model.FalseLiteral();
			}
		}
		int tmp = 0;
		LinearExpr sum = LinearExpr.Sum([]);
		for (int j = 0; j < grid2.Height; j++)
		{
			for (int i = 0; i < grid2.Width; i++)
			{
				var c = grid2[i, j];
				c.Value.FromLeft = i > 0 ? grid2[i - 1, j].Value.GoingRight : model.FalseLiteral();
				c.Value.FromRight = i < grid2.Width - 1 ? grid2[i + 1, j].Value.GoingLeft : model.FalseLiteral();
				c.Value.FromUp = j > 0 ? grid2[i, j - 1].Value.GoingDown : model.FalseLiteral();
				c.Value.FromDown = j < grid2.Height - 1 ? grid2[i, j + 1].Value.GoingUp : model.FalseLiteral();

				model.Add(LinearExpr.Sum([c.Value.GoingLeft, c.Value.GoingRight, c.Value.GoingDown, c.Value.GoingUp]) <= 1);
				model.Add(LinearExpr.Sum([c.Value.FromLeft, c.Value.FromRight, c.Value.FromDown, c.Value.FromUp]) <= 1);
				model.Add(LinearExpr.Sum([c.Value.FromLeft, c.Value.FromRight, c.Value.FromDown, c.Value.FromUp]) == LinearExpr.Sum([c.Value.GoingLeft, c.Value.GoingRight, c.Value.GoingDown, c.Value.GoingUp]));

				var hash = ToBoolVar(1 - LinearExpr.Sum([c.Value.GoingLeft, c.Value.GoingRight, c.Value.GoingDown, c.Value.GoingUp]));
				circuit.AddArc(c.Value.ID, c.Value.ID, hash);
				sum = LinearExpr.Sum([hash, sum]);

				if (i > 0)
				{
					circuit.AddArc(c.Value.ID, grid2[i - 1, j].Value.ID, c.Value.GoingLeft);
				}

				if (i < grid2.Width - 1)
				{
					circuit.AddArc(c.Value.ID, grid2[i + 1, j].Value.ID, c.Value.GoingRight);
				}

				if (j > 0)
				{
					circuit.AddArc(c.Value.ID, grid2[i, j - 1].Value.ID, c.Value.GoingUp);
				}

				if (j < grid2.Height - 1)
				{
					circuit.AddArc(c.Value.ID, grid2[i, j + 1].Value.ID, c.Value.GoingDown);
				}

				c.Value.Left = LinearExpr.Sum([c.Value.FromLeft, c.Value.GoingLeft]);
				c.Value.Right = LinearExpr.Sum([c.Value.FromRight, c.Value.GoingRight]);
				c.Value.Up = LinearExpr.Sum([c.Value.FromUp, c.Value.GoingUp]);
				c.Value.Down = LinearExpr.Sum([c.Value.FromDown, c.Value.GoingDown]);

				model.Add(c.Value.Left <= 1);
				model.Add(c.Value.Right <= 1);
				model.Add(c.Value.Up <= 1);
				model.Add(c.Value.Down <= 1);

				const int Left = 0, Up = 1, Right = 2, Down = 3;
				ReadOnlySpan<int> dirs = grid[i, j].Value switch
				{
					'|' => [Up, Down],
					'-' => [Left, Right],
					'F' => [Down, Right],
					'7' => [Down, Left],
					'L' => [Up, Right],
					'J' => [Up, Left],
					_ => [],
				};
				if (grid[i, j].Value != '.')
				{
					var left = ToBool(dirs.Contains(Left));
					var right = ToBool(dirs.Contains(Right));
					var up = ToBool(dirs.Contains(Up));
					var down = ToBool(dirs.Contains(Down));
					model.Add(left == c.Value.Left);
					model.Add(right == c.Value.Right);
					model.Add(up == c.Value.Up);
					model.Add(down == c.Value.Down);
				}

				BoolVar ToBoolVar(LinearExpr expr)
				{
					var v = model.NewBoolVar($"tmp{tmp++}");
					model.Add(expr != 0).OnlyEnforceIf(v);
					model.Add(expr == 0).OnlyEnforceIf(v.Not());
					return v;
				}

				LinearExpr ToBool(bool b)
				{
					return LinearExpr.Sum([b ? model.TrueLiteral() : model.FalseLiteral()]);
				}
			}
		}
		model.Minimize(sum);
		CpSolver solver = new CpSolver();
		CpSolverStatus status = solver.Solve(model);
		if (status != CpSolverStatus.Optimal && status != CpSolverStatus.Feasible)
		{
			throw new Exception(status.ToString());
		}
		for (int j = 0; j < grid.Height; j++)
		{
			for (int i = 0; i < grid.Width; i++)
			{
				var left = solver.Value(grid2[i, j].Value.Left) != 0;
				var right = solver.Value(grid2[i, j].Value.Right) != 0;
				var up = solver.Value(grid2[i, j].Value.Up) != 0;
				var down = solver.Value(grid2[i, j].Value.Down) != 0;
				grid[i, j].Value = (up, down, left, right) switch
				{
					(false, false, false, false) => '#',
					(true, true, _, _) => '|',
					(true, false, true, _) => 'J',
					(true, false, false, true) => 'L',
					(_, true, true, _) => '7',
					(_, true, false, true) => 'F',
					_ => '-',
				};
			}
		}

		BigInteger sum2 = 0;
		for (int j = 0; j < grid.Height; j++)
		{
			for (int i = 0; i < grid.Width; i++)
			{
				var v = grid[i, j].Value;
				sum2 += v switch
				{
					'|' => 2,
					'-' => 3,
					'F' => 5,
					'7' => 7,
					'L' => 11,
					'J' => 13,
					_ => 0,
				} * (1 + (long)i * 1000 + j);
			}
		}
		l.Dispose();
		return sum2;
	}

	struct GridCell
	{
		public int ID;
		public ILiteral GoingLeft;
		public ILiteral GoingRight;
		public ILiteral GoingUp;
		public ILiteral GoingDown;
		public ILiteral FromLeft;
		public ILiteral FromRight;
		public ILiteral FromUp;
		public ILiteral FromDown;
		public LinearExpr Left;
		public LinearExpr Right;
		public LinearExpr Up;
		public LinearExpr Down;
	}
}
