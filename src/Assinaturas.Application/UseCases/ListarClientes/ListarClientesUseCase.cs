using Assinaturas.Application.Common;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.ListarClientes;

public sealed record ListarClientesQuery(
    int PageSize = 20,
    string? Cursor = null);

public sealed record ClienteResumoDto(
    Guid Id,
    string Nome,
    string Email,
    string? Documento,
    DateTime DataCadastroUtc);

public sealed class ListarClientesUseCase
{
    private readonly IClienteRepository _clienteRepository;

    public ListarClientesUseCase(IClienteRepository clienteRepository)
    {
        _clienteRepository = clienteRepository;
    }

    public async Task<CursorPaginatedResult<ClienteResumoDto>> ExecutarAsync(
        ListarClientesQuery query,
        CancellationToken cancellationToken = default)
    {
        var (items, nextCursor) = await _clienteRepository.ListarPaginadoAsync(
            query.PageSize,
            query.Cursor,
            cancellationToken);

        var dtos = items
            .Select(c => new ClienteResumoDto(
                c.Id,
                c.Nome,
                c.Email,
                c.Documento,
                c.DataCadastroUtc))
            .ToList();

        return new CursorPaginatedResult<ClienteResumoDto>(dtos, nextCursor);
    }
}
