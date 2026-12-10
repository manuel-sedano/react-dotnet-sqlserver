using Backend.Application.Common.Interfaces;
using Backend.Application.Features.Registros.Commands;
using Backend.Application.Features.Registros.Handlers;
using Backend.Application.Features.Registros.Validators;
using Backend.Domain.Exceptions;
using MediatR;
using Moq;

namespace Backend.UnitTests.Registros;

public sealed class DeleteRegistroTestsSubtask6_2
{
    [Fact(DisplayName = "subtask-6-2-01: Delete an existing Registro through DeleteRegistroHandler")]
    public async Task Subtask_6_2_01_DeletesExistingRegistroThroughHandler()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;
        const int existingId = 91;
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        service.Setup(s => s.DeleteAsync(existingId, cancellationToken)).ReturnsAsync(true);
        var handler = new DeleteRegistroHandler(service.Object);

        var result = await handler.Handle(new DeleteRegistroCommand(existingId), cancellationToken);

        Assert.Equal(Unit.Value, result);
        service.Verify(s => s.DeleteAsync(existingId, cancellationToken), Times.Once);
    }

    [Fact(DisplayName = "subtask-6-2-02: Delete an unknown Registro ID")]
    public async Task Subtask_6_2_02_ThrowsForUnknownRegistroId()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        var cancellationToken = cancellationTokenSource.Token;
        const int unknownId = 404;
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        service.Setup(s => s.DeleteAsync(unknownId, cancellationToken)).ReturnsAsync(false);
        var handler = new DeleteRegistroHandler(service.Object);

        var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => handler.Handle(new DeleteRegistroCommand(unknownId), cancellationToken));

        Assert.Equal("Registro", exception.EntityName);
        Assert.Equal(unknownId, exception.EntityId);
        service.Verify(s => s.DeleteAsync(unknownId, cancellationToken), Times.Once);
    }

    [Fact(DisplayName = "subtask-6-2-03: Reject non-positive delete identifiers")]
    public void Subtask_6_2_03_RejectsNonPositiveDeleteIdentifiers()
    {
        var validator = new DeleteRegistroCommandValidator();

        Assert.False(validator.Validate(new DeleteRegistroCommand(0)).IsValid);
        Assert.False(validator.Validate(new DeleteRegistroCommand(-12)).IsValid);
        Assert.True(validator.Validate(new DeleteRegistroCommand(1)).IsValid);
    }
}
