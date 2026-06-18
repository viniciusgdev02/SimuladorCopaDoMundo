namespace CopaMundo2026.Simulacao;

/// <summary>
/// Sorteia o resultado de uma partida. Classe pura — não acessa banco.
/// </summary>
public class SimuladorPartida
{
    private readonly Random _random;

    public SimuladorPartida()
    {
        _random = new Random();
    }

    /// <summary>
    /// Simula uma partida da fase de grupos.
    /// Gera de 0 a 4 gols para cada lado. Pode empatar.
    /// </summary>
    public (int golsCasa, int golsVisitante) SimularFaseGrupos()
    {
        int golsCasa      = _random.Next(0, 5); // 0 a 4
        int golsVisitante = _random.Next(0, 5);
        return (golsCasa, golsVisitante);
    }

    /// <summary>
    /// Simula uma partida de mata-mata. NUNCA pode empatar.
    /// Em caso de empate na simulação, sorteia um lado e soma +1
    /// (representa prorrogação/pênaltis).
    /// </summary>
    public (int golsCasa, int golsVisitante) SimularMataMata()
    {
        int golsCasa      = _random.Next(0, 4); // 0 a 3
        int golsVisitante = _random.Next(0, 4);

        // Desempate obrigatório
        if (golsCasa == golsVisitante)
        {
            if (_random.Next(0, 2) == 0)
                golsCasa++;
            else
                golsVisitante++;
        }

        return (golsCasa, golsVisitante);
    }
}