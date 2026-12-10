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

public sealed class CreateRegistroConnection_subtask_7_2_Tests
{
    [Fact(DisplayName = "subtask-7-2-01")]
    public async Task subtask_7_2_01_ValidCommand_ForwardsServerSubjectAndCancellationToken()
    {
        using var cancellationSource = new CancellationTokenSource();
        var cancellationToken = cancellationSource.Token;
        var command = new CreateRegistroCommand("Write quarterly report", "Include delivery milestones");
        var expected = new RegistroDto(27, command.Nombre, command.Descripcion, DateTime.UtcNow);
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        var currentUser = new Mock<ICurrentUserService>(MockBehavior.Strict);

        currentUser.Setup(user => user.GetClaimValue("sub")).Returns("server-authenticated-subject");
        service
            .Setup(registros => registros.CreateAsync(
                command.Nombre,
                command.Descripcion,
                "server-authenticated-subject",
                cancellationToken))
            .ReturnsAsync(expected);
        var handler = new CreateRegistroHandler(service.Object, currentUser.Object);

        var result = await handler.Handle(command, cancellationToken);

        Assert.Same(expected, result);
        service.Verify(registros => registros.CreateAsync(
            command.Nombre,
            command.Descripcion,
            "server-authenticated-subject",
            cancellationToken), Times.Once);
    }

    [Theory(DisplayName = "subtask-7-2-02")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("overlength")]
    public async Task subtask_7_2_02_InvalidTitle_StopsPipelineBeforePersistence(string? titleKind)
    {
        var title = titleKind switch
        {
            null => null!,
            "overlength" => new string('x', 201),
            _ => titleKind
        };
        var command = new CreateRegistroCommand(title, "description");
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        var validator = new CreateRegistroCommandValidator();
        var behavior = new ValidationBehavior<CreateRegistroCommand, RegistroDto>([validator]);
        var nextCalled = false;

        Task<RegistroDto> Next()
        {
            nextCalled = true;
            return service.Object.CreateAsync(command.Nombre, command.Descripcion, "subject", CancellationToken.None);
        }

        await Assert.ThrowsAsync<ValidationException>(
            () => behavior.Handle(command, Next, CancellationToken.None));

        Assert.False(nextCalled);
        service.Verify(registros => registros.CreateAsync(
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory(DisplayName = "subtask-7-2-03")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("overlength")]
    public async Task subtask_7_2_03_InvalidAuthenticatedSubject_RejectsCreation(string? subjectKind)
    {
        var subject = subjectKind == "overlength" ? new string('s', 257) : subjectKind;
        var service = new Mock<IRegistroService>(MockBehavior.Strict);
        var currentUser = new Mock<ICurrentUserService>(MockBehavior.Strict);
        currentUser.Setup(user => user.GetClaimValue("sub")).Returns(subject);
        var handler = new CreateRegistroHandler(service.Object, currentUser.Object);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            () => handler.Handle(new CreateRegistroCommand("Valid title", null), CancellationToken.None));

        service.Verify(registros => registros.CreateAsync(
            It.IsAny<string>(),
            It.IsAny<string?>(),
            It.IsAny<string>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}
