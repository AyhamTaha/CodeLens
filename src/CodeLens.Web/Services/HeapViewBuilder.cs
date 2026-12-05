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
    /// The arrays some variable refers to, or that are on their way into or out of a method. One that
    /// nothing refers to any more is left out; Java would free its memory.
    /// </summary>
    public static IReadOnlyList<ArrayView> ArraysOf(ExecutionState state)
    {
        var users = Users(state);
        var reached = new SortedSet<int>(users.Keys);

        var passing = state.Known.Concat(state.Callers.SelectMany(frame => frame.Known)).Select(part => part.Value)
            .Append(state.Returned?.Value);
        foreach (var reference in passing.OfType<ArrayReference>())
        {
            reached.Add(reference.Object);
        }

        return reached.Select(number => View(number, users.GetValueOrDefault(number) ?? [], state)).ToList();
    }

    /// <summary>Which variables refer to each array, main first.</summary>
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

        foreach (var array in ArraysOf(state))
        {
            var elements = state.Heap[int.Parse(array.Label.AsSpan(1), CultureInfo.InvariantCulture) - 1].Elements;
            for (var i = 0; i < elements.Count; i++)
            {
                Note(elements[i], WorkspaceViewBuilder.TargetOf(array.Label, i));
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

        return new ArrayView(string.Create(CultureInfo.InvariantCulture, $"#{number}"),
            new TypeSymbol(array.ElementType).ToString(), users, cells.ToList());
    }
}
