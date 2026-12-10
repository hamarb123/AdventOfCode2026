using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

public sealed class Grid<T> : IEnumerable<Cell<T>>
{
	public T[] Array { get; }
	public int Width { get; }
	public int Height { get; }

	public Grid(T[] array, int width, int height)
	{
		Array = array;
		Width = width;
		Height = height;
		if (array.Length != checked(width * height)) throw new ArgumentException("Array size mismatch.");
		array.AsSpan(); // Check type
	}

	public Cell<T> this[int x, int y] => new(this, x, y);
	public Cell<T> this[Point pt] => new(this, pt.X, pt.Y);
	public Cell<T> this[(int X, int Y) pt] => new(this, pt.X, pt.Y);

	private struct EnumeratorState
	{
		public int ExcludeX, ExcludeY, MinX, MaxX, MinY, MaxY, CurX, CurY, MaxDist;
		public Grid<T> Grid;
	}

	public struct StandardCellEnumerator //: IRSEnumerable<StandardCellEnumerator, Cell<T>>
	{
		private EnumeratorState _state;

		[UnscopedRef]
		public ref StandardCellEnumerator GetEnumerator() => ref this;

		public bool MoveNext()
		{
			if (_state.CurY < 0)
			{
				return false;
			}

			if (_state.CurX < 0)
			{
				_state.CurX = _state.MinX;
				_state.CurY = _state.MinY;
				goto found;
			}

			again:

			_state.CurX++;
			if (_state.CurX >= _state.MaxX)
			{
				_state.CurX = _state.MinX;
				_state.CurY++;
				if (_state.CurY >= _state.MaxY) goto rare1;
			}

			found:

			if (_state.CurX == _state.ExcludeX && _state.CurY == _state.ExcludeY) goto again;
			if (_state.MaxDist >= 0) goto rare2;

			return true;

			rare1:
			_state.CurY = -1;
			return false;

			rare2:
			if ((uint)((_state.CurX - _state.ExcludeX) switch
			{
				var x when x < 0 => -x,
				var x => x,
			}) + (uint)((_state.CurY - _state.ExcludeY) switch
			{
				var x when x < 0 => -x,
				var x => x,
			}) > (uint)_state.MaxDist) goto again;
			return true;
		}

		public readonly Cell<T> Current
		{
			get
			{
				if (_state.CurX < 0 || _state.CurY < 0)
				{
					static void Throw() => throw new IndexOutOfRangeException();
					Throw();
				}

				return Cell<T>.CreateUnchecked(_state.Grid, _state.CurX, _state.CurY);
			}
		}

		private readonly StructCell<T> CurrentAsStructCell
		{
			get
			{
				if (_state.CurX < 0 || _state.CurY < 0)
				{
					static void Throw() => throw new IndexOutOfRangeException();
					Throw();
				}

				return StructCell<T>.CreateUnchecked(_state.Grid, _state.CurX, _state.CurY);
			}
		}

		private sealed class EnumeratorImpl(StandardCellEnumerator impl) : IEnumerator<Cell<T>>
		{
			private StandardCellEnumerator _impl = impl;

			public Cell<T> Current => _impl.Current;
			object IEnumerator.Current => throw new InvalidCastException("Cannot box a ref struct.");
			public void Dispose() { }
			public bool MoveNext() => _impl.MoveNext();

			public void Reset()
			{
				_impl._state.CurX = -1;
				_impl._state.CurY = 0;
			}
		}

		private sealed class EnumerableImpl : IEnumerable<Cell<T>>
		{
			private StandardCellEnumerator _impl;

			public EnumerableImpl(StandardCellEnumerator impl)
			{
				_impl = impl;
				_impl._state.CurX = -1;
				_impl._state.CurY = 0;
			}

			public IEnumerator<Cell<T>> GetEnumerator() => new EnumeratorImpl(_impl);
			IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
		}

		private sealed class StructEnumeratorImpl(StandardCellEnumerator impl) : IEnumerator<StructCell<T>>
		{
			private StandardCellEnumerator _impl = impl;

