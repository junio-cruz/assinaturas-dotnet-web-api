using Assinaturas.Application.Common;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.ListarCobrancas;

public sealed record ListarCobrancasQuery(
    int PageSize = 20,
    string? Cursor = null,
    StatusCobranca? Status = null,
    Guid? AssinaturaId = null,
    Guid? ClienteId = null);

public sealed record CobrancaResumoDto(
    Guid Id,
    Guid AssinaturaId,
    decimal Valor,
    StatusCobranca Status,
    DateTime VencimentoUtc,
    DateTime? PagoEmUtc);

public sealed class ListarCobrancasUseCase
{
    private readonly ICobrancaRepository _cobrancaRepository;

    public ListarCobrancasUseCase(ICobrancaRepository cobrancaRepository)
    {
        _cobrancaRepository = cobrancaRepository;
    }

    public async Task<CursorPaginatedResult<CobrancaResumoDto>> ExecutarAsync(
        ListarCobrancasQuery query,
        CancellationToken cancellationToken = default)
    {
        var (items, nextCursor) = await _cobrancaRepository.ListarPaginadoAsync(
            query.PageSize,
            query.Cursor,
            query.Status,
            query.AssinaturaId,
            query.ClienteId,
            cancellationToken);

        var dtos = items
            .Select(c => new CobrancaResumoDto(
                c.Id,
                c.AssinaturaId,
                c.Valor,
                c.Status,
                c.VencimentoUtc,
                c.PagoEmUtc))
            .ToList();

        return new CursorPaginatedResult<CobrancaResumoDto>(dtos, nextCursor);
    }
}
