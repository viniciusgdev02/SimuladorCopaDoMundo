namespace CopaMundo2026.Models;

/// <summary>
/// Representa um grupo da fase de grupos.
/// Espelha a tabela `grupos` do banco MySQL.
/// </summary>
public class Grupo
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;

    /// <summary>
    /// Lista de times pertencentes a este grupo, idealmente já ordenada
    /// pelos critérios de classificação (pontos, saldo, gols pró).
    /// </summary>
    public List<Time> Times { get; set; } = new();
}
