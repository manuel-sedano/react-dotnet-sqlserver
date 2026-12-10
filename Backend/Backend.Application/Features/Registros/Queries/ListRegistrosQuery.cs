using Backend.Application.Common.Pagination;
using Backend.Application.Features.Registros.DTOs;

namespace Backend.Application.Features.Registros.Queries;

public sealed class ListRegistrosQuery : PagedQuery<PaginatedResponse<RegistroDto>> { }
