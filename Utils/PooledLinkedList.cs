using System.Buffers;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

public struct PooledLinkedList<T> : IDisposable
{
	private T[]? _valueArray;
	private int[]? _indexArray;
	private PooledDynamicCircularQueue<int> _freeQueue;
	private int _count;
	private int _first, _last; //stored as + 1 of value, so that none becomes 0

	[MemberNotNull(nameof(_valueArray))]
	[MemberNotNull(nameof(_indexArray))]
	private void EnsureRoom()
#pragma warning disable CS8774 // Member must have a non-null value when exiting.
	{
		//check if we already have enough
		var oldSize = _valueArray?.Length ?? 0;
		if (_count < oldSize) return;

		//expand to a larger array
		var newArr = ArrayPool<T>.Shared.Rent(oldSize + 1);
		if (_valueArray != null)
		{
			_valueArray.AsSpan().CopyTo(newArr.AsSpan()[.._valueArray.Length]);
			ArrayPool<T>.Shared.Return(_valueArray);
		}
		_valueArray = newArr;

		//ensure our index array is also expanded
		if ((_indexArray?.Length ?? 0) < _valueArray.Length * 2)
		{
			var newArrIdx = ArrayPool<int>.Shared.Rent(_valueArray.Length * 2);
			if (_indexArray != null)
			{
				_indexArray[..(oldSize * 2)].AsSpan().CopyTo(newArrIdx.AsSpan()[..(oldSize * 2)]);
				ArrayPool<int>.Shared.Return(_indexArray);
			}
			_indexArray = newArrIdx;
			newArrIdx.AsSpan()[(oldSize * 2)..].Clear();
		}

		//add to our free queue
		AddFree(oldSize, _valueArray.Length - oldSize);
	}
#pragma warning restore CS8774 // Member must have a non-null value when exiting.

	private int RemoveFirstFree()
	{
		ref int first = ref _freeQueue.UnsafeGetRef(0);
		var result = first;
		if (--_freeQueue.UnsafeGetRef(1) <= 0) _freeQueue.RemoveRange(2);
		else first++;
		return result;
	}

	private void AddFree(int index, int length)
	{
		if (length == 0) return;
		if (_freeQueue.Length == 0) _freeQueue.AddRange([index, length]);
		else
		{
			ref int lastIndex = ref _freeQueue.UnsafeGetRefFromEnd(2);
			ref int lastSize = ref _freeQueue.UnsafeGetRefFromEnd(1);
			if (lastIndex + lastSize == index) lastSize += length;
			else _freeQueue.AddRange([index, length]);
		}
	}

