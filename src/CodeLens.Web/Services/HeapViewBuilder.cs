using System.Globalization;
using CodeLens.Core.Execution;
using CodeLens.Core.Semantics;
using CodeLens.Web.Models;

namespace CodeLens.Web.Services;

/// <summary>
/// The objects a state's variables refer to, and which variables those are. O(variables + elements).
/// </summary>
public static class HeapViewBuilder
{
    private const int MaxTextLength = 60;

    /// <summary>
    /// How many elements are drawn at once. A recursion that makes arrays can keep hundreds of
    /// thousands alive within the limits, and drawing them all would freeze the page.
    /// </summary>
    public const int MaxDrawnElements = 600;

    /// <summary>A short array still takes room for its heading.</summary>
    private const int MinArrayCost = 10;

    /// <summary>
    /// The arrays to draw, of those some variable refers to, a for-each loop is going through, or that
    /// are on their way into or out of a method. One that nothing refers to any more is left out; Java
    /// would free its memory.
    /// </summary>
    public static IReadOnlyList<ArrayView> ArraysOf(ExecutionState state)
    {
        var users = Users(state);
        var looped = HeldByLoops(state);
        return Drawn(state, Reached(state, users))
            .Select(number => View(number, users.GetValueOrDefault(number) ?? [], state) with
            {
                HeldByLoop = looped.Contains(number)
            })
            .ToList();
    }

    /// <summary>How many arrays are in use but left out of <see cref="ArraysOf"/> to keep the page quick.</summary>
    public static int HiddenArraysOf(ExecutionState state)
    {
        var reached = Reached(state, Users(state));
        return reached.Count - Drawn(state, reached).Count;
    }

    private static SortedSet<int> Reached(ExecutionState state, Dictionary<int, List<string>> users)
    {
        var reached = new SortedSet<int>(users.Keys);
        reached.UnionWith(WithoutVariable(state));
        return reached;
    }

    /// <summary>
    /// The arrays that are in use even if no variable refers to them: held by a for-each loop, or on
    /// their way into or out of a method.
    /// </summary>
    private static IEnumerable<int> WithoutVariable(ExecutionState state)
    {
        var passing = state.Known.Concat(state.Callers.SelectMany(frame => frame.Known)).Select(part => part.Value)
            .Append(state.Returned?.Value);

        return HeldByLoops(state).Concat(passing.OfType<ArrayReference>().Select(reference => reference.Object));
    }

    /// <summary>The arrays that the started for-each loops of every method on the stack are going through.</summary>
    private static HashSet<int> HeldByLoops(ExecutionState state) => state.Callers
        .SelectMany(frame => frame.Scopes)
        .Concat(state.Scopes)
        .Select(scope => scope.Place)
        .OfType<ForEachPlace>()
        .Select(place => place.Array.Object)
        .ToHashSet();

    /// <summary>The arrays the last step used come first, so what it did can be seen; then the oldest.</summary>
    private static SortedSet<int> Drawn(ExecutionState state, SortedSet<int> reached)
    {
        var used = state.Reads.Select(read => read.Object).ToHashSet();
        if (state.Change?.Object is { } changed)
        {
            used.Add(changed);
        }

        var drawn = new SortedSet<int>();
        var room = MaxDrawnElements;
        foreach (var number in reached.OrderByDescending(used.Contains))
        {
            var cost = Math.Max(state.Heap[number - 1].Elements.Count, MinArrayCost);
            if (cost <= room)
            {
                drawn.Add(number);
                room -= cost;
            }
        }

        return drawn;
    }

