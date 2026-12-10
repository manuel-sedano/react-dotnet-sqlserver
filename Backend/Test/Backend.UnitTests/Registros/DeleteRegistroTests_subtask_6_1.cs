using Backend.Application.Common.Interfaces;
using Backend.Application.Features.Registros.Commands;
using Backend.Application.Features.Registros.Handlers;
using Backend.Application.Features.Registros.Validators;
using Backend.Domain.Exceptions;
using MediatR;
using Moq;

namespace Backend.UnitTests.Registros;

public sealed class DeleteRegistroTests
{
    [Fact(DisplayName = "subtask-6-1-T1: Reject invalid delete identifiers")]
    public void Subtask_6_1_T1_RejectsInvalidDeleteIdentifiers()
    {
        var validator = new DeleteRegistroCommandValidator();

        Assert.False(validator.Validate(new DeleteRegistroCommand(0)).IsValid);
        Assert.False(validator.Validate(new DeleteRegistroCommand(-1)).IsValid);
        Assert.True(validator.Validate(new DeleteRegistroCommand(1)).IsValid);
    }

    [Fact(DisplayName = "subtask-6-1-T2: Delete an existing registro by ID")]
    public async Task Subtask_6_1_T2_DeletesExistingRegistroById()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        service.Setup(s => s.DeleteAsync(42, cancellationToken)).ReturnsAsync(true);
        var handler = new DeleteRegistroHandler(service.Object);

        var result = await handler.Handle(new DeleteRegistroCommand(42), cancellationToken);

        Assert.Equal(Unit.Value, result);
        service.Verify(s => s.DeleteAsync(42, cancellationToken), Times.Once);
    }

    [Fact(DisplayName = "subtask-6-1-T3: Report an unknown delete ID explicitly")]
    public async Task Subtask_6_1_T3_ReportsUnknownDeleteIdExplicitly()
    {
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        service.Setup(s => s.DeleteAsync(404, It.IsAny<CancellationToken>())).ReturnsAsync(false);
        var handler = new DeleteRegistroHandler(service.Object);

        var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => handler.Handle(new DeleteRegistroCommand(404), CancellationToken.None));

        Assert.Equal("Registro", exception.EntityName);
        Assert.Equal(404, exception.EntityId);
    }
}
