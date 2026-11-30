using System.Buffers;
using System.ComponentModel;

public ref struct PooledArray<T>
{
	internal Span<T> _span;
	internal T[]? _arr;

	public PooledArray(Span<T> stackAllocation, int length)
	{
		if (stackAllocation.Length >= length) _span = stackAllocation[..length];
		else _span = (_arr = ArrayPool<T>.Shared.Rent(length)).AsSpan()[..length];
	}

	public readonly Span<T> Span => _span;

	public void Free(bool clearArray = false)
	{
		_span = default;
		if (_arr != null)
		{
			ArrayPool<T>.Shared.Return(_arr, clearArray);
			_arr = null;
		}
	}

	//usually better to avoid try/finally & just call Free at end manually when an exception is not thrown
	[EditorBrowsable(EditorBrowsableState.Never)] public void Dispose() => Free();

	public readonly int Length => _span.Length;
	public readonly ref T this[int index] => ref _span[index];
}
