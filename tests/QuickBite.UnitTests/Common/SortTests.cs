using QuickBite.Application.Common.Sorting;
using SortDirection = QuickBite.Application.Common.Sorting.SortDirection;

namespace QuickBite.UnitTests.Common;

public class SortTests
{
    private static readonly string[] Fields = ["name", "joinedAt"];

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("name")]
    [InlineData("NAME")]
    [InlineData(" joinedat ")]
    public void IsValidField_EmptyOrAllowed_IsTrue(string? value)
    {
        Sort.IsValidField(value, Fields).ShouldBeTrue();
    }

    [Theory]
    [InlineData("rating")]
    [InlineData("1")]
    public void IsValidField_Unknown_IsFalse(string value)
    {
        Sort.IsValidField(value, Fields).ShouldBeFalse();
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("asc", true)]
    [InlineData("DESC", true)]
    [InlineData("down", false)]
    [InlineData("1", false)]
    public void IsValidDirection_AcceptsOnlyAscOrDesc(string? value, bool expected)
    {
        Sort.IsValidDirection(value).ShouldBe(expected);
    }

    [Theory]
    [InlineData(null, SortDirection.Asc)]
    [InlineData("asc", SortDirection.Asc)]
    [InlineData("Desc", SortDirection.Desc)]
    [InlineData(" desc ", SortDirection.Desc)]
    public void ParseDirection_DefaultsToAscending(string? value, SortDirection expected)
    {
        Sort.ParseDirection(value).ShouldBe(expected);
    }

    [Fact]
    public void Is_ComparesIgnoringCaseAndSpaces()
    {
        Sort.Is(" Price ", "price").ShouldBeTrue();
        Sort.Is(null, "price").ShouldBeFalse();
    }
}
