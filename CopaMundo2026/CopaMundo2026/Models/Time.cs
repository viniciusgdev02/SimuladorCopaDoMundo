namespace CopaMundo2026.Models;

/// <summary>
/// Representa uma seleção (time) participante do torneio.
/// Espelha a tabela `times` do banco MySQL.
/// </summary>
public class Time
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public int GrupoId { get; set; }

    /// <summary>Nome do grupo (preenchido via JOIN com `grupos`).</summary>
    public string GrupoNome { get; set; } = string.Empty;

    public int Pontos { get; set; }
    public int Vitorias { get; set; }
    public int Empates { get; set; }
    public int Derrotas { get; set; }
    public int GolsPro { get; set; }
    public int GolsContra { get; set; }

    /// <summary>Total de jogos disputados (derivado).</summary>
    public int Jogos => Vitorias + Empates + Derrotas;

    /// <summary>Saldo de gols (derivado).</summary>
    public int SaldoGols => GolsPro - GolsContra;
}
