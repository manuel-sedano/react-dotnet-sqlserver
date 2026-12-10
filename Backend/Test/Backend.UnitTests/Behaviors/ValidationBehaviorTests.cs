using Backend.Application.Common.Behaviors;
using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Moq;

namespace Backend.UnitTests.Behaviors;

public sealed class ValidationBehaviorTests
{
    public sealed record TestRequest(string Value) : IRequest<string>;

    [Fact]
    public async Task Handle_WhenNoValidators_CallsNext()
    {
        var behavior = new ValidationBehavior<TestRequest, string>([]);
        var nextCalled = false;

        Task<string> Next()
        {
            nextCalled = true;
            return Task.FromResult("ok");
        }

        var result = await behavior.Handle(new TestRequest("x"), Next, CancellationToken.None);

        nextCalled.Should().BeTrue();
        result.Should().Be("ok");
    }

    [Fact]
    public async Task Handle_WhenValidationPasses_CallsNext()
    {
        var validatorMock = new Mock<IValidator<TestRequest>>();
        validatorMock
            .Setup(v => v.Validate(It.IsAny<ValidationContext<TestRequest>>()))
            .Returns(new ValidationResult());

        var behavior = new ValidationBehavior<TestRequest, string>([validatorMock.Object]);
        var nextCalled = false;

        Task<string> Next()
        {
            nextCalled = true;
            return Task.FromResult("ok");
        }

        await behavior.Handle(new TestRequest("valid"), Next, CancellationToken.None);

        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhenValidationFails_ThrowsValidationException()
    {
        var failures = new List<ValidationFailure>
        {
            new("Value", "Value is required") { ErrorCode = "NOT_EMPTY" }
        };

        var validatorMock = new Mock<IValidator<TestRequest>>();
        validatorMock
            .Setup(v => v.Validate(It.IsAny<ValidationContext<TestRequest>>()))
            .Returns(new ValidationResult(failures));

        var behavior = new ValidationBehavior<TestRequest, string>([validatorMock.Object]);

        await behavior.Invoking(b =>
                b.Handle(new TestRequest(""), () => Task.FromResult("ok"), CancellationToken.None))
            .Should().ThrowAsync<ValidationException>()
            .Where(ex => ex.Errors.Any(e => e.ErrorCode == "NOT_EMPTY"));
    }

    [Fact]
    public async Task Handle_WhenMultipleValidatorsFail_AggregatesAllErrors()
    {
        var failures1 = new List<ValidationFailure>
        {
            new("Value", "Error 1") { ErrorCode = "ERR_1" }
        };
        var failures2 = new List<ValidationFailure>
        {
            new("Value", "Error 2") { ErrorCode = "ERR_2" }
        };

        var validator1 = new Mock<IValidator<TestRequest>>();
        validator1.Setup(v => v.Validate(It.IsAny<ValidationContext<TestRequest>>()))
            .Returns(new ValidationResult(failures1));

        var validator2 = new Mock<IValidator<TestRequest>>();
        validator2.Setup(v => v.Validate(It.IsAny<ValidationContext<TestRequest>>()))
            .Returns(new ValidationResult(failures2));

        var behavior = new ValidationBehavior<TestRequest, string>(
            [validator1.Object, validator2.Object]);

        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => behavior.Handle(new TestRequest(""), () => Task.FromResult("ok"), CancellationToken.None));

        ex.Errors.Should().HaveCount(2);
        ex.Errors.Should().Contain(e => e.ErrorCode == "ERR_1");
        ex.Errors.Should().Contain(e => e.ErrorCode == "ERR_2");
    }
}
