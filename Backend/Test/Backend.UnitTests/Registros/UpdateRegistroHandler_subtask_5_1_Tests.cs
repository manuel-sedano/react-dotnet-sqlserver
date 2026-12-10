using Backend.Application.Common.Interfaces;
using Backend.Application.Features.Registros.Commands;
using Backend.Application.Features.Registros.Handlers;
using Backend.Application.Features.Registros.Validators;
using Backend.Domain.Exceptions;
using MediatR;
using Moq;

namespace Backend.UnitTests.Registros;

public sealed class UpdateRegistroHandler_subtask_5_1_Tests
{
    [Fact]
    public void subtask_5_1_01_ValidRenameCommandValidation()
    {
        var validator = new UpdateRegistroCommandValidator();

        Assert.True(validator.Validate(new UpdateRegistroCommand(1, "Renamed task", null)).IsValid);
        Assert.False(validator.Validate(new UpdateRegistroCommand(0, "Renamed task", null)).IsValid);
        Assert.False(validator.Validate(new UpdateRegistroCommand(-1, "Renamed task", null)).IsValid);
        Assert.False(validator.Validate(new UpdateRegistroCommand(1, string.Empty, null)).IsValid);
        Assert.False(validator.Validate(new UpdateRegistroCommand(1, "   ", null)).IsValid);
        Assert.False(validator.Validate(new UpdateRegistroCommand(1, new string('n', 201), null)).IsValid);
        Assert.False(validator.Validate(new UpdateRegistroCommand(1, "Renamed task", new string('d', 1001))).IsValid);
    }

    [Fact]
    public async Task subtask_5_1_02_SuccessfulUpdateDelegatesUnchangedIdentity()
    {
        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;
        var command = new UpdateRegistroCommand(73, "Renamed task", null);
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
    public async Task subtask_5_1_03_UnknownIdProducesExplicitFailure()
    {
        const int requestedId = 404;
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        service
            .Setup(s => s.UpdateAsync(requestedId, "Renamed task", null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        var handler = new UpdateRegistroHandler(service.Object);

        var exception = await Assert.ThrowsAsync<EntityNotFoundException>(
            () => handler.Handle(new UpdateRegistroCommand(requestedId, "Renamed task", null), CancellationToken.None));

        Assert.Equal("Registro", exception.EntityName);
        Assert.Equal(requestedId, exception.EntityId);
        Assert.Contains(requestedId.ToString(), exception.Message);
    }
}
