using System.Buffers;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

public static class Utils
{
	public static int AdjustIndex(int index, int start, int length)
	{
		return (int)Math.Min((uint)index, (uint)(length - start)) + start;
	}

	/// <summary>Enumerates occurrences of an exact character sequence in a span, or enumerates the spans between them when <paramref name="findInverse"/> is <see langword="true"/>.</summary>
	/// <param name="span">The span to enumerate.</param>
	/// <param name="search">The character sequence to find.</param>
	/// <param name="findInverse">Whether to enumerate spans between matches instead of the matches themselves.</param>
	/// <returns>An enumerator over matching or non-matching spans, depending on <paramref name="findInverse"/>.</returns>
	public static SpanSplitEnumerator SpanSplit(this ReadOnlySpan<char> span, ReadOnlySpan<char> search, bool findInverse)
	{
		return new(span, search, null, findInverse ? 1 : 0);
	}

	/// <summary>Enumerates occurrences of each character from a character sequence, or enumerates contiguous spans outside that character set when <paramref name="findInverse"/> is <see langword="true"/>.</summary>
	/// <param name="span">The span to enumerate.</param>
	/// <param name="search">The characters whose occurrences should be found.</param>
	/// <param name="findInverse">Whether to enumerate spans outside the matching character set instead of the matching characters.</param>
	/// <returns>An enumerator over matching or non-matching spans, depending on <paramref name="findInverse"/>.</returns>
	public static SpanSplitEnumerator SpanSplitAny(this ReadOnlySpan<char> span, ReadOnlySpan<char> search, bool findInverse)
	{
		return new(span, search, null, 2 | (findInverse ? 1 : 0));
	}

	/// <summary>Enumerates occurrences of a character in a span, or enumerates contiguous spans outside that character when <paramref name="findInverse"/> is <see langword="true"/>.</summary>
	/// <param name="span">The span to enumerate.</param>
	/// <param name="search">The character whose occurrences should be found.</param>
	/// <param name="findInverse">Whether to enumerate spans outside the character instead of the character occurrences.</param>
	/// <returns>An enumerator over matching or non-matching spans, depending on <paramref name="findInverse"/>.</returns>
	public static SpanSplitEnumerator SpanSplitAny(this ReadOnlySpan<char> span, in char search, bool findInverse)
	{
		return new(span, new(in search), null, 2 | (findInverse ? 1 : 0));
	}

	/// <summary>Enumerates occurrences of characters in a <see cref="SearchValues{T}"/> set, or enumerates contiguous spans outside that set when <paramref name="findInverse"/> is <see langword="true"/>.</summary>
	/// <param name="span">The span to enumerate.</param>
	/// <param name="searchValues">The set of characters whose occurrences should be found.</param>
	/// <param name="findInverse">Whether to enumerate spans outside the character set instead of matching characters.</param>
	/// <returns>An enumerator over matching or non-matching spans, depending on <paramref name="findInverse"/>.</returns>
	public static SpanSplitEnumerator SpanSplitAny(this ReadOnlySpan<char> span, SearchValues<char> searchValues, bool findInverse)
	{
		return new(span, default, searchValues, 2 | (findInverse ? 1 : 0));
	}

