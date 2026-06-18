using CopaMundo2026.Models;

namespace CopaMundo2026.Servicos;

/// <summary>
/// Implementação MOCK do <see cref="IServicoCopa"/> com dados em memória.
/// Usada para testar a UI enquanto a implementação real (com MySQL) não está pronta.
///
/// Para ativar, defina "usarMock": true no appsettings.json.
/// </summary>
public class ServicoCopaMock : IServicoCopa
{
    private readonly List<Grupo> _grupos;
    private readonly List<Partida> _partidas;
    private readonly Random _random = new(42); // seed fixa para resultados reproduzíveis

    private static readonly string[][] _nomesPorGrupo =
    {
        new[] { "México",   "Argentina",      "Coreia do Sul",   "Egito" },
        new[] { "Canadá",   "Bélgica",        "Japão",           "Marrocos" },
        new[] { "França",   "Brasil",         "Austrália",       "Senegal" },
        new[] { "EUA",      "Inglaterra",     "Equador",         "Tunísia" },
        new[] { "Espanha",  "Portugal",       "Uruguai",         "Costa Rica" },
        new[] { "Alemanha", "Países Baixos",  "Sérvia",          "Gana" },
        new[] { "Itália",   "Croácia",        "Polônia",         "Irã" },
        new[] { "Suíça",    "Dinamarca",      "Colômbia",        "Catar" },
        new[] { "Chile",    "Peru",           "Nigéria",         "Arábia Saudita" },
        new[] { "Paraguai", "Venezuela",      "Argélia",         "Nova Zelândia" },
        new[] { "Áustria",  "Escócia",        "Camarões",        "Panamá" },
        new[] { "Turquia",  "Noruega",        "Costa do Marfim", "Jamaica" },
    };

    public ServicoCopaMock()
    {
        _grupos = new List<Grupo>();
        _partidas = new List<Partida>();
        InicializarDados();
    }

    public Task<List<Grupo>> ObterGruposAsync()
    {
        // Devolve cópia ordenada pelos critérios de classificação
        var resultado = new List<Grupo>();
        foreach (var grupo in _grupos)
        {
            var copia = new Grupo
            {
                Id = grupo.Id,
                Nome = grupo.Nome,
                Times = grupo.Times
                    .OrderByDescending(t => t.Pontos)
                    .ThenByDescending(t => t.SaldoGols)
                    .ThenByDescending(t => t.GolsPro)
                    .ThenBy(t => t.Nome)
                    .ToList()
            };
            resultado.Add(copia);
        }
        return Task.FromResult(resultado);
    }

    public Task<List<Partida>> ObterPartidasAsync(string? fase = null)
    {
        var resultado = string.IsNullOrWhiteSpace(fase)
            ? _partidas.ToList()
            : _partidas.Where(p => string.Equals(p.Fase, fase, StringComparison.OrdinalIgnoreCase)).ToList();
        return Task.FromResult(resultado);
    }

    public Task SimularTorneioAsync()
    {
        // Zera estatísticas
        foreach (var time in _grupos.SelectMany(g => g.Times))
        {
            time.Pontos = time.Vitorias = time.Empates = time.Derrotas = 0;
            time.GolsPro = time.GolsContra = 0;
        }

        // Simula fase de grupos
        foreach (var partida in _partidas.Where(p => p.Fase == "GRUPOS"))
        {
            SimularPartidaMock(partida);
        }

        // Gera e simula eliminatórias (versão simplificada)
        GerarEliminatoriasMock();

        return Task.CompletedTask;
    }

    public Task ResetarTorneioAsync()
    {
        _partidas.Clear();
        foreach (var time in _grupos.SelectMany(g => g.Times))
        {
            time.Pontos = time.Vitorias = time.Empates = time.Derrotas = 0;
            time.GolsPro = time.GolsContra = 0;
        }
        GerarPartidasGruposMock();
        return Task.CompletedTask;
    }

    // -----------------------------------------------------------------
    // Métodos privados de inicialização e simulação
    // -----------------------------------------------------------------

    private void InicializarDados()
    {
        string[] nomesGrupos = { "A", "B", "C", "D", "E", "F", "G", "H", "I", "J", "K", "L" };
        int idTime = 1;

        for (int i = 0; i < nomesGrupos.Length; i++)
        {
            var grupo = new Grupo { Id = i + 1, Nome = nomesGrupos[i] };
            foreach (var nomeTime in _nomesPorGrupo[i])
            {
                grupo.Times.Add(new Time
                {
                    Id = idTime++,
                    Nome = nomeTime,
                    GrupoId = grupo.Id,
                    GrupoNome = grupo.Nome
                });
            }
            _grupos.Add(grupo);
        }

        GerarPartidasGruposMock();
    }

    private void GerarPartidasGruposMock()
    {
        int idPartida = 1;
        foreach (var grupo in _grupos)
        {
            for (int i = 0; i < grupo.Times.Count; i++)
            {
                for (int j = i + 1; j < grupo.Times.Count; j++)
                {
                    _partidas.Add(new Partida
                    {
                        Id = idPartida++,
                        TimeCasa = grupo.Times[i],
                        TimeVisitante = grupo.Times[j],
                        Fase = "GRUPOS",
                        Status = "AGENDADA"
                    });
                }
            }
        }
    }

