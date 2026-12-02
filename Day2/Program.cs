using System.Runtime.Intrinsics.X86;

namespace Day2;

public class Program
{
	// Entry point
	const int day = 2;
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
		Span<uint> buf = stackalloc uint[int.Max(Vector512<uint>.Count, Vector<uint>.Count) * 4];
		ref var buf0 = ref MemoryMarshal.GetReference(buf);
		/*if (Gfni.V512.IsSupported && Avx512BW.IsSupported)
		{
			if (input.Length >= Vector512<byte>.Count * 4)
			{
				ref var inputEndM4V = ref Unsafe.Subtract(ref inputEnd, Vector512<byte>.Count * 4);
				ref var endHash = ref Unsafe.Add(ref buf[0], Vector512<uint>.Count * 4);
				while (Unsafe.IsAddressLessThanOrEqualTo(ref curInput, ref inputEndM4V))
				{
					var vec1 = Vector512.LoadUnsafe(ref curInput);
					var vec2 = Vector512.LoadUnsafe(ref curInput, (uint)Vector512<byte>.Count);
					var vec3 = Vector512.LoadUnsafe(ref curInput, (uint)Vector512<byte>.Count * 2);
					var vec4 = Vector512.LoadUnsafe(ref curInput, (uint)Vector512<byte>.Count * 3);
					var hash1 = Part1Helper.Hash(vec1.AsUInt32());
					var hash2 = Part1Helper.Hash(vec2.AsUInt32());
					var hash3 = Part1Helper.Hash(vec3.AsUInt32());
					var hash4 = Part1Helper.Hash(vec4.AsUInt32());
					curInput = ref Unsafe.Add(ref curInput, Vector512<byte>.Count * 4);
					hash1.StoreUnsafe(ref buf0);
					hash2.StoreUnsafe(ref buf0, (uint)Vector512<uint>.Count);
					hash3.StoreUnsafe(ref buf0, (uint)Vector512<uint>.Count * 2);
					hash4.StoreUnsafe(ref buf0, (uint)Vector512<uint>.Count * 3);
					ref var curHashBuf = ref MemoryMarshal.GetReference(buf);
					while (Unsafe.IsAddressLessThan(ref curHashBuf, ref endHash))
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
			}
			if (input.Length >= Vector512<byte>.Count)
			{
				ref var inputEndM1V = ref Unsafe.Subtract(ref inputEnd, Vector512<byte>.Count);
				ref var endHash = ref Unsafe.Add(ref buf[0], Vector512<uint>.Count);
				while (Unsafe.IsAddressLessThanOrEqualTo(ref curInput, ref inputEndM1V))
				{
					var vec = Vector512.LoadUnsafe(ref curInput);
					var hash = Part1Helper.Hash(vec.AsUInt32());
					curInput = ref Unsafe.Add(ref curInput, Vector512<byte>.Count);
					hash.StoreUnsafe(ref buf0);
					ref var curHashBuf = ref MemoryMarshal.GetReference(buf);
					while (Unsafe.IsAddressLessThan(ref curHashBuf, ref endHash))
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
			}
		}
		else*/
		if (!Bmi2.IsSupported)
		{
			if (input.Length >= Vector<byte>.Count * 4)
			{
				ref var inputEndM4V = ref Unsafe.Subtract(ref inputEnd, Vector<byte>.Count * 4);
				ref var endHash = ref Unsafe.Add(ref buf[0], Vector<uint>.Count * 4);
				while (Unsafe.IsAddressLessThanOrEqualTo(ref curInput, ref inputEndM4V))
				{
					var vec1 = Vector.LoadUnsafe(ref curInput);
					var vec2 = Vector.LoadUnsafe(ref curInput, (uint)Vector<byte>.Count);
					var vec3 = Vector.LoadUnsafe(ref curInput, (uint)Vector<byte>.Count * 2);
					var vec4 = Vector.LoadUnsafe(ref curInput, (uint)Vector<byte>.Count * 3);
					var hash1 = Part1Helper.Hash(vec1.As<byte, uint>());
					var hash2 = Part1Helper.Hash(vec2.As<byte, uint>());
					var hash3 = Part1Helper.Hash(vec3.As<byte, uint>());
					var hash4 = Part1Helper.Hash(vec4.As<byte, uint>());
					curInput = ref Unsafe.Add(ref curInput, Vector<byte>.Count * 4);
					hash1.StoreUnsafe(ref buf0);
					hash2.StoreUnsafe(ref buf0, (uint)Vector<uint>.Count);
					hash3.StoreUnsafe(ref buf0, (uint)Vector<uint>.Count * 2);
					hash4.StoreUnsafe(ref buf0, (uint)Vector<uint>.Count * 3);
					ref var curHashBuf = ref MemoryMarshal.GetReference(buf);
					while (Unsafe.IsAddressLessThan(ref curHashBuf, ref endHash))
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
			}
			if (input.Length >= Vector<byte>.Count)
			{
				ref var inputEndM1V = ref Unsafe.Subtract(ref inputEnd, Vector<byte>.Count);
				ref var endHash = ref Unsafe.Add(ref buf[0], Vector<uint>.Count);
				while (Unsafe.IsAddressLessThanOrEqualTo(ref curInput, ref inputEndM1V))
				{
					var vec = Vector.LoadUnsafe(ref curInput);
					var hash = Part1Helper.Hash(vec.As<byte, uint>());
					curInput = ref Unsafe.Add(ref curInput, Vector<byte>.Count);
					hash.StoreUnsafe(ref buf0);
					ref var curHashBuf = ref MemoryMarshal.GetReference(buf);
					while (Unsafe.IsAddressLessThan(ref curHashBuf, ref endHash))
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
			}
		}
		if (input.Length >= sizeof(uint) * 4)
		{
			ref var endM16 = ref Unsafe.Subtract(ref inputEnd, sizeof(uint) * 4);
			while (Unsafe.IsAddressLessThanOrEqualTo(ref curInput, ref endM16))
			{
				var cur01 = Unsafe.ReadUnaligned<ulong>(ref curInput);
				var (hash0, hash1) = Part1Helper.Hash2(cur01);
				var cur23 = Unsafe.ReadUnaligned<ulong>(ref Unsafe.Add(ref curInput, 8));
				var (hash2, hash3) = Part1Helper.Hash2(cur23);
				curInput = ref Unsafe.Add(ref curInput, sizeof(uint) * 4);
				var (cyclesToAdd0, addIfLE0, newWithin0) = Part1Helper.GetStepUnsafe((int)hash0);
				var (cyclesToAdd1, addIfLE1, newWithin1) = Part1Helper.GetStepUnsafe((int)hash1);
				var (cyclesToAdd2, addIfLE2, newWithin2) = Part1Helper.GetStepUnsafe((int)hash2);
				var (cyclesToAdd3, addIfLE3, newWithin3) = Part1Helper.GetStepUnsafe((int)hash3);
				cycles += (cyclesToAdd0 + cyclesToAdd1) + (cyclesToAdd2 + cyclesToAdd3);
				var partial0 = ((uint)addIfLE0 <= withinCycle) ? 1 : 0;
				var partial1 = ((uint)addIfLE1 <= newWithin0) ? 1 : 0;
				var partial2 = ((uint)addIfLE2 <= newWithin1) ? 1 : 0;
				var partial3 = ((uint)addIfLE3 <= newWithin2) ? 1 : 0;
				withinCycle = newWithin3;
				cycles += (partial0 + partial1) + (partial2 + partial3);
			}
		}
		if (input.Length >= sizeof(uint))
		{
			ref var endM4 = ref Unsafe.Subtract(ref inputEnd, sizeof(uint));
			while (Unsafe.IsAddressLessThanOrEqualTo(ref curInput, ref endM4))
			{
				var cur = Unsafe.ReadUnaligned<uint>(ref curInput);
				var hash = Part1Helper.Hash(cur);
				curInput = ref Unsafe.Add(ref curInput, sizeof(uint));
				var (cyclesToAdd, addIfLE, newWithin) = Part1Helper.GetStepUnsafe((int)hash);
				cycles += cyclesToAdd;
				cycles += ((uint)addIfLE <= withinCycle) ? 1 : 0;
				withinCycle = newWithin;
			}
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
			if (Bmi2.IsSupported)
			{
				return Bmi2.ParallelBitExtract(value, 0x07070707 << 2);
			}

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
		public static (uint, uint) Hash2(ulong value01)
		{
			if (Bmi2.X64.IsSupported)
			{
				var r = Bmi2.X64.ParallelBitExtract(value01, 0x0707070707070707 << 2);
				return ((uint)(r & ((1 << 12) - 1)), (uint)(r >> 12));
			}

			return (Hash((uint)value01), Hash((uint)(value01 >> 32)));
		}

		[MethodImpl(MethodImplOptions.AggressiveInlining)]
		public static Vector512<uint> Hash(Vector512<uint> values)
		{
			if (Gfni.V512.IsSupported && Avx512BW.IsSupported)
			{
				// Shift and mask all bytes at once:
				// We shift each byte down by 2, mask off bits above the bottom 3, and shift every second back by 3 extra also - all done in 2 gfni instructions and a blend.
				// We then variably shift the top ushort back by 6, and then combine ushorts pairwise to get the final result.
				var shiftedAndMasked = Gfni.V512.GaloisFieldAffineTransform(values.AsByte(), Vector512.Create(0x0408100000000000).AsByte(), 0);
				var shiftedAndMasked2 = shiftedAndMasked.AsUInt16() >> 5;
				var blended = (shiftedAndMasked.AsUInt16() | shiftedAndMasked2) & Vector512.Create((ushort)0x00FF);
				return Avx512BW.MultiplyAddAdjacent(blended.AsInt16(), Vector512.Create((uint)((1 << 22) | 1)).AsInt16()).AsUInt32();
			}

			// Same logic as scalar case:
			values >>>= 2;
			values &= Vector512.Create(0x07070707u);
			var values1 = (values | (values >> 5)) & Vector512.Create((1u << 6) - 1);
			var values2 = ((values >> 10) | (values >> 15)) & Vector512.Create(((1u << 6) - 1) << 6);
			values = values1 | values2;
			return values;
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
