using QuickBite.Domain.Common;

namespace QuickBite.UnitTests.Common;

public class EntityTests
{
    private sealed class Apple : Entity
    {
        public Apple(Guid id) => Id = id;
    }

    private sealed class Pear : Entity
    {
        public Pear(Guid id) => Id = id;
    }

    [Fact]
    public void Equals_SameTypeAndId_IsTrue()
    {
        var id = Guid.NewGuid();

        new Apple(id).Equals(new Apple(id)).ShouldBeTrue();
        new Apple(id).GetHashCode().ShouldBe(new Apple(id).GetHashCode());
    }

    [Fact]
    public void Equals_DifferentId_IsFalse()
    {
        new Apple(Guid.NewGuid()).Equals(new Apple(Guid.NewGuid())).ShouldBeFalse();
    }

    [Fact]
    public void Equals_DifferentTypeSameId_IsFalse()
    {
        var id = Guid.NewGuid();

        new Apple(id).Equals(new Pear(id)).ShouldBeFalse();
    }

    [Fact]
    public void Equals_NullOrOtherObject_IsFalse()
    {
        var apple = new Apple(Guid.NewGuid());

        apple.Equals(null).ShouldBeFalse();
        apple.Equals("apple").ShouldBeFalse();
    }
}