			public StructCell<T> Current => _impl.CurrentAsStructCell;
			object IEnumerator.Current => Current;
			public void Dispose() { }
			public bool MoveNext() => _impl.MoveNext();

			public void Reset()
			{
				_impl._state.CurX = -1;
				_impl._state.CurY = 0;
			}
		}

		private sealed class StructEnumerableImpl : IEnumerable<StructCell<T>>
		{
			private StandardCellEnumerator _impl;

			public StructEnumerableImpl(StandardCellEnumerator impl)
			{
				_impl = impl;
				_impl._state.CurX = -1;
				_impl._state.CurY = 0;
			}

			public IEnumerator<StructCell<T>> GetEnumerator() => new StructEnumeratorImpl(_impl);
			IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
		}

		public readonly IEnumerable<Cell<T>> ToIEnumerable() => new EnumerableImpl(this);
		public readonly IEnumerator<Cell<T>> ToIEnumerator() => new EnumeratorImpl(this);
		public readonly IEnumerable<StructCell<T>> ToIEnumerableAsStructs() => new StructEnumerableImpl(this);
		public readonly IEnumerator<StructCell<T>> ToIEnumeratorAsStructs() => new StructEnumeratorImpl(this);

		public void Reset()
		{
			_state.CurX = -1;
			_state.CurY = 0;
		}
	}

	public StandardCellEnumerator CreateEnumerator(int l, int t, int r, int b, (int X, int Y)? excludeCell, int? maxDistance)
	{
		// Check arguments:
		ArgumentOutOfRangeException.ThrowIfNegative(l);
		ArgumentOutOfRangeException.ThrowIfNegative(t);
		ArgumentOutOfRangeException.ThrowIfLessThan(r, l);
		ArgumentOutOfRangeException.ThrowIfLessThan(b, t);
		if (excludeCell != null)
		{
			ArgumentOutOfRangeException.ThrowIfNegative(excludeCell.Value.X);
			ArgumentOutOfRangeException.ThrowIfNegative(excludeCell.Value.Y);
			ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(excludeCell.Value.X, Width);
			ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(excludeCell.Value.Y, Height);
		}
		if (maxDistance != null)
		{
			ArgumentOutOfRangeException.ThrowIfNegative(maxDistance.Value);
		}

		// Normalize:
		if (l == r || t == b)
		{
			(l, t, r, b) = (0, 0, 0, 0);
		}
		int excludeX = excludeCell?.X ?? 0;
		int excludeY = excludeCell?.Y ?? 0;
		if (excludeCell is null || excludeX < l || excludeX >= r || excludeY < t || excludeY >= b)
		{
			(excludeX, excludeY) = (-1, -1);
		}

		// Create enumerable:
		EnumeratorState s;
		s.CurX = -1;
		s.CurY = 0;
		s.ExcludeX = excludeX;
		s.ExcludeY = excludeY;
		s.MinX = l;
		s.MinY = t;
		s.MaxX = r;
		s.MaxY = b;
		s.Grid = this;
		s.MaxDist = maxDistance ?? -1;
		return Unsafe.BitCast<EnumeratorState, StandardCellEnumerator>(s);
	}

	// Enumerates over rectangle
	public StandardCellEnumerator CreateEnumerator(int l, int t, int r, int b, (int X, int Y)? excludeCell = null)
	{
		return CreateEnumerator(l, t, r, b, excludeCell, null);
	}

	// Enumerates the grid
	public StandardCellEnumerator GetEnumerator() => CreateEnumerator(0, 0, Width, Height, null, null);
	public IEnumerable<Cell<T>> AsEnumerable() => GetEnumerator().ToIEnumerable();
	public IEnumerable<StructCell<T>> AsStructEnumerable() => GetEnumerator().ToIEnumerableAsStructs();
	IEnumerator<Cell<T>> IEnumerable<Cell<T>>.GetEnumerator() => GetEnumerator().ToIEnumerator();
	IEnumerator IEnumerable.GetEnumerator() => AsStructEnumerable().GetEnumerator();

