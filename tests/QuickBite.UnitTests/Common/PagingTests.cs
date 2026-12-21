using FluentValidation.TestHelper;
using QuickBite.Application.Common.Paging;

namespace QuickBite.UnitTests.Common;

public class PagingTests
{
    public sealed record ListThings(int Page = PagingDefaults.Page, int PageSize = PagingDefaults.PageSize) : IPagedQuery;

    private sealed class ListThingsValidator : PagedQueryValidator<ListThings>;

    private readonly ListThingsValidator _validator = new();

    [Fact]
    public void Defaults_AreValid()
    {
        _validator.TestValidate(new ListThings()).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Page_BelowOne_IsRejected(int page)
    {
        _validator.TestValidate(new ListThings(Page: page))
            .ShouldHaveValidationErrorFor(q => q.Page)
            .WithErrorMessage("page must be at least 1.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void PageSize_OutsideOneToHundred_IsRejected(int pageSize)
    {
        _validator.TestValidate(new ListThings(PageSize: pageSize))
            .ShouldHaveValidationErrorFor(q => q.PageSize)
            .WithErrorMessage("pageSize must be between 1 and 100.");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void PageSize_AtLimits_IsAccepted(int pageSize)
    {
        _validator.TestValidate(new ListThings(PageSize: pageSize)).ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData(0, 20, 0)]
    [InlineData(20, 20, 1)]
    [InlineData(21, 20, 2)]
    [InlineData(42, 20, 3)]
    [InlineData(5, 1, 5)]
    public void PagedResult_TotalPages_RoundsUp(int totalCount, int pageSize, int expectedPages)
    {
        new PagedResult<int>([], 1, pageSize, totalCount).TotalPages.ShouldBe(expectedPages);
    }
}
