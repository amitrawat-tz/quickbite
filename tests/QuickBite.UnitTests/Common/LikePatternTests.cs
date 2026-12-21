using QuickBite.Infrastructure.Persistence;

namespace QuickBite.UnitTests.Common;

public class LikePatternTests
{
    [Theory]
    [InlineData("Delhi", "Delhi")]
    [InlineData("100%", @"100\%")]
    [InlineData("new_town", @"new\_town")]
    [InlineData(@"a\b", @"a\\b")]
    public void Escape_MakesWildcardsLiteral(string input, string expected)
    {
        LikePattern.Escape(input).ShouldBe(expected);
    }
}
