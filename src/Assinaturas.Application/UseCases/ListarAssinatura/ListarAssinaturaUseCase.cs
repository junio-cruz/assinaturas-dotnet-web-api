using Assinaturas.Application.Common;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.ListarAssinaturas;

public sealed record ListarAssinaturasQuery(
    int PageSize = 20,
    string? Cursor = null,
    Guid? ClienteId = null);

public sealed record AssinaturaResumoDto(
    Guid Id,
    Guid ClienteId,
    Guid PlanoId,
    string Status,
    DateTime DataInicioUtc);

public sealed class ListarAssinaturasUseCase
{
    private readonly IAssinaturaRepository _assinaturaRepository;

    public ListarAssinaturasUseCase(IAssinaturaRepository assinaturaRepository)
    {
        _assinaturaRepository = assinaturaRepository;
    }

    public async Task<CursorPaginatedResult<AssinaturaResumoDto>> ExecutarAsync(
        ListarAssinaturasQuery query,
        CancellationToken cancellationToken = default)
    {
        var (items, nextCursor) = await _assinaturaRepository.ListarPaginadoAsync(
            query.PageSize,
            query.Cursor,
            query.ClienteId,
            cancellationToken);

        var dtos = items
            .Select(a => new AssinaturaResumoDto(
                a.Id,
                a.ClienteId,
                a.PlanoId,
                a.Status.ToString(),
                a.DataInicioUtc))
            .ToList();

        return new CursorPaginatedResult<AssinaturaResumoDto>(dtos, nextCursor);
    }
}
