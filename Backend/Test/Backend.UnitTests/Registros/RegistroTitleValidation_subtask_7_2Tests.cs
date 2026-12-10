using Backend.Application.Common.Behaviors;
using Backend.Application.Features.Registros.Commands;
using Backend.Application.Features.Registros.DTOs;
using Backend.Application.Features.Registros.Validators;
using FluentValidation;

namespace Backend.UnitTests.Registros;

public sealed class RegistroTitleValidation_subtask_7_2Tests
{
    [Fact(DisplayName = "subtask-7-2-create-empty-title")]
    public async Task subtask_7_2_create_empty_title()
    {
        var validator = new CreateRegistroCommandValidator();
        var command = new CreateRegistroCommand(string.Empty, null);

        var result = validator.Validate(command);

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "Nombre");

        var nextCalled = false;
        var behavior = new ValidationBehavior<CreateRegistroCommand, RegistroDto>([validator]);

        await Assert.ThrowsAsync<ValidationException>(
            () => behavior.Handle(command, () =>
            {
                nextCalled = true;
                return Task.FromResult(new RegistroDto(1, "should not be created", null, DateTime.UtcNow));
            }, CancellationToken.None));

        Assert.False(nextCalled);
    }

    [Fact(DisplayName = "subtask-7-2-create-whitespace-title")]
    public void subtask_7_2_create_whitespace_title()
    {
        var result = new CreateRegistroCommandValidator()
            .Validate(new CreateRegistroCommand("   ", null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "Nombre");
    }

    [Fact(DisplayName = "subtask-7-2-rename-empty-title")]
    public void subtask_7_2_rename_empty_title()
    {
        var result = new UpdateRegistroCommandValidator()
            .Validate(new UpdateRegistroCommand(1, string.Empty, null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "Nombre");
        Assert.DoesNotContain(result.Errors, failure => failure.PropertyName == "Id");
    }

    [Fact(DisplayName = "subtask-7-2-rename-whitespace-title")]
    public void subtask_7_2_rename_whitespace_title()
    {
        var result = new UpdateRegistroCommandValidator()
            .Validate(new UpdateRegistroCommand(1, "   ", null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, failure => failure.PropertyName == "Nombre");
        Assert.DoesNotContain(result.Errors, failure => failure.PropertyName == "Id");
    }
}
