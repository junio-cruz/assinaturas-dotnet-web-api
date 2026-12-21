using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.CriarCliente;

public sealed record CriarClienteCommand(
    string Nome,
    string Email,
    string? Documento = null);

public sealed record CriarClienteResult(
    Guid Id,
    string Nome,
    string Email);

public sealed class CriarClienteUseCase
{
    private readonly IClienteRepository _clienteRepository;

    public CriarClienteUseCase(IClienteRepository clienteRepository)
    {
        _clienteRepository = clienteRepository;
    }

    public async Task<CriarClienteResult> ExecutarAsync(
        CriarClienteCommand command,
        CancellationToken cancellationToken = default)
    {
        var cliente = new Cliente(
            Guid.NewGuid(),
            command.Nome,
            command.Email,
            command.Documento,
            DateTime.UtcNow);

        await _clienteRepository.AdicionarAsync(cliente, cancellationToken);

        return new CriarClienteResult(cliente.Id, cliente.Nome, cliente.Email);
    }
}
