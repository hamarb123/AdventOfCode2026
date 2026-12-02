using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

/// <summary>
/// Not thread safe.
/// </summary>
public ref struct PuzzleResult
{
	private enum Kind
	{
		ReadOnlySpan,
		Int32,
		Int64,
		UInt32,
		UInt64,
		BigInteger,
		String,
		General,
	}

	private Kind _kind;
	private long _integerValue;
	private BigInteger _bigIntegerValue;
	private ReadOnlySpan<char> _spanValue;
	private object? _objectValue;

	public readonly override string ToString() => _kind switch
	{
		Kind.Int32 => ((int)_integerValue).ToString(CultureInfo.InvariantCulture),
		Kind.Int64 => _integerValue.ToString(CultureInfo.InvariantCulture),
		Kind.UInt32 => ((uint)_integerValue).ToString(CultureInfo.InvariantCulture),
		Kind.UInt64 => ((ulong)_integerValue).ToString(CultureInfo.InvariantCulture),
		Kind.BigInteger => _bigIntegerValue.ToString(CultureInfo.InvariantCulture),
		Kind.String => Unsafe.As<string?>(_objectValue)!,
		Kind.ReadOnlySpan => _spanValue.ToString(),
		_ => _objectValue switch
		{
			IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
			var o => o!.ToString() ?? "",
		}
	};

	public static implicit operator PuzzleResult(byte value) => (int)value;
	public static implicit operator PuzzleResult(sbyte value) => (int)value;
	public static implicit operator PuzzleResult(short value) => (int)value;
	public static implicit operator PuzzleResult(ushort value) => (int)value;
	public static implicit operator PuzzleResult(int value) => new() { _kind = Kind.Int32, _integerValue = (uint)value };
	public static implicit operator PuzzleResult(uint value) => new() { _kind = Kind.UInt32, _integerValue = value };
	public static implicit operator PuzzleResult(long value) => new() { _kind = Kind.Int64, _integerValue = value };
	public static implicit operator PuzzleResult(ulong value) => new() { _kind = Kind.UInt64, _integerValue = (long)value };
	public static implicit operator PuzzleResult(BigInteger value) => new() { _kind = Kind.BigInteger, _bigIntegerValue = value };
	public static implicit operator PuzzleResult(string value) => new() { _kind = Kind.String, _objectValue = value };
	public static implicit operator PuzzleResult(ReadOnlySpan<char> value) => new() { _kind = Kind.ReadOnlySpan, _spanValue = value };

	public PuzzleResult(object o) => (_kind, _objectValue) = (Kind.General, o);

	private static InlineArray3<((object? Object, long IntegerValue, BigInteger BigIntegerValue) State, InlineArray16<long>)> _volatileState;

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	public unsafe void ConsumeVolatilely()
	{
		switch (_kind)
		{
			case Kind.Int32 or Kind.Int64 or Kind.UInt32 or Kind.UInt64:
			{
				Volatile.Write(ref _volatileState[1].State.IntegerValue, _integerValue);
				break;
			}
			case Kind.BigInteger:
			{
				_volatileState[1].State.BigIntegerValue = _bigIntegerValue;
				Volatile.WriteBarrier();
				break;
			}
			case Kind.General or Kind.String:
			{
				Volatile.Write(ref _volatileState[1].State.Object, _objectValue);
				break;
			}
			case Kind.ReadOnlySpan:
			{
				Volatile.Write(ref _volatileState[1].State.IntegerValue, _spanValue.Length + (long)Unsafe.AsPointer(ref MemoryMarshal.GetReference(_spanValue)));
				break;
			}
		}
	}
}
