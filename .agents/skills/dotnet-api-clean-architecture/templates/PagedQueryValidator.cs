// Template: Validator de Query paginada — hereda PagedQueryValidator<T>,
// que ya valida Page >= 1 y 1 <= Limit <= 100. Solo agregar reglas del filtro.
// Reemplazar {MODULO} por el nombre real.
// Ubicación: Application/Features/{MODULO}/Validators/GetAll{MODULO}QueryValidator.cs

using Application.Features.{MODULO}.Queries;
using Backend.Application.Common.Pagination;
using FluentValidation;

namespace Application.Features.{MODULO}.Validators;

public sealed class GetAll{MODULO}QueryValidator : PagedQueryValidator<GetAll{MODULO}Query>
{
    public GetAll{MODULO}QueryValidator()
    {
        // Las reglas de Page/Limit ya están en la clase base — no repetirlas aquí.

        RuleFor(x => x.Name)
            .MaximumLength(200)
            .When(x => !string.IsNullOrWhiteSpace(x.Name))
            .WithMessage("El nombre no puede superar los 200 caracteres.");

        RuleFor(x => x.Estado)
            .Must(estado => estado is null or 0 or 1)
            .When(x => x.Estado.HasValue)
            .WithMessage("Estado debe ser 0 (inactivo) o 1 (activo).");
    }
}
