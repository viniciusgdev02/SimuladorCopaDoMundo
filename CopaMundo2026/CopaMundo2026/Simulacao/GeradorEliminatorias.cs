using CopaMundo2026.Models;

namespace CopaMundo2026.Simulacao;

/// <summary>
/// Gera o chaveamento da fase eliminatória.
/// Classe pura — não acessa banco.
/// </summary>
public class GeradorEliminatorias
{
    /// <summary>
    /// Recebe todos os grupos e devolve os 32 classificados para as oitavas:
    /// 1º e 2º de cada grupo (24) + 8 melhores terceiros.
    /// </summary>
    public List<Time> ObterClassificadosParaOitavas(List<Grupo> grupos)
    {
        var classificados = new List<Time>();

        // Pega 1º e 2º de cada grupo (24 times)
        foreach (var grupo in grupos)
        {
            var ordenados = grupo.Times
                .OrderByDescending(t => t.Pontos)
                .ThenByDescending(t => t.SaldoGols)
                .ThenByDescending(t => t.GolsPro)
                .ThenBy(t => t.Nome)
                .ToList();

            classificados.Add(ordenados[0]); // 1º
            classificados.Add(ordenados[1]); // 2º
        }

        // Pega os 8 melhores 3º colocados (de 12 grupos)
        var melhoresTerceiros = grupos
            .Select(g => g.Times
                .OrderByDescending(t => t.Pontos)
                .ThenByDescending(t => t.SaldoGols)
                .ThenByDescending(t => t.GolsPro)
                .ThenBy(t => t.Nome)
                .Skip(2)
                .First())
            .OrderByDescending(t => t.Pontos)
            .ThenByDescending(t => t.SaldoGols)
            .ThenByDescending(t => t.GolsPro)
            .Take(8);

        classificados.AddRange(melhoresTerceiros);

        return classificados;
    }

    /// <summary>
    /// Recebe uma lista de times e devolve pares para enfrentamento.
    /// Exemplo: [A, B, C, D] → [(A,B), (C,D)]
    /// </summary>
    public List<(Time casa, Time visitante)> GerarPares(List<Time> times)
    {
        var pares = new List<(Time, Time)>();

        for (int i = 0; i + 1 < times.Count; i += 2)
        {
            pares.Add((times[i], times[i + 1]));
        }

        return pares;
    }
}