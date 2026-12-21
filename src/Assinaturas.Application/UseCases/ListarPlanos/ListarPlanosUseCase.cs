using Assinaturas.Application.Common;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.ListarPlanos;

public sealed record ListarPlanosQuery(
    int PageSize = 20,
    string? Cursor = null,
    string? Nome = null,
    bool? Ativo = null);

public sealed record PlanoResumoDto(
    Guid Id,
    string Nome,
    decimal PrecoMensal,
    bool Ativo);

public sealed class ListarPlanosUseCase
{
    private readonly IPlanoRepository _planoRepository;

    public ListarPlanosUseCase(IPlanoRepository planoRepository)
    {
        _planoRepository = planoRepository;
    }

    public async Task<CursorPaginatedResult<PlanoResumoDto>> ExecutarAsync(
        ListarPlanosQuery query,
        CancellationToken cancellationToken = default)
    {
        var (items, nextCursor) = await _planoRepository.ListarPaginadoAsync(
            query.PageSize,
            query.Cursor,
            query.Nome,
            query.Ativo,
            cancellationToken);

        var dtos = items
            .Select(p => new PlanoResumoDto(p.Id, p.Nome, p.PrecoMensal, p.Ativo))
            .ToList();

        return new CursorPaginatedResult<PlanoResumoDto>(dtos, nextCursor);
    }
}
