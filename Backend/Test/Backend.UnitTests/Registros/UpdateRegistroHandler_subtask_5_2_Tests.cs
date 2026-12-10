using Backend.Application.Common.Interfaces;
using Backend.Application.Features.Registros.Commands;
using Backend.Application.Features.Registros.Handlers;
using Backend.Application.Features.Registros.Validators;
using Backend.Domain.Exceptions;
using MediatR;
using Moq;

namespace Backend.UnitTests.Registros;

public sealed class UpdateRegistroHandler_subtask_5_2_Tests
{
    [Fact]
    public void subtask_5_2_01_RejectsBlankRenamedName()
    {
        var validator = new UpdateRegistroCommandValidator();

        Assert.False(validator.Validate(new UpdateRegistroCommand(1, string.Empty, null)).IsValid);
        Assert.False(validator.Validate(new UpdateRegistroCommand(1, "   ", null)).IsValid);
        Assert.True(validator.Validate(new UpdateRegistroCommand(1, "Renamed task", null)).IsValid);
    }

    [Fact]
    public async Task subtask_5_2_02_RenameForwardsRequestedTitleAndSucceeds()
    {
        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;
        var command = new UpdateRegistroCommand(29, "Updated title", "Updated description");
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        service
            .Setup(s => s.UpdateAsync(command.Id, command.Nombre, command.Descripcion, cancellationToken))
            .ReturnsAsync(true);
        var handler = new UpdateRegistroHandler(service.Object);

        var result = await handler.Handle(command, cancellationToken);

        Assert.Equal(Unit.Value, result);
        service.Verify(
            s => s.UpdateAsync(command.Id, command.Nombre, command.Descripcion, cancellationToken),
            Times.Once);
    }

    [Fact]
    public async Task subtask_5_2_03_UnknownIdFailsDuringRename()
    {
        const int unknownId = 404;
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        service
            .Setup(s => s.UpdateAsync(unknownId, "Updated title", null, CancellationToken.None))
            .ReturnsAsync(false);
        var handler = new UpdateRegistroHandler(service.Object);

        var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => handler.Handle(new UpdateRegistroCommand(unknownId, "Updated title", null), CancellationToken.None));

        Assert.Equal("Registro", exception.EntityName);
        Assert.Equal(unknownId, exception.EntityId);
    }
}
