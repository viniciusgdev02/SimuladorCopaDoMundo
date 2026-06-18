using CopaMundo2026.Models;

namespace CopaMundo2026.Servicos;

/// <summary>
/// Contrato que a camada de UI consome. A equipe de backend
/// (Vitoria, Thalles, Antonia) implementa esta interface.
///
/// Existem duas implementações no projeto:
/// - <see cref="ServicoCopaMock"/>: dados estáticos em memória, usado enquanto
///   o backend real não está pronto.
/// - <see cref="ServicoCopa"/>: implementação real que acessa o MySQL e
///   dispara a simulação.
///
/// A escolha entre uma e outra é feita via flag "usarMock" no appsettings.json.
/// </summary>
public interface IServicoCopa
{
    /// <summary>
    /// Retorna todos os grupos com seus times, idealmente já ordenados
    /// dentro de cada grupo pelos critérios de classificação:
    /// Pontos DESC → Saldo de gols DESC → Gols pró DESC → Nome ASC.
    /// </summary>
    Task<List<Grupo>> ObterGruposAsync();

    /// <summary>
    /// Retorna todas as partidas. Se <paramref name="fase"/> for informada,
    /// filtra apenas as partidas daquela fase.
    /// Valores válidos: "GRUPOS", "OITAVAS", "QUARTAS", "SEMI", "FINAL".
    /// </summary>
    Task<List<Partida>> ObterPartidasAsync(string? fase = null);

    /// <summary>
    /// Simula todas as partidas pendentes (status = "AGENDADA"),
    /// avança o torneio para as próximas fases e atualiza as estatísticas.
    /// </summary>
    Task SimularTorneioAsync();

    /// <summary>
    /// Apaga resultados e estatísticas, regerando as partidas
    /// da fase de grupos como AGENDADAS.
    /// </summary>
    Task ResetarTorneioAsync();
}
