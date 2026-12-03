using CodeLens.Core.Compilation;
using CodeLens.Core.Tests.Java;

namespace CodeLens.Core.Tests.Diagnostics;

/// <summary>A message that quotes the program must stay readable whatever the program contains.</summary>
public sealed class LongTextTests
{
    private static readonly string Long = new('a', 900);

    public static TheoryData<string, string> Programs => new()
    {
        { "digits followed by letters", $"int x = 1{Long};" },
        { "dot without digits after it", $"double d = {new String('1', 900)}.;" },
        { "text as a statement", $"\"{Long}\";" },
        { "text where a name belongs", $"int \"{Long}\" = 1;" }
    };

    [Theory]
    [MemberData(nameof(Programs))]
    public void Compile_VeryLongPiece_IsNotCopiedWholeIntoTheMessage(string what, string source)
    {
        var diagnostics = Wrapped.Compile(source).Diagnostics;

        Assert.NotEmpty(diagnostics);
        Assert.All(diagnostics, d => Assert.True(d.Message.Length <= 120, $"{what}: {d.Message.Length} characters"));
    }
}
