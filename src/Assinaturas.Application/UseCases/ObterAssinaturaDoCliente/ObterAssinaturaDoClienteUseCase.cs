using Assinaturas.Application.UseCases.ObterAssinatura;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.ObterAssinaturaDoCliente;

/// <summary>
/// Retorna a assinatura "atual" do cliente autenticado:
/// a ativa mais recente; se não houver ativa, a mais recente de qualquer status.
/// Retorna null quando o cliente nunca assinou nada.
/// </summary>
public sealed class ObterAssinaturaDoClienteUseCase
{
    private readonly IAssinaturaRepository _assinaturaRepository;
    private readonly ObterAssinaturaUseCase _obterAssinatura;

    public ObterAssinaturaDoClienteUseCase(
        IAssinaturaRepository assinaturaRepository,
        ObterAssinaturaUseCase obterAssinatura)
    {
        _assinaturaRepository = assinaturaRepository;
        _obterAssinatura = obterAssinatura;
    }

    public async Task<AssinaturaDetalheDto?> ExecutarAsync(
        Guid clienteId,
        CancellationToken cancellationToken = default)
    {
        var (items, _) = await _assinaturaRepository.ListarPaginadoAsync(
            pageSize: 20,
            cursor: null,
            clienteId: clienteId,
            cancellationToken: cancellationToken);

        var atual = items
            .OrderByDescending(a => a.Status == StatusAssinatura.Ativa)
            .ThenByDescending(a => a.DataInicioUtc)
            .FirstOrDefault();

        return atual is null
            ? null
            : await _obterAssinatura.ExecutarAsync(atual.Id, cancellationToken);
    }
}
