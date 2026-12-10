using Domain.Exceptions;

namespace UnitTests.Domain.Exceptions;

public sealed class DomainExceptionTests
{
    [Fact]
    public void DomainNotFoundException_ExpoeMensagem()
    {
        // Arrange / Act
        var ex = new DomainNotFoundException("não encontrado");

        // Assert
        Assert.Equal("não encontrado", ex.Message);
    }

    [Fact]
    public void BusinessRuleException_ExpoeMensagem()
    {
        // Arrange / Act
        var ex = new BusinessRuleException("regra");

        // Assert
        Assert.Equal("regra", ex.Message);
    }
}
