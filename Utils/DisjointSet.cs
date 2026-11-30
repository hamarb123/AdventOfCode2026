using System.Collections;
using System.Collections.Immutable;

public sealed class DisjointSet
{
	private readonly int[] parents; //stores parent of each element
	private readonly int[] groupSizes; //store group sizes - only valid on the top-most parent in the group
	private readonly (int V1, int V2, IEnumerable<int>? Values)[] groups;
	private readonly List<int>?[] groupBuilders;
	private int version;

	// Public constructor - creates a disjoint set with the specified number of elements, which each start as their own group
	public DisjointSet(int count)
	{
		// Create parent array - default all to themselves
		parents = new int[count];
		for (int i = 0; i < count; i++) parents[i] = i;

		// Create group sizes array - default all to 1
		groupSizes = new int[count];
		for (int i = 0; i < count; i++) groupSizes[i] = 1;

		// Create groups entries array
		groups = new (int V1, int V2, IEnumerable<int>? Values)[count];
		for (int i = 0; i < count; i++)
		{
			ref var v = ref groups[i];
			v.V1 = i;
			v.V2 = -1;
		}
		groupBuilders = new List<int>?[count];
	}

	// Find the parent/leader of the group
	public int Find(int index)
	{
		// Check for valid index
		if (index < 0 || index >= parents.Length)
		{
			throw new ArgumentOutOfRangeException(nameof(index));
		}

		// Find parent
		int parent = index;
		while (parent != parents[parent])
		{
			parent = parents[parent];
		}

		// Perform path compression
		while (parents[index] != parent)
		{
			var temp = parents[index];
			parents[index] = parent;
			index = temp;
		}

		// Return the parent
		return parent;
	}

	// Wrapper to help us detect when we still need to optimise our enumerable
	private sealed class Wrapper(IEnumerable<int> value) : IEnumerable<int>
	{
		public IEnumerable<int> Value { get; } = value;
		public IEnumerator<int> GetEnumerator() => Value.GetEnumerator();
		IEnumerator IEnumerable.GetEnumerator() => ((IEnumerable)Value).GetEnumerator();
	}
	private static IEnumerable<int> Wrap(IEnumerable<int> x) => new Wrapper(x);
	private static IEnumerable<int> Unwrap(IEnumerable<int> x) => x is Wrapper w ? w.Value : x;

	// Combine 2 groups together if they are separate - takes 2 elements of groups, and merges the groups they are in if they're separate
	public void Union(int newParentGroup, int otherGroup)
	{
		// Find the parents of each group
		newParentGroup = Find(newParentGroup);
		otherGroup = Find(otherGroup);

		// If the parents are the same, exit early so we don't adjust group size and number of groups incorrectly
		if (newParentGroup == otherGroup) return;

		// Update other group's parent, the new parent's group's size, and the number of groups
		version++;
		parents[otherGroup] = newParentGroup;
		groupSizes[newParentGroup] += groupSizes[otherGroup];

		// Helper for combining complex
		static IEnumerable<int> CombineComplex(int v1, int v2, int v3, int v4, IEnumerable<int>? g1, IEnumerable<int>? g2)
		{
			if (g1 is not null) g1 = Unwrap(g1);
			if (g2 is not null) g2 = Unwrap(g2);
			if (v1 >= 0) yield return v1;
			if (v2 >= 0) yield return v2;
			if (v3 >= 0) yield return v3;
			if (v4 >= 0) yield return v4;
			if (g1 is not null)
			{
				foreach (var x in g1) yield return x;
			}
			if (g2 is not null)
			{
				foreach (var x in g2) yield return x;
			}
		}

		// Combine
		ref var lGroup = ref groups[newParentGroup];
		ref var rGroup = ref groups[otherGroup];
		lGroup = (lGroup.V1, lGroup.V2, lGroup.Values, rGroup.V1, rGroup.V2, rGroup.Values) switch
		{
			(var a, var b, { } c, var d, var e, { } f) => (-1, -1, Wrap(CombineComplex(a, b, d, e, c, f))),
			(var a, var b, var c, < 0, < 0, var f) => (a, b, (c, f) switch
			{
				(null, _) => f,
				_ => c,
			}),
			( < 0, < 0, var c, var d, var e, var f) => (d, e, (c, f) switch
			{
				(null, _) => f,
				_ => c,
			}),
			(var a, < 0, var c, var d, < 0, var f) => (a, d, (c, f) switch
			{
				(null, _) => f,
				_ => c,
			}),
			( < 0, var b, var c, var d, < 0, var f) => (b, d, (c, f) switch
			{
				(null, _) => f,
				_ => c,
			}),
			(var a, < 0, var c, < 0, var e, var f) => (a, e, (c, f) switch
			{
				(null, _) => f,
				_ => c,
			}),
			( < 0, var b, var c, < 0, var e, var f) => (b, e, (c, f) switch
			{
				(null, _) => f,
				_ => c,
			}),
			(var a, var b, var c, var d, var e, var f) => (-1, -1, Wrap(CombineComplex(a, b, d, e, c, f))),
		};
		groupBuilders[newParentGroup] = null;
		groupBuilders[otherGroup] = null;
	}

