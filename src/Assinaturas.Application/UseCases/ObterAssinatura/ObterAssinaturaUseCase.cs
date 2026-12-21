using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.ObterAssinatura;

public sealed record AssinaturaDetalheDto(
    Guid Id,
    Guid ClienteId,
    string ClienteNome,
    string ClienteEmail,
    Guid PlanoId,
    string PlanoNome,
    decimal PrecoMensal,
    string Status,
    DateTime DataInicioUtc,
    DateTime? DataCancelamentoUtc,
    int Versao);

public sealed class ObterAssinaturaUseCase
{
    private readonly IAssinaturaRepository _assinaturaRepository;
    private readonly IClienteRepository _clienteRepository;
    private readonly IPlanoRepository _planoRepository;

    public ObterAssinaturaUseCase(
        IAssinaturaRepository assinaturaRepository,
        IClienteRepository clienteRepository,
        IPlanoRepository planoRepository)
    {
        _assinaturaRepository = assinaturaRepository;
        _clienteRepository = clienteRepository;
        _planoRepository = planoRepository;
    }

    public async Task<AssinaturaDetalheDto> ExecutarAsync(
        Guid assinaturaId,
        CancellationToken cancellationToken = default)
    {
        var assinatura = await _assinaturaRepository.ObterPorIdAsync(assinaturaId, cancellationToken)
            ?? throw new KeyNotFoundException($"Assinatura '{assinaturaId}' não encontrada.");

        var cliente = await _clienteRepository.ObterPorIdAsync(assinatura.ClienteId, cancellationToken)
            ?? throw new KeyNotFoundException("Cliente da assinatura não encontrado.");

        var plano = await _planoRepository.ObterPorIdAsync(assinatura.PlanoId, cancellationToken)
            ?? throw new KeyNotFoundException("Plano da assinatura não encontrado.");

        return new AssinaturaDetalheDto(
            assinatura.Id,
            assinatura.ClienteId,
            cliente.Nome,
            cliente.Email,
            assinatura.PlanoId,
            plano.Nome,
            plano.PrecoMensal,
            assinatura.Status.ToString(),
            assinatura.DataInicioUtc,
            assinatura.DataCancelamentoUtc,
            assinatura.Versao);
    }
}
