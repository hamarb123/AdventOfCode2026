/*
using System.Diagnostics.CodeAnalysis;

public static class RSEnumerable
{
	extension<TSelf, T>(TSelf self)
		where TSelf : struct, IRSEnumerable<TSelf, T>, allows ref struct
		where T : allows ref struct
	{
		/// <param name="defaultTo">Allows generic type inference.</param>
		public TTo[] ToArray<TTo>([AllowNull] T defaultT, Func<T, TTo> select)
		{
			PooledList<TTo> list = new();

			foreach (var x in self)
			{
				list.Add(select(x));
			}

			var result = list.Span.ToArray();
			list.Dispose();
			return result;
		}

		public WhereEnumerator<TSelf, T> Where([AllowNull] T defaultT, Func<T, bool> predicate)
		{
			return new(self, predicate);
		}

		public SelectEnumerator<TSelf, T, TTo> Select<TTo>([AllowNull] T defaultT, Func<T, TTo> select)
			where TTo : allows ref struct
		{
			return new(self, select);
		}

		public int Count()
		{
			int i = 0;
			foreach (var unused in self)
			{
				checked { i++; }
			}
			return i;
		}

		public int Count(Func<T, bool> predicate)
		{
			int i = 0;
			foreach (var value in self)
			{
				if (predicate(value))
				{
					checked { i++; }
				}
			}
			return i;
		}

		public long LongCount()
		{
			long i = 0;
			foreach (var unused in self) i++;
			return i;
		}

		public long LongCount(Func<T, bool> predicate)
		{
			long i = 0;
			foreach (var value in self)
			{
				if (predicate(value)) i++;
			}
			return i;
		}

		public bool Any()
		{
			ref var enumerator = ref self.GetEnumerator();
			try
			{
				return enumerator.MoveNext();
			}
			finally
			{
				enumerator.Dispose();
			}
		}

		public bool Any(Func<T, bool> predicate)
		{
			foreach (var value in self)
			{
				if (predicate(value)) return true;
			}
			return false;
		}

		public bool All(Func<T, bool> predicate)
		{
			foreach (var value in self)
			{
				if (!predicate(value)) return false;
			}

			return true;
		}

		public T First()
		{
			foreach (var x in self)
			{
				return x;
			}

			throw new InvalidOperationException("The sequence is empty.");
		}

		public T? FirstOrDefault()
		{
			foreach (var x in self)
			{
				return x;
			}

			return default;
		}

		public T Last()
		{
			bool any = false;
			T result = default!;

			foreach (var x in self)
			{
				any = true;
				result = x;
			}

			if (!any) throw new InvalidOperationException("The sequence is empty.");
			return result;
		}

		public T? LastOrDefault()
		{
			T? result = default;

			foreach (var x in self)
			{
				result = x;
			}

			return result;
		}

		public T Single()
		{
			bool any = false;
			T result = default!;

			foreach (var x in self)
			{
				if (any) throw new InvalidOperationException("The sequence had more than 1 element.");
				any = true;
				result = x;
			}

			if (!any) throw new InvalidOperationException("The sequence is empty.");
			return result;
		}

		public T? SingleOrDefault()
		{
			bool any = false;
			T? result = default;

			foreach (var x in self)
			{
				if (any) return default;
				any = true;
				result = x;
			}

			return result;
		}

		// SelectMany, DistinctBy, Max/MinBy, Skip***, Take***, Aggregate, Concat, Prepend, Append, SequenceEqual, Zip
	}

	extension<TSelf, T>(TSelf self)
		where TSelf : struct, IRSEnumerable<TSelf, T>, allows ref struct
	{
		public T[] ToArray()
		{
			PooledList<T> list = new();

			foreach (var x in self)
			{
				list.Add(x);
			}

			var result = list.Span.ToArray();
			list.Dispose();
			return result;
		}

		// Order***, Distinct, Max, Min, Chunk, Reverse, Zip
	}

	public static string[] ToArray<TSelf>(this TSelf self)
		where TSelf : struct, IRSEnumerable<TSelf, ReadOnlySpan<char>>, allows ref struct
	{
		PooledList<string> list = new();

		foreach (var x in self)
		{
			list.Add(x.ToString());
		}

		var result = list.Span.ToArray();
		list.Dispose();
		return result;
	}

	public ref struct WhereEnumerator<TOriginal, T>(TOriginal original, Func<T, bool> predicate) : IRSEnumerable<WhereEnumerator<TOriginal, T>, T>
		where TOriginal : struct, IRSEnumerable<TOriginal, T>, allows ref struct
		where T : allows ref struct
	{
		private TOriginal _original = original;
		private readonly Func<T, bool> _predicate = predicate;
		private T? _current;

		[UnscopedRef]
		public ref WhereEnumerator<TOriginal, T> GetEnumerator() => ref this;

		public readonly T Current => _current!;

		public bool MoveNext()
		{
			while (_original.MoveNext())
			{
				var newCurrent = _original.Current;
				if (!_predicate(newCurrent)) continue;
				_current = newCurrent;
				return true;
			}

			return false;
		}

		public void Dispose() => _original.Dispose();
	}

	public ref struct SelectEnumerator<TOriginal, TFrom, TTo>(TOriginal original, Func<TFrom, TTo> select) : IRSEnumerable<SelectEnumerator<TOriginal, TFrom, TTo>, TTo>
		where TOriginal : struct, IRSEnumerable<TOriginal, TFrom>, allows ref struct
		where TFrom : allows ref struct
		where TTo : allows ref struct
	{
		private TOriginal _original = original;
		private readonly Func<TFrom, TTo> _select = select;
		public readonly TTo Current => _select(_original.Current);
		public bool MoveNext() => _original.MoveNext();
		public void Dispose() => _original.Dispose();

		[UnscopedRef]
		public ref SelectEnumerator<TOriginal, TFrom, TTo> GetEnumerator() => ref this;
	}
}
*/