	// Get the size of the group that the index is in
	public int GroupSize(int index)
	{
		// Return the group size from the parent of the group index is in
		return groupSizes[Find(index)];
	}

	// Gets the items in a group
	public IEnumerable<int> GetGroup(int index)
	{
		return GetGroup(index, forcePrepare: false);
	}

	// Get group helper, with support to force materialization immediately
	private IEnumerable<int> GetGroup(int index, bool forcePrepare)
	{
		index = Find(index);
		ref var group = ref groups[index];
		if (group.Values == null)
		{
			return (group = (-1, -1, (group.V1, group.V2) switch
			{
				( < 0, < 0) => [],
				( >= 0, < 0) => [group.V1],
				( < 0, >= 0) => [group.V2],
				( >= 0, >= 0) => [group.V1, group.V2],
			})).Values;
		}
		else if (group.V1 < 0 && group.V2 < 0 && group.Values is not Wrapper)
		{
			return group.Values;
		}
		else if (forcePrepare)
		{
			List<int> l = new(groupSizes[index]);
			if (group.V1 >= 0) l.Add(group.V1);
			if (group.V2 >= 0) l.Add(group.V2);
			l.AddRange(group.Values);
			groupBuilders[index] = null;
			return (group = (-1, -1, l.ToImmutableArray())).Values;
		}
		else
		{
			return EnumeratorComplex(index, group.V1, group.V2, group.Values);

			IEnumerable<int> EnumeratorComplex(int index, int v1, int v2, IEnumerable<int> values)
			{
				int returned = 0;

				int ReturnValue(int value)
				{
					returned++;
					ref var group = ref groups[index];
					if (group.V1 != v1 || group.V2 != v2 || group.Values != values) return value;
					var builder = groupBuilders[index] ??= [];
					if (builder.Count == returned - 1) builder.Add(value);
					return value;
				}

				if (v1 >= 0) yield return ReturnValue(v1);
				if (v2 >= 0) yield return ReturnValue(v2);

				foreach (var value in values)
				{
					yield return ReturnValue(value);
				}

				ref var group = ref groups[index];
				if (group.V1 == v1 && group.V2 == v2 && group.Values == values)
				{
					ref var builder = ref groupBuilders[index];
					if (builder != null)
					{
						groups[index] = (-1, -1, builder.ToImmutableArray());
						builder = null;
					}
				}
			}
		}
	}

	// Gets all the groups - enumeration code to enumerate all of the entries is O(n), exiting early may still cost O(n), even just after the first element.
	public IEnumerable<(int Parent, IEnumerable<int> Values)> GetGroups()
	{
		var origVersion = version;
		for (int i = 0; i < parents.Length; i++)
		{
			if (parents[i] == i)
			{
				if (version != origVersion)
				{
					throw new InvalidOperationException("Cannot enumerate the collection while modifying it.");
				}

				// Note: we set forcePrepare, since we will cost O(n) anyway, so may as well optimise the collections now
				yield return (i, GetGroup(i, forcePrepare: true));
			}
		}
	}
}
