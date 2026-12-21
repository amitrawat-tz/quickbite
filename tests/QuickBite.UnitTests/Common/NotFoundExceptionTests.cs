using QuickBite.Application.Common.Exceptions;

namespace QuickBite.UnitTests.Common;

public class NotFoundExceptionTests
{
    private sealed class Restaurant;

    [Fact]
    public void For_UsesTypeNameInMessage()
    {
        var id = Guid.Parse("0193f1a2-0000-7000-8000-000000000001");

        var ex = NotFoundException.For<Restaurant>(id);

        ex.Resource.ShouldBe("Restaurant");
        ex.ResourceId.ShouldBe(id);
        ex.Message.ShouldBe("Restaurant '0193f1a2-0000-7000-8000-000000000001' was not found.");
    }
}