	public Grid<T> ToTransposedCopy()
	{
		T[] newArr = [.. Array];
		PooledList<T> tempStorage = new();
		Utils.Transpose(newArr, Width, Height, ref tempStorage);
		tempStorage.Dispose();
		return new(newArr, Height, Width);
	}
}

public readonly ref struct Cell<T> : IEquatable<Cell<T>>
{
	public Cell(Grid<T> grid, int x, int y)
	{
		ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)x, (uint)grid.Width);
		ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)y, (uint)grid.Height);
		_grid = grid;
		_value = ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(grid.Array), (uint)x + (uint)y * (uint)grid.Width);
		_x = x;
		_y = y;
	}

	private Span<T> InitValueHelper
	{
		init => _value = ref MemoryMarshal.GetReference(value);
	}

	public static unsafe Cell<T> CreateUnchecked(Grid<T> grid, int x, int y)
	{
		Cell<T> result = new() { InitValueHelper = new(ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(grid.Array), (uint)x + (uint)y * (uint)grid.Width)) };
		*&result._grid = grid;
		*&result._x = x;
		*&result._y = y;
		return result;
	}

	private readonly Grid<T> _grid;
	private readonly ref T _value;
	private readonly int _x;
	private readonly int _y;

	public Grid<T> Grid => _grid;
	public ref T Value => ref _value;
	public int X => _x;
	public int Y => _y;

	public StructCell<T> AsStruct() => StructCell<T>.CreateUnchecked(_grid, _x, _y);
	public static implicit operator StructCell<T>(Cell<T> value) => value.AsStruct();
	public static implicit operator Cell<T>(StructCell<T> value) => value.AsCell();

	public Grid<T>.StandardCellEnumerator EnumerateNeighbors8(bool includeSelf = false) => EnumerateContainingBox(1, includeSelf: includeSelf);
	public Grid<T>.StandardCellEnumerator EnumerateNeighbors4() => Grid.CreateEnumerator(int.Max(X - 1, 0), int.Max(Y - 1, 0), int.Min(X + 2, Grid.Width), int.Min(Y + 2, Grid.Height), (X, Y), 1);
	public Grid<T>.StandardCellEnumerator EnumerateContainingBox(int padding, bool includeSelf = false)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(padding);
		return Grid.CreateEnumerator(int.Max(X - padding, 0), int.Max(Y - padding, 0), int.Min(X + padding + 1, Grid.Width), int.Min(Y + padding + 1, Grid.Height), includeSelf ? null : (X, Y), null);
	}

	// TODO: wrapping versions

	public Cell<T> GetNearby(int offX, int offY) => new(Grid, X + offX, Y + offY);
	public Cell<T> GetNearbyWrapped(int offX, int offY) => Cell<T>.CreateUnchecked(Grid, (X + offX).Mod(Grid.Width), (Y + offY).Mod(Grid.Height));

	public bool Equals(Cell<T> other) => _grid == other._grid && Unsafe.AreSame(in _value, in other._value);
	public override bool Equals([NotNullWhen(true)] object? obj) => false;
	public override int GetHashCode() => HashCode.Combine(_grid, _x, _y);
	public static bool operator ==(Cell<T> left, Cell<T> right) => left.Equals(right);
	public static bool operator !=(Cell<T> left, Cell<T> right) => !(left == right);
}

