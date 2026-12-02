using System.Text;

namespace Day2;

class Program
{
	// Entry point
	static void Main(string[] args)
	{
		bool checkSamples = true;
		bool twoParts = true;
		bool? runBenchmarks = null;
		int day = 2;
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
	static string Part1Old(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		var p = 0;
		var s = "roygbv";
		foreach (var c in input)
		{
			var i = s.IndexOf(c);
			var next = p / 6 * 6 + i;
			if (next <= p) next += 6;
			p = next;
		}
		return $"{p}";
	}

	// Raw input, LF & fully trimmed input, LF & trailing-blank-line-trimmed input
	static string Part2Old(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		var s = "roygbv";
		var newInput = "";
		for (int i = 0; i > -s.Length; i--)
		{
			var c = i == 0 ? s[0] : s[i + 6];
			var ct = input.Count(c);
			newInput += new string(c, ct);
		}
		return Part1Old(newInput, newInput, newInput, null!, null!, null!);
	}

	[SkipLocalsInit]
	static int Part1(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		ref var input0 = ref MemoryMarshal.GetReference(inputUtf8.AsSpan());
		ref var curInput = ref input0;
		ref var inputEnd = ref Unsafe.Add(ref input0, (uint)input.Length);
		var cycles = 0;
		var withinCycle = 0;
		var hashBuf = new PooledArray<uint>(stackalloc uint[2048], input.Length / 4);
		var hashBufSp = hashBuf.Span;
		ref var curHashBuf = ref MemoryMarshal.GetReference(hashBufSp);
		if (input.Length >= Vector<byte>.Count)
		{
			ref var inputEndM2V = ref Unsafe.Subtract(ref inputEnd, Vector<byte>.Count);
			while (Unsafe.IsAddressLessThanOrEqualTo(ref curInput, ref inputEndM2V))
			{
				var vec = Vector.LoadUnsafe(ref curInput);
				var hash = Part1Helper.Hash(vec.As<byte, uint>());
				Vector.StoreUnsafe(hash, ref curHashBuf);
				curInput = ref Unsafe.Add(ref curInput, Vector<byte>.Count);
				curHashBuf = ref Unsafe.Add(ref curHashBuf, Vector<uint>.Count);
			}
		}
		if (input.Length >= sizeof(uint))
		{
			ref var endM4 = ref Unsafe.Subtract(ref inputEnd, sizeof(uint));
			while (Unsafe.IsAddressLessThanOrEqualTo(ref curInput, ref endM4))
			{
				var cur = Unsafe.ReadUnaligned<uint>(ref curInput);
				var hash = Part1Helper.Hash(cur);
				curHashBuf = hash;
				curInput = ref Unsafe.Add(ref curInput, sizeof(uint));
				curHashBuf = ref Unsafe.Add(ref curHashBuf, 1);
			}
		}
		curHashBuf = ref MemoryMarshal.GetReference(hashBufSp);
		ref var hashBufEnd = ref Unsafe.Add(ref curHashBuf, (uint)hashBufSp.Length);
		if (hashBufSp.Length >= 4)
		{
			ref var hashBufEndM4 = ref Unsafe.Subtract(ref hashBufEnd, 4);
			while (Unsafe.IsAddressLessThanOrEqualTo(ref curHashBuf, ref hashBufEndM4))
			{
				uint curHash0 = curHashBuf, curHash1 = Unsafe.Add(ref curHashBuf, 1), curHash2 = Unsafe.Add(ref curHashBuf, 2), curHash3 = Unsafe.Add(ref curHashBuf, 3);
				var (cyclesToAdd0, addIfLE0, newWithin0) = Part1Helper.GetStepUnsafe((int)curHash0);
				var (cyclesToAdd1, addIfLE1, newWithin1) = Part1Helper.GetStepUnsafe((int)curHash1);
				var (cyclesToAdd2, addIfLE2, newWithin2) = Part1Helper.GetStepUnsafe((int)curHash2);
				var (cyclesToAdd3, addIfLE3, newWithin3) = Part1Helper.GetStepUnsafe((int)curHash3);
				cycles += (cyclesToAdd0 + cyclesToAdd1) + (cyclesToAdd2 + cyclesToAdd3);
				var partial0 = ((uint)addIfLE0 <= withinCycle) ? 1 : 0;
				var partial1 = ((uint)addIfLE1 <= newWithin0) ? 1 : 0;
				var partial2 = ((uint)addIfLE2 <= newWithin1) ? 1 : 0;
				var partial3 = ((uint)addIfLE3 <= newWithin2) ? 1 : 0;
				withinCycle = newWithin3;
				cycles += (partial0 + partial1) + (partial2 + partial3);
				curHashBuf = ref Unsafe.Add(ref curHashBuf, 4);
			}
		}
		while (Unsafe.IsAddressLessThan(ref curHashBuf, ref hashBufEnd))
		{
			var (cyclesToAdd, addIfLE, newWithin) = Part1Helper.GetStepUnsafe((int)curHashBuf);
			cycles += cyclesToAdd;
			cycles += ((uint)addIfLE <= withinCycle) ? 1 : 0;
			withinCycle = newWithin;
			curHashBuf = ref Unsafe.Add(ref curHashBuf, 1);
		}
		while (Unsafe.IsAddressLessThan(ref curInput, ref inputEnd))
		{
			var i = curInput switch
			{
				(byte)'r' => 0,
				(byte)'o' => 1,
				(byte)'y' => 2,
				(byte)'g' => 3,
				(byte)'b' => 4,
				_ => 5,
			};
			cycles += ((uint)i <= withinCycle) ? 1 : 0;
			withinCycle = i;
			curInput = ref Unsafe.Add(ref curInput, 1);
		}
		hashBuf.Dispose();
		return cycles * 6 + withinCycle;
	}

	static class Part1Helper
	{
		[InlineArray(4096)]
		private struct InlineArray4096<T> { T field; }

		// State is packed like so:
		// Bottom 8 bits: the amount of cycles to add on
		// Next 4 bits: 0-5 for the spot where to add an extra cycle (if <= we add)
		// Next 4 bits: 0-5 for new spot
		private static readonly InlineArray4096<ushort> _states;
		static Part1Helper()
		{
			var s = "roygbv";
			_states[..].Fill(ushort.MaxValue);
			for (int i1 = 0; i1 < 6; i1++)
			{
				for (int i2 = 0; i2 < 6; i2++)
				{
					for (int i3 = 0; i3 < 6; i3++)
					{
						for (int i4 = 0; i4 < 6; i4++)
						{
							Span<byte> spByte = [(byte)s[i1], (byte)s[i2], (byte)s[i3], (byte)s[i4]];
							var hash = Hash(Unsafe.ReadUnaligned<uint>(ref spByte[0]));
							var addIfLE = i1;
							var newSpot = i4;
							var p = 5;
							var next = p / 6 * 6 + i1;
							if (next <= p) next += 6;
							p = next;
							next = p / 6 * 6 + i2;
							if (next <= p) next += 6;
							p = next;
							next = p / 6 * 6 + i3;
							if (next <= p) next += 6;
							p = next;
							next = p / 6 * 6 + i4;
							if (next <= p) next += 6;
							p = next;
							var cycles = p / 6 - 1;
							if (_states[(int)hash] != ushort.MaxValue) throw new Exception("Hash collision.");
							_states[(int)hash] = (ushort)(cycles | (addIfLE << 8) | (newSpot << 12));
						}
					}
				}
			}
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static uint Hash(uint value)
		{
			// Drop bottom 2 bits:
			value >>>= 2;

			// Keep only the next 3 bits:
			value &= 0x07070707;

			// These adjust like so:
			// value: 0b00000aaa00000bbb00000ccc00000ddd
			// value >> 5: 0b00000aaa00000bbb00000ccc000
			// value >> 10: 0b0000000000aaa00000bbb00000c
			// value >> 15: 0b000000000000000aaa00000bbb0
			// Which gives a unique value for any given one in the bottom 12 bits with the following
			var value1 = (value | (value >> 5)) & ((1u << 6) - 1);
			var value2 = ((value >> 10) | (value >> 15)) & (((1u << 6) - 1) << 6);
			value = value1 | value2;

			// Return it
			return value;
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector<uint> Hash(Vector<uint> values)
		{
			// Same logic as scalar case:
			values >>>= 2;
			values &= Vector.Create(0x07070707u);
			var values1 = (values | (values >> 5)) & Vector.Create((1u << 6) - 1);
			var values2 = ((values >> 10) | (values >> 15)) & Vector.Create(((1u << 6) - 1) << 6);
			values = values1 | values2;
			return values;
		}

		public static void EnsureLoaded() { }

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static (byte Cycles, byte AddIfLE, byte NewSpot) GetStepUnsafe(int hash)
		{
			var s = Unsafe.Add(ref Unsafe.AsRef(in _states[0]), (uint)hash);
			return ((byte)s, (byte)((s >>> 8) & 15), (byte)(s >>> 12));
		}
	}

	static int Part2(string input, string inputStringOriginal, string inputStringPartiallyNormalized, byte[] inputUtf8, byte[] inputStringOriginalUtf8, byte[] inputStringPartiallyNormalizedUtf8)
	{
		if (inputUtf8.Contains((byte)'o'))
		{
			return input.Length * 6 - 5;
		}
		else if (inputUtf8.Contains((byte)'y'))
		{
			return input.Length * 6 - 4;
		}
		else if (inputUtf8.Contains((byte)'g'))
		{
			return input.Length * 6 - 3;
		}
		else if (inputUtf8.Contains((byte)'b'))
		{
			return input.Length * 6 - 2;
		}
		else if (inputUtf8.Contains((byte)'v'))
		{
			return input.Length * 6 - 1;
		}
		else
		{
			return input.Length * 6;
		}
	}
}
