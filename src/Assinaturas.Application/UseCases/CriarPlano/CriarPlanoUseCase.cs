using Assinaturas.Application.UseCases.ListarPlanos;
using Assinaturas.Domain.Entities;
using Assinaturas.Domain.Repositories;

namespace Assinaturas.Application.UseCases.CriarPlano;

public sealed record CriarPlanoCommand(
    string Nome,
    decimal PrecoMensal,
    bool Ativo = true);

public sealed class CriarPlanoUseCase
{
    private readonly IPlanoRepository _planoRepository;

    public CriarPlanoUseCase(IPlanoRepository planoRepository)
    {
        _planoRepository = planoRepository;
    }

    public async Task<PlanoResumoDto> ExecutarAsync(
        CriarPlanoCommand command,
        CancellationToken cancellationToken = default)
    {
        if (await _planoRepository.ExisteNomeAsync(command.Nome.Trim(), cancellationToken))
            throw new InvalidOperationException($"Já existe um plano chamado '{command.Nome}'.");

        var plano = new Plano(Guid.NewGuid(), command.Nome, command.PrecoMensal, command.Ativo);
        await _planoRepository.AdicionarAsync(plano, cancellationToken);

        return new PlanoResumoDto(plano.Id, plano.Nome, plano.PrecoMensal, plano.Ativo);
    }
}
