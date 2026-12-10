using Backend.Application.Common.Interfaces;
using Backend.Application.Common.Interfaces.Security;
using Backend.Application.Common.Pagination;
using Backend.Application.Features.Registros.Commands;
using Backend.Application.Features.Registros.DTOs;
using Backend.Application.Features.Registros.Handlers;
using Backend.Application.Features.Registros.Queries;
using Backend.Application.Features.Registros.Validators;
using Backend.Domain.Exceptions;
using Moq;

namespace Backend.UnitTests.Registros;

public sealed class RegistroTests
{
    [Theory]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void CreateRejectsMissingName(string? name, string? description)
    {
        var result = new CreateRegistroCommandValidator().Validate(new CreateRegistroCommand(name ?? string.Empty, description));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void ValidatesLengthsAndAcceptsOptionalDescription()
    {
        var validator = new CreateRegistroCommandValidator();
        Assert.False(validator.Validate(new CreateRegistroCommand(new string('x', 201), null)).IsValid);
        Assert.False(validator.Validate(new CreateRegistroCommand("valid", new string('x', 1001))).IsValid);
        Assert.True(validator.Validate(new CreateRegistroCommand("valid", null)).IsValid);
        Assert.False(new UpdateRegistroCommandValidator().Validate(new UpdateRegistroCommand(0, "valid", null)).IsValid);
    }

    [Theory]
    [InlineData(0, 10, false)]
    [InlineData(1, 0, false)]
    [InlineData(1, 101, false)]
    [InlineData(1, 100, true)]
    public void PaginationUsesSharedValidator(int page, int limit, bool expected)
    {
        Assert.Equal(expected, new ListRegistrosQueryValidator().Validate(new ListRegistrosQuery { Page = page, Limit = limit }).IsValid);
    }

    [Fact]
    public async Task ListForwardsPageAndLimit()
    {
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        var expected = new PaginatedResponse<RegistroDto> { Page = 2, Limit = 10, Total = 21 };
        service.Setup(s => s.ListAsync(2, 10, default)).ReturnsAsync(expected);
        var result = await new ListRegistrosHandler(service.Object).Handle(new() { Page = 2, Limit = 10 }, default);
        Assert.Same(expected, result);
        Assert.Equal(3, result.TotalPages);
    }

    [Fact]
    public async Task MissingRegistroUsesDomainException()
    {
        var service = new Mock<IRegistroService>();
        service.Setup(s => s.GetAsync(42, default)).ReturnsAsync((RegistroDto?)null);
        service.Setup(s => s.UpdateAsync(42, "test", null, default)).ReturnsAsync(false);
        service.Setup(s => s.DeleteAsync(42, default)).ReturnsAsync(false);
        await Assert.ThrowsAsync<EntityNotFoundException>(() => new GetRegistroHandler(service.Object).Handle(new(42), default));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => new UpdateRegistroHandler(service.Object).Handle(new(42, "test", null), default));
        await Assert.ThrowsAsync<EntityNotFoundException>(() => new DeleteRegistroHandler(service.Object).Handle(new(42), default));
    }

    [Fact]
    public async Task CreateUsesAuthenticatedSubject()
    {
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        var user = new Mock<ICurrentUserService>();
        user.Setup(u => u.GetClaimValue("sub")).Returns("authenticated-subject");
        var expected = new RegistroDto(1, "test", null, DateTime.UtcNow);
        service.Setup(s => s.CreateAsync("test", null, "authenticated-subject", default)).ReturnsAsync(expected);
        Assert.Same(expected, await new CreateRegistroHandler(service.Object, user.Object).Handle(new("test", null), default));
        user.Setup(u => u.GetClaimValue("sub")).Returns((string?)null);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => new CreateRegistroHandler(service.Object, user.Object).Handle(new("test", null), default));
    }
}
