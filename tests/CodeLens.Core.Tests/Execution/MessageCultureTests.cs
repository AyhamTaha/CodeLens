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
                $"string s = \"{new string('a', 600)}\";\nwrite(s);\nwrite(s);", limits).RunToEnd();

            Assert.Contains("1,000", state.Error!.Message);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
