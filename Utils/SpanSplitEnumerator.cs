using System.Buffers;
using System.Diagnostics.CodeAnalysis;

public ref struct SpanSplitEnumerator //: IRSEnumerable<SpanSplitEnumerator, ReadOnlySpan<char>>
{
	private ReadOnlySpan<char> _remaining;
	private ReadOnlySpan<char> _current;
	private ReadOnlySpan<char> _search;
	private SearchValues<char>? _searchValues;
	private bool _isEnumeratorActive;
	private int _searchMode; // 1 - enabled: include negation instead, 2 - enabled: _search includes a list of chars to search instead of a piece of text

	internal SpanSplitEnumerator(ReadOnlySpan<char> buffer, ReadOnlySpan<char> search, SearchValues<char>? searchValues, int searchMode)
	{
		_remaining = buffer;
		_current = default;
		_search = search;
		_searchValues = searchValues;
		_isEnumeratorActive = true;
		_searchMode = searchMode;
	}

	public readonly ReadOnlySpan<char> Current => _current;

	[UnscopedRef]
	public ref SpanSplitEnumerator GetEnumerator() => ref this;

	public bool MoveNext()
	{
		if (!_isEnumeratorActive) return false;

		ReadOnlySpan<char> remaining = _remaining;

		int idx = _searchMode switch
		{
			0 or 1 => remaining.IndexOf(_search),
			2 => _searchValues != null ? remaining.IndexOfAny(_searchValues) : remaining.IndexOfAny(_search),
			3 => _searchValues != null ? remaining.IndexOfAnyExcept(_searchValues) : remaining.IndexOfAnyExcept(_search),
			_ => -1,
		};

		if (idx < 0)
		{
			_current = _searchMode == 1 ? remaining : default;
			_remaining = default;
			_isEnumeratorActive = false;
			return _searchMode == 1;
		}

		int start, end, newRemainingStart;

		if (_searchMode != 3)
		{
			newRemainingStart = idx + ((_searchMode & 2) == 0 ? _search.Length : 1);
			if (_searchMode is 0 or 2)
			{
				start = idx;
				end = newRemainingStart;
			}
			else
			{
				start = 0;
				end = idx;
			}
		}
		else
		{
			start = idx;
			end = Utils.AdjustIndex(_searchValues != null ? remaining[idx..].IndexOfAny(_searchValues) : remaining[idx..].IndexOfAny(_search), idx, remaining.Length);
			newRemainingStart = end;
		}

		_current = remaining[start..end];
		_remaining = remaining[newRemainingStart..];

		if (newRemainingStart == remaining.Length) _isEnumeratorActive = false;

		return true;
	}

	public string[] ToArray()
	{
		PooledList<string> list = new();
		ref var self = ref this;
		foreach (var x in self)
		{
			list.Add(x.ToString());
		}
		var result = list.Span.ToArray();
		list.Dispose();
		return result;
	}

	public T[] ToArray<T>(Func<ReadOnlySpan<char>, T> select)
	{
		PooledList<T> list = new();
		ref var self = ref this;
		foreach (var x in self)
		{
			list.Add(select(x));
		}
		var result = list.Span.ToArray();
		list.Dispose();
		return result;
	}
}