public readonly struct StructCell<T> : IEquatable<StructCell<T>>
{
	public StructCell(Grid<T> grid, int x, int y)
	{
		ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)x, (uint)grid.Width);
		ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)y, (uint)grid.Height);
		_grid = grid;
		_x = x;
		_y = y;
	}

	public static unsafe StructCell<T> CreateUnchecked(Grid<T> grid, int x, int y)
	{
		StructCell<T> result;
		*&result._grid = grid;
		*&result._x = x;
		*&result._y = y;
		return result;
	}

	private readonly Grid<T> _grid;
	private readonly int _x;
	private readonly int _y;

	public Grid<T> Grid => _grid;
	public ref T Value => ref Unsafe.Add(ref MemoryMarshal.GetArrayDataReference(Grid.Array), (uint)X + (uint)Y * (uint)Grid.Width);
	public int X => _x;
	public int Y => _y;

	public Cell<T> AsCell() => Cell<T>.CreateUnchecked(_grid, _x, _y);

	public IEnumerable<StructCell<T>> EnumerateNeighbors8(bool includeSelf = false) => AsCell().EnumerateNeighbors8(includeSelf: includeSelf).ToIEnumerableAsStructs();
	public IEnumerable<StructCell<T>> EnumerateNeighbors4() => AsCell().EnumerateNeighbors4().ToIEnumerableAsStructs();
	public IEnumerable<StructCell<T>> EnumerateContainingBox(int padding, bool includeSelf = false) => AsCell().EnumerateContainingBox(padding, includeSelf: includeSelf).ToIEnumerableAsStructs();

	public StructCell<T> GetNearby(int offX, int offY) => new(Grid, X + offX, Y + offY);
	public StructCell<T> GetNearbyWrapped(int offX, int offY) => StructCell<T>.CreateUnchecked(Grid, (X + offX).Mod(Grid.Width), (Y + offY).Mod(Grid.Height));

	public bool Equals(StructCell<T> other) => _grid == other._grid && _x == other._x && _y == other._y;
	public override bool Equals([NotNullWhen(true)] object? obj) => obj is StructCell<T> other && Equals(other);
	public override int GetHashCode() => HashCode.Combine(_grid, _x, _y);
	public static bool operator ==(StructCell<T> left, StructCell<T> right) => left.Equals(right);
	public static bool operator !=(StructCell<T> left, StructCell<T> right) => !(left == right);
}

public static class GridExtensions
{
	private sealed class CellEnumerator<T>(IEnumerator<StructCell<T>> value) : IEnumerator<Cell<T>>
	{
		public IEnumerator<StructCell<T>> Value { get; } = value;
		public Cell<T> Current => Value.Current;
		object IEnumerator.Current => throw new InvalidCastException("Cannot box a ref struct.");
		public void Dispose() => Value.Dispose();
		public bool MoveNext() => Value.MoveNext();
		public void Reset() => Value.Reset();
	}

	private sealed class CellEnumerable<T>(IEnumerable<StructCell<T>> value) : IEnumerable<Cell<T>>
	{
		public IEnumerable<StructCell<T>> Value { get; } = value;
		public IEnumerator<Cell<T>> GetEnumerator() => new CellEnumerator<T>(Value.GetEnumerator());
		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	private sealed class StructCellEnumerator<T>(IEnumerator<Cell<T>> value) : IEnumerator<StructCell<T>>
	{
		public IEnumerator<Cell<T>> Value { get; } = value;
		public StructCell<T> Current => Value.Current;
		object IEnumerator.Current => Current;
		public void Dispose() => Value.Dispose();
		public bool MoveNext() => Value.MoveNext();
		public void Reset() => Value.Reset();
	}

	private sealed class StructCellEnumerable<T>(IEnumerable<Cell<T>> value) : IEnumerable<StructCell<T>>
	{
		public IEnumerable<Cell<T>> Value { get; } = value;
		public IEnumerator<StructCell<T>> GetEnumerator() => new StructCellEnumerator<T>(Value.GetEnumerator());
		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	public static IEnumerable<Cell<T>> AsCells<T>(this IEnumerable<StructCell<T>> value)
	{
		return value is StructCellEnumerable<T> e ? e.Value : new CellEnumerable<T>(value);
	}

	public static IEnumerable<StructCell<T>> AsStructs<T>(this IEnumerable<Cell<T>> value)
	{
		return value is CellEnumerable<T> e ? e.Value : new StructCellEnumerable<T>(value);
	}

