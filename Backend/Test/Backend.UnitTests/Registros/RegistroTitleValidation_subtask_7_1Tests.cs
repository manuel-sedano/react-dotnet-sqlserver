using Backend.Application.Common.Behaviors;
using Backend.Application.Features.Registros.Commands;
using Backend.Application.Features.Registros.DTOs;
using Backend.Application.Features.Registros.Validators;
using FluentValidation;

namespace Backend.UnitTests.Registros;

public sealed class RegistroTitleValidation_subtask_7_1Tests
{
    [Fact(DisplayName = "subtask-7-1-create-blank-title")]
    public async Task subtask_7_1_create_blank_title()
    {
        var validator = new CreateRegistroCommandValidator();
        var blankTitles = new[]
        {
            string.Empty,
            "   ",
            ((string?)null) ?? string.Empty
        };

        foreach (var title in blankTitles)
        {
            var validationResult = validator.Validate(new CreateRegistroCommand(title, null));

            Assert.False(validationResult.IsValid);
            Assert.Contains(validationResult.Errors, failure => failure.PropertyName == "Nombre");
        }

        var behavior = new ValidationBehavior<CreateRegistroCommand, RegistroDto>([validator]);
        var nextCalled = false;

        Task<RegistroDto> Next()
        {
            nextCalled = true;
            return Task.FromResult(new RegistroDto(1, "should not persist", null, DateTime.UtcNow));
        }

        foreach (var title in blankTitles)
        {
            await Assert.ThrowsAsync<ValidationException>(
                () => behavior.Handle(new CreateRegistroCommand(title, null), Next, CancellationToken.None));
        }

        Assert.False(nextCalled);
    }

    [Fact(DisplayName = "subtask-7-1-rename-blank-title")]
    public void subtask_7_1_rename_blank_title()
    {
        var validator = new UpdateRegistroCommandValidator();

        foreach (var title in new[] { string.Empty, "   " })
        {
            var result = validator.Validate(new UpdateRegistroCommand(1, title, null));

            Assert.False(result.IsValid);
            Assert.Contains(result.Errors, failure => failure.PropertyName == "Nombre");
            Assert.DoesNotContain(result.Errors, failure => failure.PropertyName == "Id");
        }
    }

    [Fact(DisplayName = "subtask-7-1-valid-title-regression")]
    public void subtask_7_1_valid_title_regression()
    {
        var createResult = new CreateRegistroCommandValidator()
            .Validate(new CreateRegistroCommand("Buy groceries", null));
        var updateResult = new UpdateRegistroCommandValidator()
            .Validate(new UpdateRegistroCommand(1, "Buy groceries", "Updated title"));

        Assert.True(createResult.IsValid);
        Assert.True(updateResult.IsValid);
    }
}
