namespace CopaMundo2026.Models;

/// <summary>
/// Representa uma partida do torneio.
/// Espelha a tabela `partidas` do banco MySQL.
/// </summary>
public class Partida
{
    public int Id { get; set; }

    /// <summary>Objeto completo do time da casa (vindo de JOIN).</summary>
    public Time? TimeCasa { get; set; }

    /// <summary>Objeto completo do time visitante (vindo de JOIN).</summary>
    public Time? TimeVisitante { get; set; }

    public int? GolsCasa { get; set; }
    public int? GolsVisitante { get; set; }

    /// <summary>Nome da fase ("GRUPOS", "OITAVAS", "QUARTAS", "SEMI", "FINAL").</summary>
    public string Fase { get; set; } = string.Empty;

    /// <summary>Status: "AGENDADA" ou "FINALIZADA".</summary>
    public string Status { get; set; } = "AGENDADA";

    /// <summary>Texto formatado do placar (ex.: "2 x 1" ou "vs").</summary>
    public string Placar => Status == "FINALIZADA" && GolsCasa.HasValue && GolsVisitante.HasValue
        ? $"{GolsCasa} x {GolsVisitante}"
        : "vs";

    /// <summary>Nome do vencedor (string vazia se empate ou não finalizada).</summary>
    public string Vencedor
    {
        get
        {
            if (Status != "FINALIZADA" || !GolsCasa.HasValue || !GolsVisitante.HasValue)
                return string.Empty;
            if (GolsCasa > GolsVisitante) return TimeCasa?.Nome ?? string.Empty;
            if (GolsVisitante > GolsCasa) return TimeVisitante?.Nome ?? string.Empty;
            return string.Empty;
        }
    }
}