	public static IEnumerator<Cell<T>> AsCells<T>(this IEnumerator<StructCell<T>> value)
	{
		return value is StructCellEnumerator<T> e ? e.Value : new CellEnumerator<T>(value);
	}

	public static IEnumerator<StructCell<T>> AsStructs<T>(this IEnumerator<Cell<T>> value)
	{
		return value is CellEnumerator<T> e ? e.Value : new StructCellEnumerator<T>(value);
	}

	private sealed class CellWhereEnumerator<T>(IEnumerator<Cell<T>> value, Func<Cell<T>, bool> predicate) : IEnumerator<Cell<T>>
	{
		public IEnumerator<Cell<T>> Value { get; } = value;
		public Func<Cell<T>, bool> Predicate { get; } = predicate;
		public Cell<T> Current => Value.Current;
		object IEnumerator.Current => throw new InvalidCastException("Cannot box a ref struct.");
		public void Dispose() => Value.Dispose();
		public void Reset() => Value.Reset();

		public bool MoveNext()
		{
			do
			{
				if (!Value.MoveNext()) return false;
			}
			while (!Predicate(Current));
			return true;
		}
	}

	private sealed class CellWhereEnumerable<T>(IEnumerable<Cell<T>> value, Func<Cell<T>, bool> predicate) : IEnumerable<Cell<T>>
	{
		public IEnumerable<Cell<T>> Value { get; } = value;
		public Func<Cell<T>, bool> Predicate { get; } = predicate;
		public IEnumerator<Cell<T>> GetEnumerator() => new CellWhereEnumerator<T>(Value.GetEnumerator(), Predicate);
		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	public static IEnumerable<Cell<T>> Where<T>(this IEnumerable<Cell<T>> value, Func<Cell<T>, bool> predicate)
	{
		return new CellWhereEnumerable<T>(value, predicate);
	}

	public static IEnumerable<Cell<T>> Where<T>(this Grid<T>.StandardCellEnumerator value, Func<Cell<T>, bool> predicate)
	{
		return new CellWhereEnumerable<T>(value.ToIEnumerable(), predicate);
	}

	public static int Count<T>(this IEnumerable<Cell<T>> value, Func<Cell<T>, bool> predicate)
	{
		int count = 0;
		foreach (var cell in value)
		{
			if (predicate(cell)) count++;
		}
		return count;
	}

	public static int Count<T>(this Grid<T>.StandardCellEnumerator value, Func<Cell<T>, bool> predicate)
	{
		value.Reset();
		int count = 0;
		foreach (var cell in value)
		{
			if (predicate(cell)) count++;
		}
		return count;
	}

	public static int Count<T>(this IEnumerable<Cell<T>> value)
	{
		int count = 0;
		IEnumerator<Cell<T>> enumerator = value.GetEnumerator();
		try
		{
			while (enumerator.MoveNext()) count++;
		}
		finally
		{
			enumerator.Dispose();
		}
		return count;
	}

	public static int Count<T>(this Grid<T>.StandardCellEnumerator value)
	{
		value.Reset();
		int count = 0;
		while (value.MoveNext()) count++;
		return count;
	}

	private sealed class CellSelectEnumerator<T1, T2>(IEnumerator<Cell<T1>> value, Func<Cell<T1>, T2> selector) : IEnumerator<T2>
	{
		public IEnumerator<Cell<T1>> Value { get; } = value;
		public Func<Cell<T1>, T2> Selector { get; } = selector;
		public T2 Current { get; private set; } = default!;
		object IEnumerator.Current => throw new InvalidCastException("Cannot box a ref struct.");
		public void Dispose() => Value.Dispose();

		public void Reset()
		{
			Value.Reset();
			Current = default!;
		}

		public bool MoveNext()
		{
			bool result = Value.MoveNext();
			if (result) Current = Selector(Value.Current);
			return result;
		}
	}