    private void SimularPartidaMock(Partida partida)
    {
        if (partida.TimeCasa == null || partida.TimeVisitante == null) return;

        int golsCasa = _random.Next(0, 5);
        int golsVisitante = _random.Next(0, 5);
        partida.GolsCasa = golsCasa;
        partida.GolsVisitante = golsVisitante;
        partida.Status = "FINALIZADA";

        partida.TimeCasa.GolsPro += golsCasa;
        partida.TimeCasa.GolsContra += golsVisitante;
        partida.TimeVisitante.GolsPro += golsVisitante;
        partida.TimeVisitante.GolsContra += golsCasa;

        if (golsCasa > golsVisitante)
        {
            partida.TimeCasa.Pontos += 3;
            partida.TimeCasa.Vitorias += 1;
            partida.TimeVisitante.Derrotas += 1;
        }
        else if (golsVisitante > golsCasa)
        {
            partida.TimeVisitante.Pontos += 3;
            partida.TimeVisitante.Vitorias += 1;
            partida.TimeCasa.Derrotas += 1;
        }
        else
        {
            partida.TimeCasa.Pontos += 1;
            partida.TimeVisitante.Pontos += 1;
            partida.TimeCasa.Empates += 1;
            partida.TimeVisitante.Empates += 1;
        }
    }

    private void GerarEliminatoriasMock()
    {
        // Pega os 2 primeiros de cada grupo (24 classificados)
        var classificados = new List<Time>();
        foreach (var grupo in _grupos)
        {
            var ordenados = grupo.Times
                .OrderByDescending(t => t.Pontos)
                .ThenByDescending(t => t.SaldoGols)
                .ThenByDescending(t => t.GolsPro)
                .ToList();
            classificados.Add(ordenados[0]);
            classificados.Add(ordenados[1]);
        }

        // Pega 8 melhores 3º colocados para completar 32
        var terceiros = _grupos
            .Select(g => g.Times.OrderByDescending(t => t.Pontos)
                                .ThenByDescending(t => t.SaldoGols)
                                .ThenByDescending(t => t.GolsPro)
                                .Skip(2).First())
            .OrderByDescending(t => t.Pontos)
            .ThenByDescending(t => t.SaldoGols)
            .Take(8);
        classificados.AddRange(terceiros);

        int idPartida = _partidas.Max(p => p.Id) + 1;

        // Oitavas (16 partidas) - chaveamento simplificado
        var oitavas = new List<Partida>();
        for (int i = 0; i < 16; i++)
        {
            var p = new Partida
            {
                Id = idPartida++,
                TimeCasa = classificados[i * 2],
                TimeVisitante = classificados[i * 2 + 1],
                Fase = "OITAVAS",
                Status = "AGENDADA"
            };
            SimularPartidaMataMataMock(p);
            oitavas.Add(p);
        }
        _partidas.AddRange(oitavas);

        // Quartas (8)
        var quartas = SimularProximaFaseMock(oitavas, "QUARTAS", ref idPartida);
        _partidas.AddRange(quartas);

        // Semi (4)
        var semis = SimularProximaFaseMock(quartas, "SEMI", ref idPartida);
        _partidas.AddRange(semis);

        // Final (1) — pega só 1 jogo (não disputa terceiro lugar)
        var finais = SimularProximaFaseMock(semis, "FINAL", ref idPartida);
        _partidas.AddRange(finais.Take(1));
    }

    private List<Partida> SimularProximaFaseMock(List<Partida> faseAnterior, string nomeFase, ref int idPartida)
    {
        var vencedores = faseAnterior
            .Select(p => p.Vencedor == p.TimeCasa?.Nome ? p.TimeCasa : p.TimeVisitante)
            .Where(t => t != null)
            .ToList();

        var proximaFase = new List<Partida>();
        for (int i = 0; i + 1 < vencedores.Count; i += 2)
        {
            var p = new Partida
            {
                Id = idPartida++,
                TimeCasa = vencedores[i],
                TimeVisitante = vencedores[i + 1],
                Fase = nomeFase,
                Status = "AGENDADA"
            };
            SimularPartidaMataMataMock(p);
            proximaFase.Add(p);
        }
        return proximaFase;
    }

    private void SimularPartidaMataMataMock(Partida partida)
    {
        int golsCasa = _random.Next(0, 4);
        int golsVisitante = _random.Next(0, 4);

        // Desempata para garantir um vencedor (mata-mata não pode empatar)
        if (golsCasa == golsVisitante)
        {
            if (_random.Next(0, 2) == 0) golsCasa++;
            else golsVisitante++;
        }

        partida.GolsCasa = golsCasa;
        partida.GolsVisitante = golsVisitante;
        partida.Status = "FINALIZADA";
    }
}