	//note: it's caller's responsibility to read a correct pair of previous and next
	private int AddImpl(T item, int previous, int next)
	{
		//add our new item
		EnsureRoom();
		var position = RemoveFirstFree();
		_count++;
		Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_valueArray), position) = item;
		ref var idxArrRef = ref MemoryMarshal.GetArrayDataReference(_indexArray);
		ref var pos1 = ref Unsafe.Add(ref idxArrRef, position * 2);
		pos1 = ~(previous + 1); //~ is used to ensure negative when a value is present, + 1 ensures that -1 becomes 0
		Unsafe.Add(ref pos1, 1) = next + 1; //+1 ensures that -1 becomes 0

		//update our other items
		if (previous >= 0)
		{
			pos1 = ref Unsafe.Add(ref idxArrRef, previous * 2);
			Unsafe.Add(ref pos1, 1) = position + 1;
		}
		else
		{
			_first = position + 1;
		}
		if (next >= 0)
		{
			pos1 = ref Unsafe.Add(ref idxArrRef, next * 2);
			pos1 = ~(position + 1);
		}
		else
		{
			_last = position + 1;
		}

		//return our position
		return position;
	}

	[MemberNotNull(nameof(_valueArray))]
	[MemberNotNull(nameof(_indexArray))]
	private readonly void Validate(int element)
	{
		if (!Exists(element))
		{
			[StackTraceHidden, DoesNotReturn] static void Throw() => throw new ArgumentOutOfRangeException(nameof(element), "Must be a valid element id.");
			Throw();
		}
	}

	[MemberNotNullWhen(true, nameof(_valueArray))]
	[MemberNotNullWhen(true, nameof(_indexArray))]
	public readonly bool Exists(int element)
	{
		var result = element >= 0 && element < (_valueArray?.Length ?? 0) && Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_indexArray!), element * 2) < 0;
		if (!result) Console.WriteLine($"{element >= 0} {element < (_valueArray?.Length ?? 0)} {element} {Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_indexArray!), element * 2)}");
		return result;
	}

	public int AddBefore(T item, int element)
	{
		//check if illegitimate element id
		Validate(element);

		//get the previous element to this one
		var prev = ~Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_indexArray), element * 2) - 1;

		//add it to the list
		return AddImpl(item, prev, element);
	}

	public int AddAfter(T item, int element)
	{
		//check if illegitimate element id
		Validate(element);

		//get the next element to this one
		var next = Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_indexArray), element * 2 + 1) - 1;

		//add it to the list
		return AddImpl(item, element, next);
	}

	public int AddFirst(T item)
	{
		//add it to the list
		return AddImpl(item, -1, _first - 1);
	}

	public int AddLast(T item)
	{
		//add it to the list
		return AddImpl(item, _last - 1, -1);
	}

	public readonly int Count => _count;

	public T Remove(int element)
	{
		//check if illegitimate element id
		Validate(element);

		//get previous and next
		ref var idxArrRef = ref MemoryMarshal.GetArrayDataReference(_indexArray);
		ref var _prev = ref Unsafe.Add(ref idxArrRef, element * 2);
		int prev = ~_prev - 1, next = Unsafe.Add(ref _prev, 1) - 1;

		//adjust previous and next values as required
		_prev = 0;
		if (prev >= 0) Unsafe.Add(ref idxArrRef, prev * 2 + 1) = next + 1;
		if (next >= 0) Unsafe.Add(ref idxArrRef, next * 2) = ~(prev + 1);

		//adjust first and last
		if (prev < 0) _first = next + 1;
		if (next < 0) _last = prev + 1;

		//remove element value, and update count
		ref var elem = ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_valueArray), element);
		var result = elem;
		if (RuntimeHelpers.IsReferenceOrContainsReferences<T>()) elem = default!;
		_count--;

		//if we just went empty, free all memory, otherwise add it to our free queue
		if (_count == 0) Free();
		else AddFree(element, 1);

		//return our result
		return result;
	}

	public T RemoveFirst() => Remove(_first - 1);
	public T RemoveLast() => Remove(_last - 1);

	public void Clear() => Free();

	public void Free(bool clearArray = false)
	{
		if (_valueArray != null)
		{
			ArrayPool<T>.Shared.Return(_valueArray, clearArray);
			_valueArray = null;
		}
		if (_indexArray != null)
		{
			ArrayPool<int>.Shared.Return(_indexArray, clearArray);
			_indexArray = null;
		}
		_freeQueue.Clear();
		_count = 0;
		_first = 0;
		_last = 0;
	}

	//usually better to avoid try/finally & just call Free at end manually when an exception is not thrown
	[EditorBrowsable(EditorBrowsableState.Never)] public void Dispose() => Free();

	public readonly ref T GetElementRef(int element)
	{
		Validate(element);
		return ref GetElementRefUnsafe(element);
	}

	public readonly ref T GetElementRefUnsafe(int element)
	{
		return ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(_valueArray!), element);
	}

	//note! for O(1) amortised, skipWhenSmall must be set to true
	public void Shrink(Span<int> elementsToMaintain = default, bool skipWhenSmall = false)
	{
		//get size, and check for skip conditions
		var size = _valueArray?.Length ?? 0;
		if (size == 0) return;
		if (skipWhenSmall && (ulong)_count * ((uint)BitOperations.Log2((uint)_count - 1) + 1) > (uint)size) return;

		//determine new size
		var newSize = _count;
		if (skipWhenSmall)
		{
			newSize = (int)BitOperations.RoundUpToPowerOf2((uint)newSize);
			newSize *= 2;
			newSize = (int)Math.Max((uint)newSize, 4);
		}
		if (newSize <= size) return;

		//create new arrays
		var newValues = ArrayPool<T>.Shared.Rent(newSize);
		var newIndices = ArrayPool<int>.Shared.Rent(newSize * 2);
		newIndices.AsSpan()[(_count * 2)..].Clear();
		_freeQueue.Clear();
		AddFree(_count, newValues.Length - _count);

		//setup index helpers
		PooledArray<int> elemsToMaintainMap = new(elementsToMaintain.Length <= 128 ? stackalloc int[128] : default, elementsToMaintain.Length);
		{
			int idx = 0;
			foreach (ref var x in elemsToMaintainMap.Span) x = idx++;
		}
		elementsToMaintain.Sort(elemsToMaintainMap.Span);
		PooledArray<int> oldNewMap = new(size <= 128 ? stackalloc int[128] : default, size);

		//copy values over
		int elementsToMaintainIdx = 0, curElemToMaintain = elementsToMaintain.Length > 0 ? elementsToMaintain[0] : -1;
		ref T firstElementOld = ref MemoryMarshal.GetArrayDataReference(_valueArray!);
		ref int firstIndexOld = ref MemoryMarshal.GetArrayDataReference(_indexArray!);
		ref T firstElementNew = ref MemoryMarshal.GetArrayDataReference(newValues);
		ref int firstIndexNew = ref MemoryMarshal.GetArrayDataReference(newIndices);
		for (int oldIdx = 0, newIdx = 0; newIdx < _count; oldIdx++)
		{
			//update element to maintain if matching
			while (oldIdx == curElemToMaintain)
			{
				elementsToMaintain[elementsToMaintainIdx++] = newIdx;
				curElemToMaintain = elementsToMaintain.Length > elementsToMaintainIdx ? elementsToMaintain[elementsToMaintainIdx] : -1;
			}

			//check if we have an element
			if (Unsafe.Add(ref firstIndexOld, oldIdx * 2) >= 0)
			{
				//copy value
				Unsafe.Add(ref firstElementNew, newIdx) = Unsafe.Add(ref firstElementOld, oldIdx);

				//read indexes out
				var prev = ~Unsafe.Add(ref firstIndexOld, oldIdx * 2) - 1;
				var next = Unsafe.Add(ref firstIndexOld, oldIdx * 2) - 1;

				//add our index to the map
				oldNewMap[oldIdx] = newIdx;

				//write our new index values if possible
				if (prev <= oldIdx)
				{
					if (prev >= 0)
					{
						prev = oldNewMap[prev];
						Unsafe.Add(ref firstIndexNew, prev * 2 + 1) = newIdx + 1;
					}
					Unsafe.Add(ref firstIndexNew, newIdx * 2) = ~(prev + 1);
				}
				if (next <= oldIdx)
				{
					if (next >= 0)
					{
						next = oldNewMap[next];
						Unsafe.Add(ref firstIndexNew, prev * 2) = ~(newIdx + 1);
					}
					Unsafe.Add(ref firstIndexNew, newIdx * 2 + 1) = next + 1;
				}

				//update new index
				newIdx++;
			}
		}

		//update pooled arrays
		ArrayPool<T>.Shared.Return(_valueArray!);
		ArrayPool<int>.Shared.Return(_indexArray!);
		_valueArray = newValues;
		_indexArray = newIndices;
		if (_first > 0) _first = oldNewMap[_first - 1] + 1;
		if (_last > 0) _last = oldNewMap[_last - 1] + 1;

		//sort elements to maintain back and free temporary memory
		elemsToMaintainMap.Span.Sort(elementsToMaintain);
		elemsToMaintainMap.Free();
		oldNewMap.Free();
	}

	public int? Previous(int element)
	{
		Validate(element);
		var result = ~_indexArray[element * 2] - 1;
		return result >= 0 ? result : null;
	}

	public int? Next(int element)
	{
		Validate(element);
		var result = _indexArray[element * 2 + 1] - 1;
		return result >= 0 ? result : null;
	}

	public int? First() => _first > 0 ? _first - 1 : null;
	public int? Last() => _last > 0 ? _last - 1 : null;

	public readonly void PrintDebug()
	{
		Console.WriteLine($"{_count} {_first} {_last}");
		if (_valueArray != null) foreach (var x in _valueArray) Console.Write(x?.ToString() + ", ");
		Console.WriteLine();
		if (_indexArray != null) foreach (var x in _indexArray) Console.Write(x + ", ");
		Console.WriteLine();
		for (int idx = 0; idx < _freeQueue.Length; idx++) Console.Write(_freeQueue[idx] + ", ");
		Console.WriteLine();
		Console.WriteLine();
	}
}