	private sealed class CellSelectEnumerable<T1, T2>(IEnumerable<Cell<T1>> value, Func<Cell<T1>, T2> selector) : IEnumerable<T2>
	{
		public IEnumerable<Cell<T1>> Value { get; } = value;
		public Func<Cell<T1>, T2> Selector { get; } = selector;
		public IEnumerator<T2> GetEnumerator() => new CellSelectEnumerator<T1, T2>(Value.GetEnumerator(), Selector);
		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	public static IEnumerable<T2> Select<T1, T2>(this IEnumerable<Cell<T1>> value, Func<Cell<T1>, T2> selector)
	{
		return new CellSelectEnumerable<T1, T2>(value, selector);
	}

	public static IEnumerable<T2> Select<T1, T2>(this Grid<T1>.StandardCellEnumerator value, Func<Cell<T1>, T2> selector)
	{
		return new CellSelectEnumerable<T1, T2>(value.ToIEnumerable(), selector);
	}

	private sealed class CellSelectCellEnumerator<T1, T2>(IEnumerator<Cell<T1>> value, Func<Cell<T1>, Cell<T2>> selector) : IEnumerator<Cell<T2>>
	{
		public IEnumerator<Cell<T1>> Value { get; } = value;
		public Func<Cell<T1>, Cell<T2>> Selector { get; } = selector;
		private StructCell<T2> _current;
		public Cell<T2> Current => _current.AsCell();
		object IEnumerator.Current => throw new InvalidCastException("Cannot box a ref struct.");
		public void Dispose() => Value.Dispose();

		public void Reset()
		{
			Value.Reset();
			_current = default;
		}

		public bool MoveNext()
		{
			bool result = Value.MoveNext();
			if (result) _current = Selector(Value.Current);
			return result;
		}
	}

	private sealed class CellSelectCellEnumerable<T1, T2>(IEnumerable<Cell<T1>> value, Func<Cell<T1>, Cell<T2>> selector) : IEnumerable<Cell<T2>>
	{
		public IEnumerable<Cell<T1>> Value { get; } = value;
		public Func<Cell<T1>, Cell<T2>> Selector { get; } = selector;
		public IEnumerator<Cell<T2>> GetEnumerator() => new CellSelectCellEnumerator<T1, T2>(Value.GetEnumerator(), Selector);
		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	public static IEnumerable<Cell<T2>> Select<T1, T2>(this IEnumerable<Cell<T1>> value, Func<Cell<T1>, Cell<T2>> selector)
	{
		return new CellSelectCellEnumerable<T1, T2>(value, selector);
	}

	public static IEnumerable<Cell<T2>> Select<T1, T2>(this Grid<T1>.StandardCellEnumerator value, Func<Cell<T1>, Cell<T2>> selector)
	{
		return new CellSelectCellEnumerable<T1, T2>(value.ToIEnumerable(), selector);
	}

	private sealed class CellSelectManyEnumerator<T1, T2>(IEnumerator<Cell<T1>> value, Func<Cell<T1>, IEnumerable<T2>> selector) : IEnumerator<T2>
		where T2 : allows ref struct
	{
		public IEnumerator<Cell<T1>> Value { get; } = value;
		public Func<Cell<T1>, IEnumerable<T2>> Selector { get; } = selector;
		private IEnumerator<T2>? _currentEnumerator;
		public T2 Current => _currentEnumerator!.Current;
		object IEnumerator.Current => throw new InvalidCastException("Cannot box a ref struct.");

		public void Dispose()
		{
			Value.Dispose();
			_currentEnumerator?.Dispose();
		}

		public void Reset()
		{
			Value.Reset();
			_currentEnumerator = default;
		}

		public bool MoveNext()
		{
			again:
			if (_currentEnumerator != null)
			{
				if (_currentEnumerator.MoveNext()) return true;
				_currentEnumerator = null;
			}

			bool result = Value.MoveNext();
			if (result)
			{
				_currentEnumerator = Selector(Value.Current).GetEnumerator();
				goto again;
			}

			return result;
		}
	}

