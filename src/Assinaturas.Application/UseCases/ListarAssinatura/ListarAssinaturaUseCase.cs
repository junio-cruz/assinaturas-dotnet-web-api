using Assinaturas.Application.Common;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.ListarAssinaturas;

public sealed record ListarAssinaturasQuery(
    int PageSize = 20,
    string? Cursor = null,
    Guid? ClienteId = null,
    string? Email = null);

public sealed record AssinaturaResumoDto(
    Guid Id,
    Guid ClienteId,
    Guid PlanoId,
    string Status,
    DateTime DataInicioUtc);

public sealed class ListarAssinaturasUseCase
{
    private readonly IAssinaturaRepository _assinaturaRepository;
    private readonly IClienteRepository _clienteRepository;

    public ListarAssinaturasUseCase(
        IAssinaturaRepository assinaturaRepository,
        IClienteRepository clienteRepository)
    {
        _assinaturaRepository = assinaturaRepository;
        _clienteRepository = clienteRepository;
    }

    public async Task<CursorPaginatedResult<AssinaturaResumoDto>> ExecutarAsync(
        ListarAssinaturasQuery query,
        CancellationToken cancellationToken = default)
    {
        var clienteId = query.ClienteId;

        // Filtro por e-mail do cliente: resolve para o clienteId antes de paginar.
        if (clienteId is null && !string.IsNullOrWhiteSpace(query.Email))
        {
            var cliente = await _clienteRepository.ObterPorEmailAsync(query.Email, cancellationToken);
            if (cliente is null)
                return new CursorPaginatedResult<AssinaturaResumoDto>([], null);

            clienteId = cliente.Id;
        }

        var (items, nextCursor) = await _assinaturaRepository.ListarPaginadoAsync(
            query.PageSize,
            query.Cursor,
            clienteId,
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
