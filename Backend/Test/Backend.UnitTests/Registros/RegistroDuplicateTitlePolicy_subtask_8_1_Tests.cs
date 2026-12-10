using Backend.Application.Common.Behaviors;
using Backend.Application.Common.Interfaces;
using Backend.Application.Common.Interfaces.Security;
using Backend.Application.Features.Registros.Commands;
using Backend.Application.Features.Registros.DTOs;
using Backend.Application.Features.Registros.Handlers;
using Backend.Application.Features.Registros.Validators;
using FluentValidation;
using Moq;

namespace Backend.UnitTests.Registros;

public sealed class RegistroDuplicateTitlePolicy_subtask_8_1_Tests
{
    [Fact(DisplayName = "subtask-8-1-TC01: CreateRegistroHandler allows duplicate non-blank names with distinct IDs")]
    public async Task subtask_8_1_TC01_CreateHandlerAllowsDuplicateNonBlankNamesWithDistinctIds()
    {
        const string nombre = "Same task title";
        const string subject = "authenticated-subject";
        var first = new RegistroDto(1, nombre, null, DateTime.UtcNow);
        var second = new RegistroDto(2, nombre, null, DateTime.UtcNow);
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        var currentUser = new Mock<ICurrentUserService>(MockBehavior.Strict);

        currentUser.Setup(user => user.GetClaimValue("sub")).Returns(subject);
        service.SetupSequence(s => s.CreateAsync(nombre, null, subject, default))
            .ReturnsAsync(first)
            .ReturnsAsync(second);
        var handler = new CreateRegistroHandler(service.Object, currentUser.Object);

        var firstResult = await handler.Handle(new CreateRegistroCommand(nombre, null), default);
        var secondResult = await handler.Handle(new CreateRegistroCommand(nombre, null), default);

        Assert.Equal(nombre, firstResult.Nombre);
        Assert.Equal(nombre, secondResult.Nombre);
        Assert.NotEqual(firstResult.IdRegistro, secondResult.IdRegistro);
        service.Verify(s => s.CreateAsync(nombre, null, subject, default), Times.Exactly(2));
    }

    [Fact(DisplayName = "subtask-8-1-TC02: Blank names remain invalid and do not invoke creation through validation pipeline")]
    public async Task subtask_8_1_TC02_BlankNamesRemainInvalidAndDoNotInvokeService()
    {
        var validator = new CreateRegistroCommandValidator();
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        var currentUser = new Mock<ICurrentUserService>(MockBehavior.Strict);
        var handler = new CreateRegistroHandler(service.Object, currentUser.Object);
        var behavior = new ValidationBehavior<CreateRegistroCommand, RegistroDto>([validator]);

        foreach (var nombre in new[] { string.Empty, "   " })
        {
            var command = new CreateRegistroCommand(nombre, null);
            Assert.False(validator.Validate(command).IsValid);
            var nextInvoked = false;

            await Assert.ThrowsAsync<ValidationException>(() => behavior.Handle(
                command,
                async () =>
                {
                    nextInvoked = true;
                    return await handler.Handle(command, default);
                },
                default));

            Assert.False(nextInvoked);
        }

        Assert.Empty(service.Invocations);
    }
}