	private sealed class CellSelectManyEnumerable<T1, T2>(IEnumerable<Cell<T1>> value, Func<Cell<T1>, IEnumerable<T2>> selector) : IEnumerable<T2>
		where T2 : allows ref struct
	{
		public IEnumerable<Cell<T1>> Value { get; } = value;
		public Func<Cell<T1>, IEnumerable<T2>> Selector { get; } = selector;
		public IEnumerator<T2> GetEnumerator() => new CellSelectManyEnumerator<T1, T2>(Value.GetEnumerator(), Selector);
		IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
	}

	public static IEnumerable<T2> SelectMany<T1, T2>(this IEnumerable<Cell<T1>> value, Func<Cell<T1>, IEnumerable<T2>> selector)
		where T2 : allows ref struct
	{
		return new CellSelectManyEnumerable<T1, T2>(value, selector);
	}

	public static IEnumerable<T2> SelectMany<T1, T2>(this Grid<T1>.StandardCellEnumerator value, Func<Cell<T1>, IEnumerable<T2>> selector)
		where T2 : allows ref struct
	{
		return new CellSelectManyEnumerable<T1, T2>(value.ToIEnumerable(), selector);
	}

	public static IEnumerable<Cell<T2>> SelectMany<T1, T2>(this IEnumerable<Cell<T1>> value, Func<Cell<T1>, Grid<T2>.StandardCellEnumerator> selector)
	{
		return new CellSelectManyEnumerable<T1, Cell<T2>>(value, (x) => selector(x).ToIEnumerable());
	}

	public static IEnumerable<Cell<T2>> SelectMany<T1, T2>(this Grid<T1>.StandardCellEnumerator value, Func<Cell<T1>, Grid<T2>.StandardCellEnumerator> selector)
	{
		return new CellSelectManyEnumerable<T1, Cell<T2>>(value.ToIEnumerable(), (x) => selector(x).ToIEnumerable());
	}

	public static bool Any<T>(this IEnumerable<Cell<T>> value, Func<Cell<T>, bool> predicate)
	{
		foreach (var cell in value)
		{
			if (predicate(cell)) return true;
		}
		return false;
	}

	public static bool Any<T>(this Grid<T>.StandardCellEnumerator value, Func<Cell<T>, bool> predicate)
	{
		value.Reset();
		foreach (var cell in value)
		{
			if (predicate(cell)) return true;
		}
		return false;
	}

	public static bool Any<T>(this IEnumerable<Cell<T>> value)
	{
		IEnumerator<Cell<T>> enumerator = value.GetEnumerator();
		try
		{
			if (enumerator.MoveNext()) return true;
		}
		finally
		{
			enumerator.Dispose();
		}
		return false;
	}

	public static bool Any<T>(this Grid<T>.StandardCellEnumerator value)
	{
		value.Reset();
		return value.MoveNext();
	}

	public static bool All<T>(this IEnumerable<Cell<T>> value, Func<Cell<T>, bool> predicate)
	{
		foreach (var cell in value)
		{
			if (!predicate(cell)) return false;
		}
		return true;
	}

	public static bool All<T>(this Grid<T>.StandardCellEnumerator value, Func<Cell<T>, bool> predicate)
	{
		value.Reset();
		foreach (var cell in value)
		{
			if (!predicate(cell)) return false;
		}
		return true;
	}

	// TODO: Aggregate, Chunk, Concat, Contains, Distinct, DistinctBy, First, FirstOrDefault, Last, LastOrDefault, LongCount, MaxBy, MinBy, OrderBy, OrderByDescending, Prepend, Repeat, Reverse, SequenceEqual, Single, SingleOrDefault, Skip, SkipLast, SkipWhile, Take, TakeLast, TakeWhile, ThenBy, ThenByDescending, Zip
	// TODO handling: expose as ICollection<T> when possible for length - probably need a wrapper thing to make life simple
	// TODO custom: Offset, OffsetWrapped, OffsetMulti, OffsetMultiWrapped
}
