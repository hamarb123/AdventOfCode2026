/*
// Interface is not really usable until better generic inference.

using System.Diagnostics.CodeAnalysis;

public interface IRSEnumerable<TSelf, T> : IDisposable
	where TSelf : struct, IRSEnumerable<TSelf, T>, allows ref struct
	where T : allows ref struct
{
	[UnscopedRef]
	ref TSelf GetEnumerator();

	T Current { get; }

	bool MoveNext();
}
*/
