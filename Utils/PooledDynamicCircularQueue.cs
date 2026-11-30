using System.Buffers;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

public struct PooledDynamicCircularQueue<T> : IDisposable
{
	private T[]? _array;
	private int _start, _end /*exclusive*/;

	public readonly int Length
	{
		get
		{
			if (_array == null) return 0;
			var size = _end - _start;
			size += _array.Length * (size <= 0 ? 1 : 0);
			return size;
		}
	}

	private void ResizeIfNeeded(int newSize)
	{
		if (newSize == 0)
		{
			if (_array != null)
			{
				ArrayPool<T>.Shared.Return(_array);
				_array = null;
				_start = 0;
				_end = 0;
			}
			return;
		}

		if (_array == null)
		{
			_array = ArrayPool<T>.Shared.Rent(newSize);
			return;
		}

		int replacementSize = -1;
		bool replace = false;
		if ((uint)newSize > (uint)_array.Length)
		{
			replacementSize = (int)Math.Max(BitOperations.RoundUpToPowerOf2((uint)newSize), 4);
			replace = true;
		}
		else if ((uint)newSize * 2 < (uint)_array.Length && (uint)newSize * 4 < (uint)_array.Length)
		{
			if (_array.Length > 4)
			{
				replacementSize = (int)Math.Max(BitOperations.RoundUpToPowerOf2((uint)newSize * 2), 4);
				if (replacementSize < _array.Length) replace = true;
			}
		}
		if (replace)
		{
			var newArr = ArrayPool<T>.Shared.Rent(replacementSize);
			if (_end > _start)
			{
				var newEnd = _end - _start;
				_array.AsSpan()[_start.._end].CopyTo(newArr.AsSpan()[..newEnd]);
				_end = newEnd;
				_start = 0;
			}
			else if (_end == 0)
			{
				_end = _array.Length - _start;
				_array.AsSpan()[_start..].CopyTo(newArr.AsSpan()[.._end]);
				_start = 0;
			}
			else
			{
				var toEnd = _array.Length - _start;
				_array.AsSpan()[_start..].CopyTo(newArr.AsSpan()[..toEnd]);
				_array.AsSpan()[.._end].CopyTo(newArr.AsSpan()[toEnd..(toEnd + _end)]);
				_end += toEnd;
				_start = 0;
			}
			ArrayPool<T>.Shared.Return(_array);
			_array = newArr;
		}
	}

	public void Add(T value)
	{
		ResizeIfNeeded(Length + 1);
		_array![_end] = value;
		_end++;
		var arrLen = _array.Length;
		_end -= arrLen * (_end == arrLen ? 1 : 0);
	}

	public void AddRange(ReadOnlySpan<T> values)
	{
		if (values.Length > 0)
		{
			ResizeIfNeeded(Length + values.Length);
			var oldEnd = _end;
			_end += values.Length;
			var arrLen = _array!.Length;
			if (_end > arrLen)
			{
				_end -= arrLen;
				values[..(arrLen - oldEnd)].CopyTo(_array.AsSpan()[oldEnd..]);
				values[(arrLen - oldEnd)..].CopyTo(_array.AsSpan()[.._end]);
			}
			else
			{
				values.CopyTo(_array.AsSpan()[oldEnd.._end]);
				_end -= arrLen * (_end == arrLen ? 1 : 0);
			}
		}
	}

	public T Remove()
	{
		if (_array == null)
		{
			[StackTraceHidden, DoesNotReturn] static void Throw() => throw new InvalidOperationException("No elements to remove.");
			Throw();
		}

		var result = _array[_start];
		if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) _array[_start] = default!;
		_start++;
		var arrLen = _array.Length;
		_start -= arrLen * (_start == arrLen ? 1 : 0);
		_end -= arrLen * (_end == arrLen ? 1 : 0);
		ResizeIfNeeded(_start == _end ? 0 : Length);
		return result;
	}

	public void RemoveRange(Span<T> values)
	{
		if (values.Length > 0)
		{
			if (Length < values.Length)
			{
				[StackTraceHidden, DoesNotReturn] static void Throw() => throw new InvalidOperationException("Not enough elements to remove.");
				Throw();
			}

			var oldStart = _start;
			_start += values.Length;
			var arrLen = _array!.Length;
			if (_start > arrLen)
			{
				_start -= arrLen;
				_array.AsSpan()[oldStart..].CopyTo(values[..(arrLen - oldStart)]);
				if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) _array.AsSpan()[oldStart..].Clear();
				_array.AsSpan()[.._start].CopyTo(values[(arrLen - oldStart)..]);
				if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) _array.AsSpan()[.._start].Clear();
			}
			else
			{
				_array.AsSpan()[oldStart.._start].CopyTo(values);
				if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) _array.AsSpan()[oldStart.._start].Clear();
				_start -= arrLen * (_start == arrLen ? 1 : 0);
			}
			ResizeIfNeeded(_start == _end ? 0 : Length);
		}
	}

	public void RemoveRange(int amount)
	{
		if (amount > 0)
		{
			if (Length < amount)
			{
				[StackTraceHidden, DoesNotReturn] static void Throw() => throw new InvalidOperationException("Not enough elements to remove.");
				Throw();
			}

			var oldStart = _start;
			_start += amount;
			var arrLen = _array!.Length;
			if (_start > arrLen)
			{
				_start -= arrLen;
				if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) _array.AsSpan()[oldStart..].Clear();
				if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) _array.AsSpan()[.._start].Clear();
			}
			else
			{
				if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) _array.AsSpan()[oldStart.._start].Clear();
				_start -= arrLen * (_start == arrLen ? 1 : 0);
			}
			ResizeIfNeeded(_start == _end ? 0 : Length);
		}
		else if (amount < 0)
		{
			[StackTraceHidden, DoesNotReturn] static void Throw() => throw new InvalidOperationException("Amount to remove must be non-negative.");
			Throw();
		}
	}

	public void Clear() => Free();

	public void Free(bool clearArray = false)
	{
		if (_array != null)
		{
			ArrayPool<T>.Shared.Return(_array, clearArray);
			_array = null;
		}
		_start = 0;
		_end = 0;
	}

	//usually better to avoid try/finally & just call Free at end manually when an exception is not thrown
	[EditorBrowsable(EditorBrowsableState.Never)] public void Dispose() => Free();

	//unsafe APIs (lifetimes not checked / enforced):

	public readonly ref T this[int index]
	{
		get
		{
			[StackTraceHidden, DoesNotReturn] static void Throw() => throw new InvalidOperationException("Index is out of bounds.");
			if ((uint)index >= (uint)Length) Throw();
			return ref UnsafeGetRef(index);
		}
	}

	public readonly ref T UnsafeGetRef(int index)
	{
		if (_array == null) return ref Unsafe.NullRef<T>();
		var idx = _start + index;
		var arrLen = _array!.Length;
		idx -= arrLen * ((uint)idx >= (uint)arrLen ? 1 : 0);
		return ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_array), idx);
	}

	//note: 1 gives the end
	public readonly ref T UnsafeGetRefFromEnd(int index)
	{
		if (_array == null) return ref Unsafe.NullRef<T>();
		var idx = _end - index;
		var arrLen = _array!.Length;
		idx += arrLen * ((uint)idx < 0 ? 1 : 0);
		return ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_array), idx);
	}
}
