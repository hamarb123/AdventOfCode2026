using System.Buffers;
using System.ComponentModel;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

public ref struct PooledList<T>
{
	private Span<T> _originalStackAllocation;
	private T[]? _arr;
	private int _count, _arrayCapacity;

	public PooledList(Span<T> stackAllocation)
	{
		_originalStackAllocation = stackAllocation;
	}

	public void EnsureCapacity(int capacity)
	{
		if (_arr == null)
		{
			if (_originalStackAllocation.Length >= capacity) return;
			else _arrayCapacity = (int)Math.Max((uint)_arrayCapacity, BitOperations.RoundUpToPowerOf2((uint)capacity));
		}
		else if (_arr.Length < capacity)
		{
			var newArr = ArrayPool<T>.Shared.Rent(capacity);
			Span.CopyTo(newArr.AsSpan()[.._count]);
			ArrayPool<T>.Shared.Return(_arr);
			_arr = newArr;
		}
	}

	private void EnsureCapacityNow(int capacity)
	{
		EnsureCapacity(capacity);
		if (_arr == null && capacity > _originalStackAllocation.Length)
		{
			var newArr = ArrayPool<T>.Shared.Rent(_arrayCapacity);
			var sp = Span;
			sp.CopyTo(newArr.AsSpan()[.._count]);
			if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) sp.Clear();
			_arr = newArr;
		}
	}

	public void ShrinkIfOptimal()
	{
		if (_arr != null)
		{
			if (_count <= _originalStackAllocation.Length >>> 1)
			{
				Span.CopyTo(_originalStackAllocation[.._count]);
				ArrayPool<T>.Shared.Return(_arr);
				_arr = null;
				_arrayCapacity = 0;
			}
			else if (_count <= _arr.Length >>> 1 && _arr.Length > 8)
			{
				var newArr = ArrayPool<T>.Shared.Rent(_count);
				Span.CopyTo(newArr.AsSpan()[.._count]);
				ArrayPool<T>.Shared.Return(_arr);
				_arr = newArr;
			}
		}
	}

	public void Free(bool clearArray = false)
	{
		_originalStackAllocation = default;
		if (_arr != null)
		{
			ArrayPool<T>.Shared.Return(_arr, clearArray);
			_arr = null;
		}
		_count = 0;
		_arrayCapacity = 0;
	}

	//usually better to avoid try/finally & just call Free at end manually when an exception is not thrown
	[EditorBrowsable(EditorBrowsableState.Never)] public void Dispose() => Free();

	public void Add(T value)
	{
		EnsureCapacityNow(_count + 1);
		Unsafe.Add(ref SpanRef, _count++) = value;
	}

	public void AddRange(ReadOnlySpan<T> values)
	{
		if (values.Length > 0)
		{
			EnsureCapacityNow(_count + values.Length);
			values.CopyTo(MemoryMarshal.CreateSpan(ref Unsafe.Add(ref SpanRef, _count), values.Length));
			_count += values.Length;
		}
	}

	public void Clear()
	{
		/*
		if (_arr != null)
		{
			ArrayPool<T>.Shared.Return(_arr);
			_arr = null;
		}
		else*/
		if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) Span.Clear();
		_count = 0;
		//_arrayCapacity = 0;
	}

	public readonly int Count => _count;
	public readonly int Capacity => _arr != null ? _arr.Length : _originalStackAllocation.Length;

	public void Insert(T value, int index)
	{
		if (index == _count)
		{
			Add(value);
		}
		else if ((uint)index > (uint)_count)
		{
			[StackTraceHidden] static void Exception() => throw new ArgumentOutOfRangeException(nameof(index), "Must be a non-negative integer between 0 and count.");
			Exception();
		}
		else
		{
			EnsureCapacityNow(_count + 1);
			ref var spRef = ref SpanRef;
			Utils.CopyMemoryForwards(ref Unsafe.Add(ref spRef, index), (uint)(_count - index), 1);
			for (int i = _count; i > index; i--) Unsafe.Add(ref spRef, i) = Unsafe.Add(ref spRef, i - 1);
			Unsafe.Add(ref spRef, index) = value;
			_count++;
		}
	}

	public void InsertRange(ReadOnlySpan<T> values, int index)
	{
		if (index == _count)
		{
			AddRange(values);
		}
		else if ((uint)index > (uint)_count)
		{
			[StackTraceHidden] static void Exception() => throw new ArgumentOutOfRangeException(nameof(index), "Must be a non-negative integer between 0 and count.");
			Exception();
		}
		else if (values.Length > 0)
		{
			EnsureCapacityNow(_count + values.Length);
			ref var spRef = ref SpanRef;
			Utils.CopyMemoryForwards(ref Unsafe.Add(ref spRef, index), (uint)(_count - index), (uint)values.Length);
			values.CopyTo(MemoryMarshal.CreateSpan(ref Unsafe.Add(ref spRef, index), values.Length));
			_count += values.Length;
		}
	}

	public readonly void Reverse() => Span.Reverse();
	public readonly void Sort() => Span.Sort();
	public readonly PooledArray<T> ToArray() => new PooledArray<T>() { _arr = _arr, _span = Span };

	public void RemoveAt(int index)
	{
		if ((uint)index >= (uint)_count)
		{
			[StackTraceHidden] static void Exception() => throw new ArgumentOutOfRangeException(nameof(index), "Must be a non-negative integer between 0 and count - 1.");
			Exception();
		}
		ref var spRef = ref SpanRef;
		var max = --_count;
		Utils.CopyMemoryBackwards(ref Unsafe.Add(ref spRef, index), (uint)(max - index), 1);
		if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) Unsafe.Add(ref spRef, max) = default!;
		//ShrinkIfOptimal();
	}

	public void RemoveRange(int index, int count)
	{
		if ((uint)index >= (uint)_count)
		{
			[StackTraceHidden] static void Exception() => throw new ArgumentOutOfRangeException(nameof(index), "Must be a non-negative integer between 0 and count - 1.");
			Exception();
		}
		if ((uint)index + (uint)count > (uint)_count)
		{
			[StackTraceHidden] static void Exception() => throw new ArgumentOutOfRangeException(nameof(index) + " + " + nameof(count), "Must be a non-negative integer between 0 and count.");
			Exception();
		}

		if (count == 0) return;
		ref var spRef = ref SpanRef;
		var max = _count -= count;
		Utils.CopyMemoryBackwards(ref Unsafe.Add(ref spRef, index), (uint)(max - index), (uint)count);
		if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) MemoryMarshal.CreateSpan(ref Unsafe.Add(ref spRef, max), count).Clear();
		//ShrinkIfOptimal();
	}

	//more unsafe APIs (mainly because lifetime of references is not enforced):

	public readonly ref T SpanRef => ref _arr != null ? ref MemoryMarshal.GetArrayDataReference(_arr) : ref MemoryMarshal.GetReference(_originalStackAllocation);
	public readonly Span<T> Span => MemoryMarshal.CreateSpan(ref SpanRef, _count);
	public readonly ref T this[int index] => ref Span[index];

	public void AddUnintialized(int length)
	{
		if (length < 0)
		{
			[StackTraceHidden] static void Exception() => throw new ArgumentOutOfRangeException(nameof(length), "Must be a non-negative integer between 0 and count - 1.");
			Exception();
		}

		EnsureCapacityNow(_count + length);
		_count += length;
	}

	public void InsertUninitialized(int index, int length)
	{
		if (index == _count)
		{
			AddUnintialized(length);
		}
		else if (length < 0)
		{
			[StackTraceHidden] static void Exception() => throw new ArgumentOutOfRangeException(nameof(length), "Must be a non-negative integer between 0 and count - 1.");
			Exception();
		}
		else if (length > 0)
		{
			EnsureCapacityNow(_count + length);
			Utils.CopyMemoryForwards(ref Unsafe.Add(ref SpanRef, index), (uint)(_count - index), (uint)length);
			_count += length;
		}
	}
}
