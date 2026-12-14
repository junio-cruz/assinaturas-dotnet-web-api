using Assinaturas.Application.Common;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.ListarAssinaturas;

public sealed record ListarAssinaturasQuery(
    int Page = 1,
    int PageSize = 10,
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

    public async Task<PaginatedResult<AssinaturaResumoDto>> ExecutarAsync(
        ListarAssinaturasQuery query,
        CancellationToken cancellationToken = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 10 : query.PageSize;

        var (items, totalCount) = await _assinaturaRepository.ListarPaginadoAsync(
            page,
            pageSize,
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

        return new PaginatedResult<AssinaturaResumoDto>(
            Items: dtos,
            Page: page,
            PageSize: pageSize,
            TotalCount: totalCount);
    }
}