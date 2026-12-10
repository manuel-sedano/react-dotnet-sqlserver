using Backend.Application.Features.Registros.Commands;
using FluentValidation;

namespace Backend.Application.Features.Registros.Validators;

public sealed class UpdateRegistroCommandValidator : AbstractValidator<UpdateRegistroCommand>
{
    public UpdateRegistroCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.Nombre).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Descripcion).MaximumLength(1000);
    }
}