    /// <summary>
    /// Which variables refer to each array, main first. A row of a two-dimensional array is also
    /// referred to by its place in it, such as g[0], or #1[0] if no variable holds the outer array.
    /// </summary>
    public static Dictionary<int, List<string>> Users(ExecutionState state)
    {
        var users = new Dictionary<int, List<string>>();
        foreach (var (name, value) in Variables(state))
        {
            if (value is ArrayReference reference)
            {
                Add(users, reference.Object, name);
            }
        }

        var outer = users.Keys.Concat(WithoutVariable(state)).Distinct()
            .Where(number => state.Heap[number - 1].Rank == 2)
            .Order()
            .ToList();
        foreach (var number in outer)
        {
            // Each name once: a recursion repeats a method's names, and every row would repeat them again.
            IReadOnlyList<string> names = users.TryGetValue(number, out var found)
                ? [.. found.Distinct()]
                : [LabelOf(number)];
            var rows = state.Heap[number - 1].Elements;
            for (var i = 0; i < rows.Count; i++)
            {
                var row = ((ArrayReference)rows[i]).Object;
                foreach (var name in names)
                {
                    Add(users, row, WorkspaceViewBuilder.TargetOf(name, i));
                }
            }
        }

        return users;
    }

    /// <summary>
    /// One entry for each String object, not for each text: two entries may hold the same characters.
    /// That difference is what == asks about.
    /// </summary>
    public static IReadOnlyList<TextObjectView> TextsOf(ExecutionState state)
    {
        var order = new List<StringValue>();
        var users = new Dictionary<StringValue, List<string>>(ReferenceEqualityComparer.Instance);

        void Note(Value? value, string name)
        {
            if (value is not StringValue text)
            {
                return;
            }

            if (!users.ContainsKey(text))
            {
                order.Add(text);
            }

            Add(users, text, name);
        }

        foreach (var (name, value) in Variables(state))
        {
            Note(value, name);
        }

        foreach (var number in Drawn(state, Reached(state, Users(state))))
        {
            var elements = state.Heap[number - 1].Elements;
            for (var i = 0; i < elements.Count; i++)
            {
                Note(elements[i], WorkspaceViewBuilder.TargetOf(LabelOf(number), i));
            }
        }

        return order.Select(text => new TextObjectView(ValueFormatter.Quote(text.Text, MaxTextLength), users[text]))
            .ToList();
    }

    /// <summary>Every variable of every method on the stack; named with its method once there are calls.</summary>
    private static IEnumerable<(string Name, Value? Value)> Variables(ExecutionState state)
    {
        var frames = state.Callers
            .Select(frame => (Method: frame.Method?.Name ?? "main", frame.Scopes))
            .Append((Method: state.Method?.Name ?? "main", state.Scopes));
        var alone = state.Callers.IsEmpty;

        return frames.SelectMany(frame => frame.Scopes
            .SelectMany(scope => scope.Variables)
            .Select(variable => (alone ? variable.Name : $"{frame.Method}: {variable.Name}", variable.Value)));
    }

    private static string LabelOf(int number) => string.Create(CultureInfo.InvariantCulture, $"#{number}");

    private static void Add<TKey>(Dictionary<TKey, List<string>> users, TKey key, string name) where TKey : notnull
    {
        if (!users.TryGetValue(key, out var names))
        {
            users[key] = names = [];
        }

        names.Add(name);
    }

    /// <summary>One cell per element, marked if the last step wrote or read it.</summary>
    private static ArrayView View(int number, IReadOnlyList<string> users, ExecutionState state)
    {
        var array = state.Heap[number - 1];
        var read = state.Reads.Where(r => r.Object == number).Select(r => r.Index).ToHashSet();
        var written = state.Change is { Object: { } changed } change && changed == number ? change : null;

        var cells = array.Elements.Select((element, index) => written?.Index == index
            ? new ArrayCellView(ValueFormatter.FormatElement(element),
                PreviousValue: ValueFormatter.FormatElement(written.OldValue!))
            : new ArrayCellView(ValueFormatter.FormatElement(element), WasRead: read.Contains(index)));

        return new ArrayView(LabelOf(number),
            new TypeSymbol(array.ElementType).ToString(), users, cells.ToList())
        {
            HoldsRows = array.Rank == 2
        };
    }
}