	public static void Transpose<T>(Span<T> memory, int width, int height, ref PooledList<T> temporaryStorage)
	{
		if ((ulong)width * (ulong)height != (uint)memory.Length)
		{
			[StackTraceHidden] static void Throw() => throw new ArgumentException("Expected width * height to equal the span's length");
			Throw();
		}
		if (width <= 1 || height <= 1) return;

		if (width == height)
		{
			var jWidth = 0;
			for (int j = 0; j < height; j++, jWidth += width)
			{
				var xIndex = jWidth + j;
				for (int i = j + 1; i < width; i++)
				{
					var tmp = memory[jWidth + i];
					memory[jWidth + i] = memory[xIndex += width];
					memory[xIndex] = tmp;
				}
			}
		}
		else
		{
			temporaryStorage.Clear();
			temporaryStorage.AddRange(memory);
			var iHeight = 0;
			for (int i = 0; i < width; i++, iHeight += height)
			{
				var jWidth = 0;
				for (int j = 0; j < height; j++, jWidth += width)
				{
					memory[iHeight + j] = temporaryStorage[jWidth + i];
				}
			}
			if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) temporaryStorage.Clear();
		}
	}

	//unchecked API
	public static void CopyMemoryForwards<T>(ref T reference, nuint length, nuint offset)
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
		static bool AllowsCopy(int size)
		{
			//if (!uint.IsPow2((uint)Unsafe.SizeOf<T>())) return true;
			int maxCopy;
			if (size <= 64 && Vector512.IsHardwareAccelerated) maxCopy = 64;
			else if (size <= 32 && Vector256.IsHardwareAccelerated) maxCopy = 32;
			else if (size <= 16 && Vector128.IsHardwareAccelerated) maxCopy = 16;
			else if (size <= 8 && (Vector64.IsHardwareAccelerated || IntPtr.Size >= 8)) maxCopy = 8;
			else maxCopy = 4;
			if (Unsafe.SizeOf<T>() * size <= maxCopy) return true;
			return false;
		}

		static void Impl<TCopy>(ref T reference, nuint length, nuint offset)
		{
			//Console.WriteLine($"X({Unsafe.SizeOf<TCopy>() / Unsafe.SizeOf<T>()}): '{MemoryMarshal.CreateSpan(ref reference, (int)(length + offset)).ToString().Replace('\0', ' ')}'");
			ref TCopy oneSectionFromStart = ref Unsafe.SubtractByteOffset(ref Unsafe.Add(ref Unsafe.As<T, TCopy>(ref reference), 1), Unsafe.SizeOf<T>());
			ref TCopy referenceCopy = ref Unsafe.Subtract(ref Unsafe.As<T, TCopy>(ref Unsafe.Add(ref reference, length)), 1);
			if (Unsafe.IsAddressGreaterThan(ref referenceCopy, ref Unsafe.As<T, TCopy>(ref reference)))
			{
				while (true)
				{
					Unsafe.AddByteOffset(ref referenceCopy, offset * (uint)Unsafe.SizeOf<T>()) = referenceCopy;
					//Console.WriteLine($"Y({Unsafe.SizeOf<TCopy>() / Unsafe.SizeOf<T>()}): '{MemoryMarshal.CreateSpan(ref reference, (int)(length + offset)).ToString().Replace('\0', ' ')}'");
					if (!Unsafe.IsAddressGreaterThan(ref referenceCopy, ref oneSectionFromStart)) break;
					referenceCopy = ref Unsafe.Subtract(ref referenceCopy, 1);
				}
			}
			ref TCopy finalReference = ref Unsafe.As<T, TCopy>(ref reference);
			Unsafe.AddByteOffset(ref finalReference, offset * (uint)Unsafe.SizeOf<T>()) = finalReference;
			//Console.WriteLine($"Z({Unsafe.SizeOf<TCopy>() / Unsafe.SizeOf<T>()}): '{MemoryMarshal.CreateSpan(ref reference, (int)(length + offset)).ToString().Replace('\0', ' ')}'");
		}

		if (length == 0 || offset == 0) return;

		if (AllowsCopy(64) && length >= 64 && offset >= 64) Impl<Copy64<T>>(ref reference, length, offset);
		else if (AllowsCopy(32) && length >= 32 && offset >= 32) Impl<Copy32<T>>(ref reference, length, offset);
		else if (AllowsCopy(16) && length >= 16 && offset >= 16) Impl<Copy16<T>>(ref reference, length, offset);
		else if (AllowsCopy(8) && length >= 8 && offset >= 8) Impl<Copy8<T>>(ref reference, length, offset);
		else if (AllowsCopy(4) && length >= 4 && offset >= 4) Impl<Copy4<T>>(ref reference, length, offset);
		else if (AllowsCopy(2) && length >= 2 && offset >= 2) Impl<Copy2<T>>(ref reference, length, offset);
		else Impl<T>(ref reference, length, offset);
	}

	//unchecked API
	public static void CopyMemoryBackwards<T>(ref T reference, nuint length, nuint offset)
	{
		[MethodImpl(MethodImplOptions.AggressiveInlining | MethodImplOptions.AggressiveOptimization)]
		static bool AllowsCopy(int size)
		{
			//if (!uint.IsPow2((uint)Unsafe.SizeOf<T>())) return true;
			int maxCopy;
			if (size <= 64 && Vector512.IsHardwareAccelerated) maxCopy = 64;
			else if (size <= 32 && Vector256.IsHardwareAccelerated) maxCopy = 32;
			else if (size <= 16 && Vector128.IsHardwareAccelerated) maxCopy = 16;
			else if (size <= 8 && (Vector64.IsHardwareAccelerated || IntPtr.Size >= 8)) maxCopy = 8;
			else maxCopy = 4;
			if (Unsafe.SizeOf<T>() * size <= maxCopy) return true;
			return false;
		}

		static void Impl<TCopy>(ref T reference, nuint length, nuint offset)
		{
			ref TCopy referenceCopy = ref Unsafe.As<T, TCopy>(ref reference);
			ref TCopy oneSectionMinusEnd = ref Unsafe.Subtract(ref Unsafe.As<T, TCopy>(ref Unsafe.Add(ref reference, length)), 1);
			while (Unsafe.IsAddressLessThan(ref referenceCopy, ref oneSectionMinusEnd))
			{
				referenceCopy = Unsafe.AddByteOffset(ref referenceCopy, offset * (uint)Unsafe.SizeOf<T>());
				referenceCopy = ref Unsafe.Add(ref referenceCopy, 1);
			}
			oneSectionMinusEnd = Unsafe.AddByteOffset(ref oneSectionMinusEnd, offset * (uint)Unsafe.SizeOf<T>());
		}

		if (length == 0 || offset == 0) return;

		if (AllowsCopy(64) && length >= 64 && offset >= 64) Impl<Copy64<T>>(ref reference, length, offset);
		else if (AllowsCopy(32) && length >= 32 && offset >= 32) Impl<Copy32<T>>(ref reference, length, offset);
		else if (AllowsCopy(16) && length >= 16 && offset >= 16) Impl<Copy16<T>>(ref reference, length, offset);
		else if (AllowsCopy(8) && length >= 8 && offset >= 8) Impl<Copy8<T>>(ref reference, length, offset);
		else if (AllowsCopy(4) && length >= 4 && offset >= 4) Impl<Copy4<T>>(ref reference, length, offset);
		else if (AllowsCopy(2) && length >= 2 && offset >= 2) Impl<Copy2<T>>(ref reference, length, offset);
		else Impl<T>(ref reference, length, offset);
	}

	[InlineArray(2)] private struct Copy2<T> { public T value; }
	[InlineArray(4)] private struct Copy4<T> { public T value; }
	[InlineArray(8)] private struct Copy8<T> { public T value; }
	[InlineArray(16)] private struct Copy16<T> { public T value; }
	[InlineArray(32)] private struct Copy32<T> { public T value; }
	[InlineArray(64)] private struct Copy64<T> { public T value; }

	public static nuint CountDifferentElements<T>(ReadOnlySpan<T> left, ReadOnlySpan<T> right)
	{
		if (left.Length != right.Length)
		{
			[StackTraceHidden] static void Throw() => throw new ArgumentException("Expected the lengths of the spans to be equal");
			Throw();
		}
		if (left.Length == 0) return 0;

		ref T leftRef = ref MemoryMarshal.GetReference(left), rightRef = ref MemoryMarshal.GetReference(right);
		nuint size = (uint)left.Length;

		if (Vector128<T>.IsSupported)
		{
			if (Vector512.IsHardwareAccelerated && size >= 64 / (uint)Unsafe.SizeOf<T>()) return Impl512(ref leftRef, ref rightRef, size);
			else if (Vector256.IsHardwareAccelerated && size >= 32 / (uint)Unsafe.SizeOf<T>()) return Impl256(ref leftRef, ref rightRef, size);
			else if (Vector128.IsHardwareAccelerated && size >= 16 / (uint)Unsafe.SizeOf<T>()) return Impl128(ref leftRef, ref rightRef, size);
			else if (Vector64.IsHardwareAccelerated && size >= 8 / (uint)Unsafe.SizeOf<T>()) return Impl64(ref leftRef, ref rightRef, size);
			else if (Vector128.IsHardwareAccelerated) return Impl128Small(ref leftRef, ref rightRef, size);
		}
		return ImplManual(ref leftRef, ref rightRef, size);

		static nuint Impl512(ref T left, ref T right, nuint size)
		{
			nuint sum = 0;
			var extra = (size * (uint)Unsafe.SizeOf<T>()) & 63;
			ref var lEnd = ref Unsafe.Add(ref left, size);
			if (extra > 0)
			{
				Vector512<T> l = Vector512.LoadUnsafe(ref left), r = Vector512.LoadUnsafe(ref right);
				sum += extra / (uint)Unsafe.SizeOf<T>() - (uint)BitOperations.PopCount(Vector512.ExtractMostSignificantBits(Vector512.Equals(l, r)) & ((1UL << ((int)extra / Unsafe.SizeOf<T>())) - 1));
				left = ref Unsafe.AddByteOffset(ref left, extra);
				right = ref Unsafe.AddByteOffset(ref right, extra);
			}
			while (Unsafe.IsAddressLessThan(ref left, ref lEnd))
			{
				sum += 64 / (uint)Unsafe.SizeOf<T>() - (uint)BitOperations.PopCount(Vector512.ExtractMostSignificantBits(Vector512.Equals(Vector512.LoadUnsafe(ref left), Vector512.LoadUnsafe(ref right))));
				left = ref Unsafe.AddByteOffset(ref left, 64);
				right = ref Unsafe.AddByteOffset(ref right, 64);
			}
			return sum;
		}

		static nuint Impl256(ref T left, ref T right, nuint size)
		{
			nuint sum = 0;
			var extra = (size * (uint)Unsafe.SizeOf<T>()) & 31;
			ref var lEnd = ref Unsafe.Add(ref left, size);
			if (extra > 0)
			{
				Vector256<T> l = Vector256.LoadUnsafe(ref left), r = Vector256.LoadUnsafe(ref right);
				sum += extra / (uint)Unsafe.SizeOf<T>() - (uint)BitOperations.PopCount(Vector256.ExtractMostSignificantBits(Vector256.Equals(l, r)) & ((1u << ((int)extra / Unsafe.SizeOf<T>())) - 1));
				left = ref Unsafe.AddByteOffset(ref left, extra);
				right = ref Unsafe.AddByteOffset(ref right, extra);
			}
			while (Unsafe.IsAddressLessThan(ref left, ref lEnd))
			{
				sum += 32 / (uint)Unsafe.SizeOf<T>() - (uint)BitOperations.PopCount(Vector256.ExtractMostSignificantBits(Vector256.Equals(Vector256.LoadUnsafe(ref left), Vector256.LoadUnsafe(ref right))));
				left = ref Unsafe.AddByteOffset(ref left, 32);
				right = ref Unsafe.AddByteOffset(ref right, 32);
			}
			return sum;
		}

		static nuint Impl128(ref T left, ref T right, nuint size)
		{
			nuint sum = 0;
			var extra = (size * (uint)Unsafe.SizeOf<T>()) & 15;
			ref var lEnd = ref Unsafe.Add(ref left, size);
			if (extra > 0)
			{
				Vector128<T> l = Vector128.LoadUnsafe(ref left), r = Vector128.LoadUnsafe(ref right);
				sum += extra / (uint)Unsafe.SizeOf<T>() - (uint)BitOperations.PopCount(Vector128.ExtractMostSignificantBits(Vector128.Equals(l, r)) & ((1u << ((int)extra / Unsafe.SizeOf<T>())) - 1));
				left = ref Unsafe.AddByteOffset(ref left, extra);
				right = ref Unsafe.AddByteOffset(ref right, extra);
			}
			while (Unsafe.IsAddressLessThan(ref left, ref lEnd))
			{
				sum += 16 / (uint)Unsafe.SizeOf<T>() - (uint)BitOperations.PopCount(Vector128.ExtractMostSignificantBits(Vector128.Equals(Vector128.LoadUnsafe(ref left), Vector128.LoadUnsafe(ref right))));
				left = ref Unsafe.AddByteOffset(ref left, 16);
				right = ref Unsafe.AddByteOffset(ref right, 16);
			}
			return sum;
		}

		static nuint Impl64(ref T left, ref T right, nuint size)
		{
			nuint sum = 0;
			var extra = (size * (uint)Unsafe.SizeOf<T>()) & 7;
			ref var lEnd = ref Unsafe.Add(ref left, size);
			if (extra > 0)
			{
				Vector64<T> l = Vector64.LoadUnsafe(ref left), r = Vector64.LoadUnsafe(ref right);
				sum += extra / (uint)Unsafe.SizeOf<T>() - (uint)BitOperations.PopCount(Vector64.ExtractMostSignificantBits(Vector64.Equals(l, r)) & ((1u << ((int)extra / Unsafe.SizeOf<T>())) - 1));
				left = ref Unsafe.AddByteOffset(ref left, extra);
				right = ref Unsafe.AddByteOffset(ref right, extra);
			}
			while (Unsafe.IsAddressLessThan(ref left, ref lEnd))
			{
				sum += 8 / (uint)Unsafe.SizeOf<T>() - (uint)BitOperations.PopCount(Vector64.ExtractMostSignificantBits(Vector64.Equals(Vector64.LoadUnsafe(ref left), Vector64.LoadUnsafe(ref right))));
				left = ref Unsafe.AddByteOffset(ref left, 8);
				right = ref Unsafe.AddByteOffset(ref right, 8);
			}
			return sum;
		}

		static nuint Impl128Small(ref T left, ref T right, nuint size)
		{
			Vector128<T> newLeft = default, newRight = default;
			Unsafe.CopyBlockUnaligned(ref Unsafe.As<Vector128<T>, byte>(ref newLeft), ref Unsafe.As<T, byte>(ref left), (uint)size * (uint)Unsafe.SizeOf<T>());
			Unsafe.CopyBlockUnaligned(ref Unsafe.As<Vector128<T>, byte>(ref newRight), ref Unsafe.As<T, byte>(ref right), (uint)size * (uint)Unsafe.SizeOf<T>());
			return 16 / (uint)Unsafe.SizeOf<T>() - (uint)BitOperations.PopCount(Vector128.ExtractMostSignificantBits(Vector128.Equals(newLeft, newRight)));
		}

		static nuint ImplManual(ref T left, ref T right, nuint size)
		{
			nuint sum = 0;
			ref T lEnd = ref Unsafe.Add(ref left, size);
			while (Unsafe.IsAddressLessThan(ref left, ref lEnd))
			{
				sum += Unsafe.BitCast<bool, byte>(EqualityComparer<T>.Default.Equals(left, right));
				left = ref Unsafe.Add(ref left, 1);
				right = ref Unsafe.Add(ref right, 1);
			}
			return sum;
		}
	}

	public static Span<char> ReadGrid(ReadOnlySpan<char> lines, ref PooledList<char> list, out int width, out int height)
	{
		list.Clear();
		width = -1;
		height = 0;

		foreach (var line in lines.EnumerateLines())
		{
			if (line.Length == 0) continue;
			else if (width < 0) width = line.Length;
			else if (width != line.Length)
			{
				[StackTraceHidden] static void Throw() => throw new Exception("Expected all lines to be the same width.");
				Throw();
			}

			list.AddRange(line);
			height++;
		}

		if (width < 0)
		{
			[StackTraceHidden] static void Throw() => throw new Exception("Expected at least 1 non-empty line.");
			Throw();
		}

		return list.Span;
	}

	public static char[] ReadGrid(ReadOnlySpan<char> lines, out int width, out int height)
	{
		PooledList<char> list = new();
		var g = ReadGrid(lines, ref list, out width, out height).ToArray();
		list.Free();
		return g;
	}

	public static Grid<string> ReadStringGridLoose(ReadOnlySpan<char> lines, char separatorChar = ' ')
	{
		// Loosely defined string grid separated by >= 1 spaces between each cell in a row
		int width = -1, height = 0;
		using PooledList<string> values = new();
		foreach (var line in lines.EnumerateLines())
		{
			var l = line.Trim(separatorChar);
			if (l.Length == 0) continue;
			var count = 0;
			while (true)
			{
				var idx = l.IndexOf(separatorChar);
				if (idx < 0) break;
				values.Add(l[..idx].ToString());
				count++;
				l = l[idx..];
				idx = l.IndexOfAnyExcept(separatorChar);
				if (idx < 0) break;
				l = l[idx..];
			}
			if (width < 0) width = count;
			else if (width != line.Length)
			{
				[StackTraceHidden] static void Throw() => throw new Exception("Expected all lines to be the same width.");
				Throw();
			}
			height++;
		}
		if (width < 0) width = 0;
		return new(values.Span.ToArray(), width, height);
	}

	public static Grid<string> ReadStringGridStrict(ReadOnlySpan<char> lines, char separatorChar = ' ')
	{
		// Strictly defined string grid separated columns of entirely >= 1 spaces - assumes '\n' line endings
		var eol = lines.IndexOf('\n');
		if (eol < 0) return ReadStringGridLoose(lines, separatorChar: separatorChar);
		if (lines.IndexOfAnyExcept('\n') < 0) return new([.. Enumerable.Repeat("", lines.Length)], 1, lines.Length);
		static void ThrowInvalid() => throw new Exception("Expected all lines to have the same length.");
		if (lines is [.., '\n']) lines = lines[..^1];
		if ((lines.Length + 1) % (eol + 1) != 0) ThrowInvalid();
		var numRows = (lines.Length + 1) / (eol + 1);
		for (int i = 1; i < numRows; i++)
		{
			if (lines[i * (eol + 1) - 1] != '\n') ThrowInvalid();
			if (lines.Slice(i * (eol + 1), eol).Contains('\n')) ThrowInvalid();
		}
		using PooledList<(int Start, int Length)> colRanges = new(stackalloc (int, int)[32]);
		var begun = -1;
		for (int i = 0; i < eol; i++)
		{
			bool isSeparator = false;
			if (lines[i] == separatorChar)
			{
				isSeparator = true;
				for (int j = 1; j < numRows; j++)
				{
					if (lines[j * (eol + 1) + i] != separatorChar)
					{
						isSeparator = false;
						break;
					}
				}
			}
			if (isSeparator)
			{
				if (begun >= 0)
				{
					colRanges.Add((begun, i - begun));
					begun = -1;
				}
			}
			else
			{
				if (begun < 0) begun = i;
			}
		}
		if (begun >= 0) colRanges.Add((begun, eol - begun));
		string[] arr = new string[colRanges.Count * numRows];
		for (int j = 0, k = 0; j < numRows; j++)
		{
			foreach (var (start, len) in colRanges.Span)
			{
				arr[k++] = lines.Slice(j * (eol + 1) + start, len).ToString();
			}
		}
		return new(arr, colRanges.Count, numRows);
	}

	public static string TransposeString(ReadOnlySpan<char> lines)
	{
		// Assumes '\n' line endings - appends a trailing newline if input had one
		var eol = lines.IndexOf('\n');
		if (eol < 0) eol = lines.Length;
		if (lines.IndexOfAnyExcept('\n') < 0) return "";
		static void ThrowInvalid() => throw new Exception("Expected all lines to have the same length.");
		bool hadTrailingEol = lines is [.., '\n'];
		if (hadTrailingEol) lines = lines[..^1];
		if ((lines.Length + 1) % (eol + 1) != 0) ThrowInvalid();
		var numRows = (lines.Length + 1) / (eol + 1);
		for (int i = 1; i < numRows; i++)
		{
			if (lines[i * (eol + 1) - 1] != '\n') ThrowInvalid();
			if (lines.Slice(i * (eol + 1), eol).Contains('\n')) ThrowInvalid();
		}
		return string.Create(eol * (numRows + 1) - (hadTrailingEol ? 0 : 1), lines, (buf, lines) =>
		{
			for (int j = 0, k = 0; j < eol; j++)
			{
				for (int i = 0; i < numRows; i++)
				{
					buf[k++] = lines[i * (eol + 1) + j];
				}
				if (k < buf.Length) buf[k++] = '\n';
			}
		});
	}

	public static string TransposeString(this string lines) => TransposeString(lines.AsSpan());

	//selectFirst means select first/last when true/false, when multiple values in values are equal to value

	private static int AdjustBinarySearchPosition<T>(ReadOnlySpan<T> values, T value, Comparer<T> comparer, int position, bool selectFirst)
	{
		if (position < 0) return position;
		if (selectFirst)
		{
			var diff = 1;
			while (position > 0)
			{
				var next = Math.Max(0, position - diff);
				if (comparer.Compare(values[next], value) != 0)
				{
					break;
				}
				position = next;
				diff *= 2;
			}
			while (position > 0 && diff > 1)
			{
				diff /= 2;
				var next = Math.Max(0, position - diff);
				if (comparer.Compare(values[next], value) == 0) position = next;
			}
			return position;
		}
		else
		{
			var diff = 1;
			while (position < values.Length - 1)
			{
				var next = Math.Min(values.Length - 1, position + diff);
				if (comparer.Compare(values[next], value) != 0)
				{
					break;
				}
				position = next;
				diff *= 2;
			}
			while (position > 0 && diff > 1)
			{
				diff /= 2;
				var next = Math.Min(values.Length - 1, position + diff);
				if (comparer.Compare(values[next], value) == 0) position = next;
			}
			return position;
		}
	}

	public static int BinarySearchWithPosition<T>(this ReadOnlySpan<T> values, T value, Comparison<T>? comparison = null, bool? selectFirst = null) where T : IComparable<T>
	{
		var comparer = comparison == null ? Comparer<T>.Default : Comparer<T>.Create(comparison);
		var idx = comparison == null ? values.BinarySearch(value) : values.BinarySearch(value, comparer);
		if (selectFirst != null) idx = AdjustBinarySearchPosition(values, value, comparer, idx, selectFirst.Value);
		return idx;
	}

	public static int BinarySearchRoundUp<T>(this ReadOnlySpan<T> values, T value, Comparison<T>? comparison = null, bool? selectFirst = null) where T : IComparable<T>
	{
		var position = BinarySearchWithPosition(values, value, comparison, selectFirst);
		if (position < 0) position = ~position;
		return position;
	}

	public static int BinarySearchRoundDown<T>(this ReadOnlySpan<T> values, T value, Comparison<T>? comparison = null, bool? selectFirst = null) where T : IComparable<T>
	{
		var position = BinarySearchWithPosition(values, value, comparison, selectFirst);
		if (position < 0) position = ~position - 1;
		return position;
	}

	public static (T Value, TDistance Distance) Dijkstra<T, TDistance>(Func<T, TDistance, IEnumerable<(T Value, TDistance Distance)>> neighborGenerator, Func<T, bool> isGoal, IEqualityComparer<T>? comparer, params ReadOnlySpan<(T Value, TDistance Distance)> initialValues)
	{
		PriorityQueue<(T, TDistance), TDistance> pq = new(initialValues.Length);
		HashSet<T> seen = new(comparer);
		foreach (var (value, dist) in initialValues) pq.Enqueue((value, dist), dist);
		while (pq.Count > 0)
		{
			var (val, dst) = pq.Dequeue();
			if (isGoal(val)) return (val, dst);
			if (!seen.Add(val)) continue;
			foreach (var (value, dist) in neighborGenerator(val, dst)) pq.Enqueue((value, dist), dist);
		}
		throw new UnreachableException("Dijkstra's algorithm failed");
	}

	public static (T[] Values, TDistance Distance) DijkstraAllPaths<T, TDistance>(Func<T, TDistance, IEnumerable<(T Value, TDistance Distance)>> neighborGenerator, Func<T, bool> isGoal, IEqualityComparer<T>? comparer, IEqualityComparer<T>? nodeComparer, Func<IEnumerable<T>, IEnumerable<T>>? nodesMerger, params ReadOnlySpan<(T Value, TDistance Distance)> initialValues) where TDistance : IComparisonOperators<TDistance, TDistance, bool> where T : notnull
	{
		PriorityQueue<(T, TDistance), TDistance> pq = new(initialValues.Length);
		HashSet<T> seen = new(comparer);
		HashSet<T> seenNodes = new(nodeComparer);
		foreach (var (value, dist) in initialValues) pq.Enqueue((value, dist), dist);
		bool solved = false;
		var minDistance = default(TDistance)!;
		List<T> solutions = [];
		nodesMerger ??= static (x) => x;
		Dictionary<T, List<T>> valuesPerDistance = new(nodeComparer);
		while (pq.Count > 0)
		{
			var dstToConsider = pq.Peek().Item2;
			valuesPerDistance.Clear();
			while (pq.Count > 0 && pq.Peek().Item2 == dstToConsider)
			{
				var (val, dst) = pq.Dequeue();
				if (solved && dst > minDistance)
				{
					break;
				}
				if (!seen.Add(val)) continue;
				if (isGoal(val))
				{
					if (!solved) minDistance = dst;
					solved = true;
					solutions.Add(val);
				}
				if (!solved && !seenNodes.Contains(val))
				{
					ref var values = ref CollectionsMarshal.GetValueRefOrAddDefault(valuesPerDistance, val, out _);
					(values ??= []).Add(val);
				}
			}
			if (solved) break;
			foreach (var (node, list) in valuesPerDistance)
			{
				var list2 = nodesMerger(list);
				seenNodes.Add(node);
				foreach (var node2 in list2)
				{
					foreach (var (value, dist) in neighborGenerator(node2, dstToConsider)) pq.Enqueue((value, dist), dist);
				}
			}
		}
		if (solved) return ([.. solutions], minDistance);
		throw new UnreachableException("Dijkstra's algorithm failed");
	}

	public static (T Value, TDistance Distance)[] DijkstraAllPathsWithAllDistances<T, TDistance>(Func<T, TDistance, IEnumerable<(T Value, TDistance Distance)>> neighborGenerator, Func<T, bool> isGoal, IEqualityComparer<T>? comparer, IEqualityComparer<T>? nodeComparer, Func<IEnumerable<T>, IEnumerable<T>>? nodesMerger, params ReadOnlySpan<(T Value, TDistance Distance)> initialValues) where TDistance : IComparisonOperators<TDistance, TDistance, bool> where T : notnull
	{
		PriorityQueue<(T, TDistance), TDistance> pq = new(initialValues.Length);
		HashSet<T> seen = new(comparer);
		HashSet<T> seenNodes = new(nodeComparer);
		foreach (var (value, dist) in initialValues) pq.Enqueue((value, dist), dist);
		List<(T, TDistance)> solutions = [];
		nodesMerger ??= static (x) => x;
		Dictionary<T, List<T>> valuesPerDistance = new(nodeComparer);
		while (pq.Count > 0)
		{
			var dstToConsider = pq.Peek().Item2;
			valuesPerDistance.Clear();
			while (pq.Count > 0 && pq.Peek().Item2 == dstToConsider)
			{
				var (val, dst) = pq.Dequeue();
				if (!seen.Add(val)) continue;
				if (isGoal(val)) solutions.Add((val, dst));
				if (!seenNodes.Contains(val))
				{
					ref var values = ref CollectionsMarshal.GetValueRefOrAddDefault(valuesPerDistance, val, out _);
					(values ??= []).Add(val);
				}
			}
			foreach (var (node, list) in valuesPerDistance)
			{
				var list2 = nodesMerger(list);
				seenNodes.Add(node);
				foreach (var node2 in list2)
				{
					foreach (var (value, dist) in neighborGenerator(node2, dstToConsider)) pq.Enqueue((value, dist), dist);
				}
			}
		}
		return [.. solutions];
	}

	public static (T Value, TDistance Distance) AStar<T, TDistance>(Func<T, TDistance, IEnumerable<(T Value, TDistance Distance)>> neighborGenerator, Func<T, bool> isGoal, Func<T, TDistance, TDistance> minCostToGoal, IEqualityComparer<T>? comparer, params ReadOnlySpan<(T Value, TDistance Distance)> initialValues) where TDistance : IAdditionOperators<TDistance, TDistance, TDistance>
	{
		PriorityQueue<(T, TDistance), TDistance> pq = new(initialValues.Length);
		HashSet<T> seen = new(comparer);
		foreach (var (value, dist) in initialValues) pq.Enqueue((value, dist), dist + minCostToGoal(value, dist));
		while (pq.Count > 0)
		{
			var (val, dst) = pq.Dequeue();
			if (isGoal(val)) return (val, dst);
			if (!seen.Add(val)) continue;
			foreach (var (value, dist) in neighborGenerator(val, dst)) pq.Enqueue((value, dist), dist + minCostToGoal(value, dist));
		}
		throw new UnreachableException("A* algorithm failed");
	}

	public static int GetCollectionHashCode<T>(this ReadOnlySpan<T> values)
	{
		HashCode c = new();
		c.Add(values.Length);
		foreach (var x in values) c.Add(x);
		return c.ToHashCode();
	}

	// Solve ax + by = gcd(a, b) - returns gcd(a, b)
	// Requires a >= b
	public static BigInteger ExtendedEuclidianAlgorithm(BigInteger a, BigInteger b, out BigInteger x, out BigInteger y)
	{
		// Ensure inputs are positive, and that a >= b
		if (a < b) return ExtendedEuclidianAlgorithm(b, a, out y, out x);

		// Standard extended euclidian algorithm:
		// We keep the following equations true at the end of every iteration: aOriginal * x + bOriginal * y = a, aOriginal * xNext + bOriginal * yNext = b.
		// We update a & b so that they strictly decrease, until b reaches 0, with a containing the gcd - like so: (a, b) = (b, a % b).
		// We then update x, y, xNext, yNext to keep the invariant.
		// This then gives us that aOriginal * x + bOriginal * y = gcd(aOriginal, bOriginal), as required.
		x = 1;
		y = 0;
		BigInteger xNext = 0, yNext = 1;
		while (!b.IsZero)
		{
			var (quo, rem) = BigInteger.DivRem(a, b);
			(x, xNext) = (xNext, x - quo * xNext);
			(y, yNext) = (yNext, y - quo * yNext);
			(a, b) = (b, rem);
		}

		// Return the gcd
		return a;
	}

	//solves aX + bY = x, cX + dY = y. works on rational T, not integer T.
	public static (T X, T Y) SolveSystemOfEquations<T>(T a, T b, T c, T d, T x, T y)
		where T : IAdditionOperators<T, T, T>, IMultiplyOperators<T, T, T>, ISubtractionOperators<T, T, T>, IDivisionOperators<T, T, T>, IMultiplicativeIdentity<T, T>, IAdditiveIdentity<T, T>, IEqualityOperators<T, T, bool>, IUnaryNegationOperators<T, T>, IUnaryPlusOperators<T, T>
	{
		checked
		{
			var den = a * d - b * c;
			var denInv = T.MultiplicativeIdentity / den;
			var resultX = (d * x - b * y) * denInv;
			var resultY = (a * y - c * x) * denInv;
			return (resultX, resultY);
		}
	}

	//solves Ax = y. works on rational T, not integer T.
	public static void SolveSystemOfEquations<T>(ReadOnlySpan<T> a, ReadOnlySpan<T> y, Span<T> x)
		where T : IAdditionOperators<T, T, T>, IMultiplyOperators<T, T, T>, ISubtractionOperators<T, T, T>, IDivisionOperators<T, T, T>, IMultiplicativeIdentity<T, T>, IAdditiveIdentity<T, T>, IEqualityOperators<T, T, bool>, IUnaryNegationOperators<T, T>, IUnaryPlusOperators<T, T>
	{
		//check parameters
		checked
		{
			ArgumentOutOfRangeException.ThrowIfNotEqual(x.Length, y.Length);
			ArgumentOutOfRangeException.ThrowIfNotEqual(a.Length, y.Length * y.Length);
		}

		//allocate storage
		PooledArray<T> buffer = new(default, a.Length + y.Length);
		var sp = buffer.Span;
		PooledArray<int> rowIndices = new(stackalloc int[16], y.Length);
		var rowIndicesSp = rowIndices.Span;
		for (int j = 0; j < y.Length; j++)
		{
			var src = a[(j * y.Length)..((j + 1) * y.Length)];
			var dst = sp[(j * (y.Length + 1))..((j + 1) * (y.Length + 1))];
			src.CopyTo(dst[..^1]);
			dst[^1] = y[j];
			rowIndicesSp[j] = j;
		}
		PooledArray<T> tmpRow = new();

		//normalise a column at a time into UT
		for (int c = 0; c < y.Length; c++)
		{
			//find first row with 0 not in this column
			var rowIdx = c;
			for (int i = c; i < y.Length; i++)
			{
				if (sp[c + i * (y.Length + 1)] != T.AdditiveIdentity)
				{
					rowIdx = i;
					break;
				}
			}

			//swap rows if required
			if (rowIdx != c)
			{
				(rowIndices[rowIdx], rowIndices[c]) = (rowIndices[c], rowIndices[rowIdx]);
				if (tmpRow.Length == 0) tmpRow = new(default, y.Length + 1);
				var tmpSp = tmpRow.Span;
				var src = sp[(c * (y.Length + 1))..((c + 1) * (y.Length + 1))];
				var dst = sp[(rowIdx * (y.Length + 1))..((rowIdx + 1) * (y.Length + 1))];
				src.CopyTo(tmpSp);
				dst.CopyTo(src);
				tmpSp.CopyTo(dst);
			}

			//divide row by its applicable coefficient
			var row = sp[(c * (y.Length + 1))..((c + 1) * (y.Length + 1))];
			var coefInv = checked(T.MultiplicativeIdentity / row[c]);
			row[c] = T.MultiplicativeIdentity;
			for (int i = c + 1; i <= y.Length; i++)
			{
				checked
				{
					row[i] *= coefInv;
				}
			}

			//subtract the row scaled (such that it gets a 0 in the position) from all following rows
			for (int r = c + 1; r < y.Length; r++)
			{
				var row2 = sp[(r * (y.Length + 1))..((r + 1) * (y.Length + 1))];
				var factor = row2[c];
				row2[c] = T.AdditiveIdentity;
				for (int i = c + 1; i <= y.Length; i++)
				{
					checked
					{
						row2[i] -= factor * row[i];
					}
				}
			}
		}

		//convert main matrix into identity matrix
		for (int c = y.Length - 1; c >= 0; c--)
		{
			var coef2 = sp[y.Length + c * (y.Length + 1)];

			//loop through each row
			for (int r = c - 1; r >= 0; r--)
			{
				var coef = sp[c + r * (y.Length + 1)];
				sp[c + r * (y.Length + 1)] = T.AdditiveIdentity;
				ref var coef2R = ref sp[y.Length + r * (y.Length + 1)];
				checked
				{
					coef2R -= coef * coef2;
				}
			}
		}

		//read out results
		for (int r = 0; r < y.Length; r++)
		{
			var coef = sp[y.Length + r * (y.Length + 1)];
			var idx = rowIndicesSp[r];
			x[idx] = coef;
		}

		//free memory
		buffer.Free(RuntimeHelpers.IsReferenceOrContainsReferences<T>());
		rowIndices.Free(RuntimeHelpers.IsReferenceOrContainsReferences<T>());
		tmpRow.Free(RuntimeHelpers.IsReferenceOrContainsReferences<T>());
	}

	private static class ModHelper<T> where T : INumber<T>
	{
		public static readonly bool IsIeee754Float = typeof(T).GetInterfaces().Any((x) => x.IsGenericType && x.GetGenericTypeDefinition() == typeof(IFloatingPointIeee754<>) && x.GetGenericArguments()[0] == typeof(T));
		public interface IImpl
		{
			T Mod(T left, T right);
		}
		public static readonly IImpl Impl = IsIeee754Float ? (IImpl)Activator.CreateInstance(typeof(FloatModHelper<>).MakeGenericType([typeof(T)]))! : new GenericModHelper<T>();
	}
	private sealed class GenericModHelper<T> : ModHelper<T>.IImpl where T : INumber<T>
	{
		public T Mod(T left, T right)
		{
			checked
			{
				var rem = left % right;
				if (T.IsPositive(rem) != T.IsPositive(right))
				{
					if (T.IsZero(rem))
					{
						rem = -rem;
					}
					else
					{
						var oldRem = rem;
						rem += right;
						if (rem == right) rem = oldRem;
					}
				}
				return rem;
			}
		}
	}
	private sealed class FloatModHelper<T> : ModHelper<T>.IImpl where T : IFloatingPointIeee754<T>
	{
		public T Mod(T left, T right)
		{
			var rem = T.Ieee754Remainder(left, right);
			if (T.IsPositive(rem) != T.IsPositive(right))
			{
				if (T.IsZero(rem))
				{
					rem = -rem;
				}
				else
				{
					rem += right;
					if (rem == right) rem = T.IsPositive(rem) ? T.BitDecrement(rem) : T.BitIncrement(rem);
				}
			}
			return rem;
		}
	}

	//useful modulus
	public static T Mod<T>(this T left, T right) where T : INumber<T>
	{
		if (T.IsZero(right)) throw new DivideByZeroException();
		return ModHelper<T>.Impl.Mod(left, right);
	}

	//chinese remainder theorem. remainder = actual (mod modulus).
	public static (BigInteger Remainder, BigInteger Modulus) ChineseRemainderTheorem(params ReadOnlySpan<(BigInteger Remainder, BigInteger Modulus)> values)
	{
		//check inputs
		for (int i = 0; i < values.Length; i++) ArgumentOutOfRangeException.ThrowIfZero(values[i].Modulus);
		if (values.Length == 0) return (0, 1);

		//get all the inputs
		PooledArray<(BigInteger Remainder, BigInteger Modulus)> valuesBuffer = new(default, values.Length);
		var sp = valuesBuffer.Span;
		for (int i = 0; i < values.Length; i++)
		{
			var (rem, mod) = values[i];
			mod = BigInteger.Abs(mod);
			rem = rem.Mod(mod);
			sp[i] = (rem, mod);
		}

		//simplify in pairs, until we have just 1 left
		while (sp.Length > 1)
		{
			var max = sp.Length >>> 1;
			var size = (sp.Length + 1) >>> 1;
			for (int i = 0; i < max; i++)
			{
				//get values to merge
				var (remA, modA) = sp[i * 2];
				var (remB, modB) = sp[i * 2 + 1];

				//run extended euclidian algorithm on them
				var gcd = ExtendedEuclidianAlgorithm(modA, modB, out var mA, out var mB);

				//deal with non-1 GCD case
				BigInteger additionalRem = 0;
				if (!gcd.IsOne)
				{
					var (quo1, rem1) = BigInteger.DivRem(remA, gcd);
					var (quo2, rem2) = BigInteger.DivRem(remB, gcd);
					if (rem1 != rem2) throw new Exception("Incompatible conditions for Chinese Remainder Theorem.");
					remA = quo1;
					remB = quo2;
					additionalRem = rem1;
				}

				//find solution
				var remC = remB * mA * modA + remA * mB * modB;
				var modC = gcd.IsOne ? (modA * modB) : (modA * (modB / gcd));
				if (!gcd.IsOne) remC = remC * gcd + additionalRem;
				remC = remC.Mod(modC);

				//store solution
				sp[i] = (remC, modC);
			}
			if (max != size) sp[max] = sp[^1];
		}

		//get our result
		var result = sp[0];

		//return the buffer
		valuesBuffer.Free(true);

		//return result
		return result;
	}

	//calculates how many times the value changes
	[OverloadResolutionPriority(1)]
	public static int RunLengthEncodingSize<T>(ReadOnlySpan<T> values)
	{
		if (values.Length == 0) return 0;
		var current = values[0];
		var sum = 1;
		for (int i = 1; i < values.Length; i++)
		{
			var next = values[i];
			if (EqualityComparer<T>.Default.Equals(current, next)) continue;
			current = next;
			sum++;
		}
		return sum;
	}

	//calculates how many times the value changes
	public static int RunLengthEncodingSize<T>(IEnumerable<T> values)
	{
		using var enumerator = values.GetEnumerator();
		if (!enumerator.MoveNext()) return 0;
		var current = enumerator.Current;
		var sum = 1;
		while (enumerator.MoveNext())
		{
			var next = enumerator.Current;
			if (EqualityComparer<T>.Default.Equals(current, next)) continue;
			current = next;
			sum++;
		}
		return sum;
	}

	//calls callback on provided x/y also
	public static void FloodFill<T>(this Grid<T> grid, int x, int y, Func<Cell<T>, bool> shouldFillInto, Func<Cell<T>, T> newValueProvider)
	{
		HashSet<(int X, int Y)> visited = [];
		LinkedList<(int X, int Y)> toVisit = [];
		toVisit.AddLast((x, y));
		while (toVisit.Count > 0)
		{
			(x, y) = toVisit.Last!.Value;
			toVisit.RemoveLast();
			if (x < 0 || y < 0 || x >= grid.Width || y >= grid.Height) continue;
			if (!visited.Add((x, y))) continue;
			var cell = grid[x, y];
			if (shouldFillInto(cell))
			{
				cell.Value = newValueProvider(cell);
				toVisit.AddLast((x + 1, y));
				toVisit.AddLast((x - 1, y));
				toVisit.AddLast((x, y + 1));
				toVisit.AddLast((x, y - 1));
			}
		}
	}

	//compares cell on provided x/y also
	public static void FloodFill<T>(this Grid<T> grid, int x, int y, T toReplace, T newValue)
	{
		HashSet<(int X, int Y)> visited = [];
		LinkedList<(int X, int Y)> toVisit = [];
		toVisit.AddLast((x, y));
		while (toVisit.Count > 0)
		{
			(x, y) = toVisit.Last!.Value;
			toVisit.RemoveLast();
			if (x < 0 || y < 0 || x >= grid.Width || y >= grid.Height) continue;
			if (!visited.Add((x, y))) continue;
			var cell = grid[x, y];
			if (EqualityComparer<T>.Default.Equals(cell.Value, toReplace))
			{
				cell.Value = newValue;
				toVisit.AddLast((x + 1, y));
				toVisit.AddLast((x - 1, y));
				toVisit.AddLast((x, y + 1));
				toVisit.AddLast((x, y - 1));
			}
		}
	}

	//note: for self-intersected shapes, we use even-odd rule, not winding rule
	public static void DrawShape<T>(this Grid<T> grid, T edgeValue, T insideValue, params ReadOnlySpan<(int X, int Y)> points)
	{
		if (points.Length < 2) throw new Exception("Requires at least 2 points.");
		int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
		(int X, int Y)? prevPt = null;
		foreach (var pt in points)
		{
			if (pt == prevPt) throw new Exception("Cannot have a point repeated in a row.");
			var (x, y) = pt;
			if (prevPt is var (x2, y2) && x2 != x && y2 != y) throw new Exception("Cannot have diagonal line.");
			prevPt = pt;
			minX = int.Min(minX, x);
			maxX = int.Max(maxX, x);
			minY = int.Min(minY, y);
			maxY = int.Max(maxY, y);
		}
		if (prevPt == points[0]) throw new Exception("Cannot have a point repeated in a row.");
		if (prevPt is var (x3, y3) && x3 != points[0].X && y3 != points[0].Y) throw new Exception("Cannot have diagonal line.");

		if (minX < 0 || minY < 0 || maxX >= grid.Width || maxY >= grid.Height) throw new Exception("Grid not large enough.");
		for (int y = minY; y <= maxY; y++)
		{
			for (int x = minX; x <= maxX; x++)
			{
				bool inside = false, onEdge = false;
				for (int i = 0; i < points.Length; i++)
				{
					var c1 = points[i];
					var c2 = i == points.Length - 1 ? points[0] : points[i + 1];
					if (c1.X == c2.X)
					{
						int min = int.Min(c1.Y, c2.Y);
						int max = int.Max(c1.Y, c2.Y);
						if (x == c1.X && y >= min && y <= max) onEdge = true;
						if (y >= min && y < max && x < c1.X) inside = !inside;
					}
					else
					{
						int min = int.Min(c1.X, c2.X);
						int max = int.Max(c1.X, c2.X);
						if (y == c1.Y && x >= min && x <= max) onEdge = true;
					}
				}

				if (onEdge) grid[x, y].Value = edgeValue;
				else if (inside) grid[x, y].Value = insideValue;
			}
		}
	}

	public static BigInteger LowestCommonMultiple(BigInteger a, BigInteger b)
	{
		if (a.IsZero || b.IsZero) return 0;
		a = BigInteger.Abs(a);
		b = BigInteger.Abs(b);
		return a * b / BigInteger.GreatestCommonDivisor(a, b);
	}

	public static BigInteger Product<T>(this IEnumerable<T> values) where T : IBinaryInteger<T>
	{
		return values.Aggregate((BigInteger)1, (x, y) => x * BigInteger.CreateChecked(y));
	}

	public static T2 Product<T1, T2>(this IEnumerable<T1> values, Func<T1, T2> selector) where T2 : IMultiplicativeIdentity<T2, T2>, IMultiplyOperators<T2, T2, T2>
	{
		return values.Aggregate(T2.MultiplicativeIdentity, (x, y) => x * selector(y));
	}

	private static readonly SearchValues<char> _numberSplits = SearchValues.Create("\r\n ,\t");

	public static TNumber[] FindNumbers<TNumber>(this ReadOnlySpan<char> s) where TNumber : ISpanParsable<TNumber>
	{
		PooledList<TNumber> tmp = new();

		foreach (var sp in s.SpanSplitAny(_numberSplits, findInverse: true))
		{
			if (sp.Length > 0) tmp.Add(TNumber.Parse(sp, CultureInfo.InvariantCulture));
		}

		var arr = tmp.Span.ToArray();
		tmp.Dispose();
		return arr;
	}

	public static TNumber[] FindNumbers<TNumber>(this string s) where TNumber : ISpanParsable<TNumber>
	{
		return s.AsSpan().FindNumbers<TNumber>();
	}

	// Range delimited by '-'.
	public static (TNumber Min, TNumber Max)[] FindRanges<TNumber>(this ReadOnlySpan<char> s) where TNumber : ISpanParsable<TNumber>
	{
		PooledList<(TNumber, TNumber)> tmp = new();

		foreach (var sp in s.SpanSplitAny(_numberSplits, findInverse: true))
		{
			if (sp.Length > 0)
			{
				var idx = sp[1..].IndexOf('-');
				TNumber min, max;
				if (idx >= 0)
				{
					min = TNumber.Parse(sp[..(1 + idx)], CultureInfo.InvariantCulture);
					max = TNumber.Parse(sp[(2 + idx)..], CultureInfo.InvariantCulture);
				}
				else
				{
					min = TNumber.Parse(sp, CultureInfo.InvariantCulture);
					max = min;
				}
				tmp.Add((min, max));
			}
		}

		var arr = tmp.Span.ToArray();
		tmp.Dispose();
		return arr;
	}

	// Range delimited by '-'.
	public static (TNumber Min, TNumber Max)[] FindRanges<TNumber>(this string s) where TNumber : ISpanParsable<TNumber>
	{
		return s.AsSpan().FindRanges<TNumber>();
	}

	public static void SplitByDoubleLF(this ReadOnlySpan<char> s, out ReadOnlySpan<char> first, out ReadOnlySpan<char> second)
	{
		var idx = s.IndexOf("\n\n");
		if (idx < 0) throw new ArgumentOutOfRangeException(nameof(s), "The input does not contain \\n\\n.");
		first = s[..idx];
		second = s[(idx + 2)..];
	}

	public static IEnumerable<(T Value, TPriority Priority)> UniformCostSearchEnumerate<T, TPriority>(IEnumerable<(T Value, TPriority Priority)> initialValues, Func<T, TPriority, IEnumerable<(T Value, TPriority Priority)>> childGenerator, IEqualityComparer<T>? equalityComparer = null, IComparer<TPriority>? priorityComparer = null)
	{
		PriorityQueue<T, TPriority> pq = new(priorityComparer);
		HashSet<T> seenValues = [with(equalityComparer)];
		foreach (var x in initialValues) pq.Enqueue(x.Value, x.Priority);
		while (pq.TryDequeue(out var x, out var p))
		{
			if (!seenValues.Add(x)) continue;
			yield return (x, p);
			foreach (var y in childGenerator(x, p))
			{
				if (seenValues.Contains(y.Value)) continue;
				pq.Enqueue(y.Value, y.Priority);
			}
		}
	}

	public static IEnumerable<T> UniformCostSearchEnumerateValues<T>(IEnumerable<T> initialValues, Func<T, long, IEnumerable<(T Value, long Priority)>> childGenerator, IEqualityComparer<T>? equalityComparer = null)
	{
		return UniformCostSearchEnumerate(initialValues.Select((x) => (x, 0L)), childGenerator, equalityComparer).Select((x) => x.Value);
	}

	[InlineArray(1)]
	private struct MergeRangesHelper<T> : IComparable<MergeRangesHelper<T>>
		where T : IBinaryInteger<T>
	{
		private (T Min, T Max) field;
		public readonly int CompareTo(MergeRangesHelper<T> other) => field.Min.CompareTo(other.field.Max);
	}

	public static void MergeRanges<T>(Span<(T Min, T Max)> source, List<(T Min, T Max)> result) where T : IBinaryInteger<T>
	{
		result.Clear();
		if (source.Length == 0) return;
		MemoryMarshal.CreateSpan(ref Unsafe.As<(T, T), MergeRangesHelper<T>>(ref MemoryMarshal.GetReference(source)), source.Length).Sort();
		var curMin = source[0].Min;
		var curMax = source[0].Max;
		foreach (var (min, max) in source[1..])
		{
			var cond = min <= curMax;
			if (!cond)
			{
				var x = min - T.One;
				if (x < min)
				{
					cond = x <= curMax;
				}
				else
				{
					var y = curMax + T.One;
					if (y > curMax) cond = min <= y;
				}
			}
			if (cond)
			{
				curMax = T.Max(curMax, max);
			}
			else
			{
				result.Add((curMin, curMax));
				curMin = min;
				curMax = max;
			}
		}
		result.Add((curMin, curMax));
	}

	public static void MergeRanges<T>(Span<(T Min, T Max)> source, ref PooledList<(T Min, T Max)> result) where T : IBinaryInteger<T>
	{
		result.Clear();
		if (source.Length == 0) return;
		MemoryMarshal.CreateSpan(ref Unsafe.As<(T, T), MergeRangesHelper<T>>(ref MemoryMarshal.GetReference(source)), source.Length).Sort();
		var curMin = source[0].Min;
		var curMax = source[0].Max;
		foreach (var (min, max) in source[1..])
		{
			var cond = min <= curMax;
			if (!cond)
			{
				var x = min - T.One;
				if (x < min)
				{
					cond = x <= curMax;
				}
				else
				{
					var y = curMax + T.One;
					if (y > curMax) cond = min <= y;
				}
			}
			if (cond)
			{
				curMax = T.Max(curMax, max);
			}
			else
			{
				result.Add((curMin, curMax));
				curMin = min;
				curMax = max;
			}
		}
		result.Add((curMin, curMax));
	}

	public static void MergeRanges<T>(List<(T Min, T Max)> source, List<(T Min, T Max)> result) where T : IBinaryInteger<T>
	{
		MergeRanges(CollectionsMarshal.AsSpan(source), result);
	}

	public static void MergeRanges<T>(List<(T Min, T Max)> source, ref PooledList<(T Min, T Max)> result) where T : IBinaryInteger<T>
	{
		MergeRanges(CollectionsMarshal.AsSpan(source), ref result);
	}

	public ref struct EnumerateIntervalsWithCriticalSplitsEnumerator<T>(ReadOnlySpan<(T Min, T Max)> span, ReadOnlySpan<T> criticalPoints, PooledArray<T> buffer) where T : IBinaryInteger<T>
	{
		private ReadOnlySpan<(T Min, T Max)> _span = span;
		private ReadOnlySpan<T> _criticalPoints = criticalPoints;
		private PooledArray<T> _buffer = buffer;
		private (T Min, T Max) _current;
		public readonly (T Min, T Max) Current => _current;
		private bool _doneAnyOnCurrent = false;

		[UnscopedRef]
		public ref EnumerateIntervalsWithCriticalSplitsEnumerator<T> GetEnumerator() => ref this;

		public void Dispose()
		{
			_span = default;
			_criticalPoints = default;
			_buffer.Dispose();
		}

		public bool MoveNext()
		{
			if (_span.Length == 0)
			{
				return false;
			}

			var (min, max) = _span[0];

			if (_doneAnyOnCurrent)
			{
				min = _current.Max + T.One;
			}

			var idx = _criticalPoints.IndexOfAnyInRange(min, max);

			if (idx < 0)
			{
				_current = (min, max);
				_doneAnyOnCurrent = false;
				_span = _span[1..];
				return true;
			}

			var value = _criticalPoints[idx];

			if (min == value)
			{
				_current = (min, min);
				_doneAnyOnCurrent = true;
				_criticalPoints = _criticalPoints[(idx + 1)..];
			}
			else
			{
				_current = (min, value - T.One);
				_doneAnyOnCurrent = true;
				_criticalPoints = _criticalPoints[idx..];
			}

			if (_current.Max == max)
			{
				_span = _span[1..];
				_doneAnyOnCurrent = false;
			}

			return true;
		}
	}

	[OverloadResolutionPriority(1)]
	public static EnumerateIntervalsWithCriticalSplitsEnumerator<T> EnumerateIntervalsWithCriticalSplits<T>(ReadOnlySpan<(T Min, T Max)> span, ReadOnlySpan<T> criticalPoints, Span<T> stackAlloc = default) where T : IBinaryInteger<T>
	{
		PooledArray<T> buf = default;
		for (int i = 0; i < criticalPoints.Length - 1; i++)
		{
			if (criticalPoints[i] > criticalPoints[i + 1])
			{
				buf = new(stackAlloc, criticalPoints.Length);
				criticalPoints.CopyTo(buf.Span);
				buf.Span.Sort();
				criticalPoints = buf.Span;
				break;
			}
		}

		return new(span, criticalPoints, buf);
	}

	public static EnumerateIntervalsWithCriticalSplitsEnumerator<T> EnumerateIntervalsWithCriticalSplits<T>(List<(T Min, T Max)> list, ReadOnlySpan<T> criticalPoints, Span<T> stackAlloc = default) where T : IBinaryInteger<T>
	{
		return EnumerateIntervalsWithCriticalSplits(CollectionsMarshal.AsSpan(list), criticalPoints, stackAlloc);
	}

	// TODO!!! Extend system of equations solver to support both singular and non-square matrices (giving some dummy value, like NaN, for unsolvable values).
}
