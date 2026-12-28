using FluentAssertions;
using RoomieMatch.Application.Common;
using RoomieMatch.Domain.Common;

namespace RoomieMatch.UnitTests.Architecture;

public sealed class SolutionContractTests
{
    [Fact]
    public void DomainAssembly_ShouldHaveZeroExternalProjectDependencies()
    {
        var referenced = typeof(EntityBase).Assembly
            .GetReferencedAssemblies()
            .Select(a => a.Name)
            .ToList();

        referenced.Should().NotContain(name => name != null && name.StartsWith("RoomieMatch."));
        referenced.Should().NotContain(name => name != null && name.StartsWith("Microsoft.EntityFrameworkCore"));
    }

    [Fact]
    public void Result_OkAndFail_ShouldPreserveExpectedState()
    {
        var ok = Result<string>.Ok("ready", 201);
        ok.IsSuccess.Should().BeTrue();
        ok.Value.Should().Be("ready");
        ok.StatusCode.Should().Be(201);

        var fail = Result<string>.Fail(ErrorCodes.RoomNotVacant, "Room reserved", 409);
        fail.IsSuccess.Should().BeFalse();
        fail.ErrorCode.Should().Be("ROOM_NOT_VACANT");
        fail.StatusCode.Should().Be(409);
    }
}
