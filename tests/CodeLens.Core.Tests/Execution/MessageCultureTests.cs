using System.Globalization;
using CodeLens.Core.Execution;

namespace CodeLens.Core.Tests.Execution;

public sealed class MessageCultureTests
{
    [Fact]
    public void OutputLimitMessage_UnderAnotherCulture_UsesInvariantNumbers()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var limits = ExecutionLimits.Default with { MaxOutputLength = 1000 };

            var state = TestPrograms.Debug(
                $"String s = \"{new String('a', 600)}\";\nSystem.out.print(s);\nSystem.out.print(s);", limits).RunToEnd();

            Assert.Contains("1,000", state.Error!.Message);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
