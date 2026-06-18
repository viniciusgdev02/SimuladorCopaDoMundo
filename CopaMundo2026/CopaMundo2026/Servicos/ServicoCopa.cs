using CopaMundo2026.Data;
using CopaMundo2026.Models;
using CopaMundo2026.Simulacao;

namespace CopaMundo2026.Servicos;

public class ServicoCopa : IServicoCopa
{
    private readonly RepositorioTimes      _repoTimes;
    private readonly RepositorioPartidas   _repoPartidas;
    private readonly RepositorioGrupos     _repoGrupos;
    private readonly SimuladorPartida      _simulador;
    private readonly GeradorEliminatorias  _geradorEliminatorias;

    public ServicoCopa()
    {
        _repoTimes            = new RepositorioTimes();
        _repoPartidas         = new RepositorioPartidas();
        _repoGrupos           = new RepositorioGrupos();
        _simulador            = new SimuladorPartida();
        _geradorEliminatorias = new GeradorEliminatorias();
    }

    public async Task<List<Grupo>> ObterGruposAsync()
    {
        var todosOsTimes = await _repoTimes.ListarTodosAsync();

        var grupos = todosOsTimes
            .GroupBy(t => new { t.GrupoId, t.GrupoNome })
            .Select(g => new Grupo
            {
                Id    = g.Key.GrupoId,
                Nome  = g.Key.GrupoNome,
                Times = g.ToList()
            })
            .OrderBy(g => g.Nome)
            .ToList();

        return grupos;
    }

    public async Task<List<Partida>> ObterPartidasAsync(string? fase = null)
    {
        return await _repoPartidas.ListarTodasAsync(fase);
    }

    public async Task SimularTorneioAsync()
    {
        // 1. Simular fase de grupos
        var partidasGrupos = await _repoPartidas.ListarTodasAsync("GRUPOS");
        foreach (var partida in partidasGrupos.Where(p => p.Status == "AGENDADA"))
        {
            var (golsCasa, golsVisitante) = _simulador.SimularFaseGrupos();

            await _repoPartidas.FinalizarAsync(partida.Id, golsCasa, golsVisitante);

            await AtualizarEstatisticasAposPartidaAsync(
                partida.TimeCasa!.Id, partida.TimeVisitante!.Id,
                golsCasa, golsVisitante);
        }

        // 2. Gerar e simular eliminatórias se ainda não existem
        var todasPartidas = await _repoPartidas.ListarTodasAsync();
        if (!todasPartidas.Any(p => p.Fase == "OITAVAS"))
        {
            await GerarESimularEliminatoriasAsync();
        }
    }

    public async Task ResetarTorneioAsync()
    {
        await _repoPartidas.ApagarTodasAsync();
        await _repoTimes.ZerarEstatisticasAsync();
        await GerarPartidasFaseDeGruposAsync();
    }

    // =====================================================================
    // MÉTODOS PRIVADOS AUXILIARES
    // =====================================================================

    private async Task GerarPartidasFaseDeGruposAsync()
    {
        var grupos = await ObterGruposAsync();
        var faseGruposId = await _repoPartidas.ObterIdFaseAsync("GRUPOS");

        foreach (var grupo in grupos)
        {
            for (int i = 0; i < grupo.Times.Count; i++)
            {
                for (int j = i + 1; j < grupo.Times.Count; j++)
                {
                    await _repoPartidas.InserirAgendadaAsync(
                        grupo.Times[i].Id,
                        grupo.Times[j].Id,
                        faseGruposId);
                }
            }
        }
    }

    private async Task AtualizarEstatisticasAposPartidaAsync(
        int timeCasaId, int timeVisitanteId,
        int golsCasa, int golsVisitante)
    {
        if (golsCasa > golsVisitante)
        {
            await _repoTimes.AtualizarEstatisticasAsync(timeCasaId,
                pontos: 3, vitorias: 1, empates: 0, derrotas: 0,
                golsPro: golsCasa, golsContra: golsVisitante);

            await _repoTimes.AtualizarEstatisticasAsync(timeVisitanteId,
                pontos: 0, vitorias: 0, empates: 0, derrotas: 1,
                golsPro: golsVisitante, golsContra: golsCasa);
        }
        else if (golsVisitante > golsCasa)
        {
            await _repoTimes.AtualizarEstatisticasAsync(timeCasaId,
                pontos: 0, vitorias: 0, empates: 0, derrotas: 1,
                golsPro: golsCasa, golsContra: golsVisitante);

            await _repoTimes.AtualizarEstatisticasAsync(timeVisitanteId,
                pontos: 3, vitorias: 1, empates: 0, derrotas: 0,
                golsPro: golsVisitante, golsContra: golsCasa);
        }
        else
        {
            await _repoTimes.AtualizarEstatisticasAsync(timeCasaId,
                pontos: 1, vitorias: 0, empates: 1, derrotas: 0,
                golsPro: golsCasa, golsContra: golsVisitante);

            await _repoTimes.AtualizarEstatisticasAsync(timeVisitanteId,
                pontos: 1, vitorias: 0, empates: 1, derrotas: 0,
                golsPro: golsVisitante, golsContra: golsCasa);
        }
    }

    private async Task GerarESimularEliminatoriasAsync()
    {
        var grupos = await ObterGruposAsync();
        var classificados = _geradorEliminatorias.ObterClassificadosParaOitavas(grupos);

        var vencedores = await SimularFaseAsync(classificados, "OITAVAS");
        vencedores     = await SimularFaseAsync(vencedores,    "QUARTAS");
        vencedores     = await SimularFaseAsync(vencedores,    "SEMI");
        await SimularFaseAsync(vencedores, "FINAL");
    }

    private async Task<List<Time>> SimularFaseAsync(List<Time> participantes, string nomeFase)
    {
        var faseId = await _repoPartidas.ObterIdFaseAsync(nomeFase);
        var pares = _geradorEliminatorias.GerarPares(participantes);
        var vencedores = new List<Time>();

        foreach (var (casa, visitante) in pares)
        {
            int partidaId = await _repoPartidas.InserirAgendadaAsync(
                casa.Id, visitante.Id, faseId);

            var (golsCasa, golsVisitante) = _simulador.SimularMataMata();

            await _repoPartidas.FinalizarAsync(partidaId, golsCasa, golsVisitante);

            vencedores.Add(golsCasa > golsVisitante ? casa : visitante);
        }

        return vencedores;
    }
}