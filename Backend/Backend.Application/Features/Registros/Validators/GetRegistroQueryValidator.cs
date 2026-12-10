using Backend.Application.Features.Registros.Queries;
using FluentValidation;

namespace Backend.Application.Features.Registros.Validators;

public sealed class GetRegistroQueryValidator : AbstractValidator<GetRegistroQuery>
{
    public GetRegistroQueryValidator() => RuleFor(x => x.Id).GreaterThan(0);
}
