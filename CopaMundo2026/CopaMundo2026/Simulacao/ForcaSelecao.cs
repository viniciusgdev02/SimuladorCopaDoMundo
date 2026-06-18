namespace CopaMundo2026.Simulacao;

public static class ForcaSelecao
{
    private static readonly Dictionary<string, int> _forcas = new()
    {
        // Tier S (90-95)
        { "Brasil",        94 }, { "Argentina",     94 },
        { "França",        92 }, { "Espanha",       91 },
        { "Inglaterra",    90 }, { "Alemanha",      90 },
        // Tier A (82-89)
        { "Portugal",      88 }, { "Países Baixos", 87 },
        { "Itália",        86 }, { "Bélgica",       85 },
        { "Croácia",       84 }, { "Uruguai",       83 },
        // Tier B (74-81)
        { "México",        80 }, { "Marrocos",      79 },
        { "Japão",         78 }, { "Suíça",         77 },
        { "Dinamarca",     77 }, { "Colômbia",      76 },
        { "Senegal",       75 }, { "EUA",           75 },
        { "Coreia do Sul", 74 }, { "Sérvia",        74 },
        // Tier C (66-73)
        { "Polônia",       72 }, { "Áustria",       71 },
        { "Turquia",       70 }, { "Noruega",       70 },
        { "Equador",       69 }, { "Chile",         68 },
        { "Peru",          67 }, { "Egito",         67 },
        { "Nigéria",       67 }, { "Austrália",     66 },
        // Tier D (58-65)
        { "Canadá",        65 }, { "Irã",           65 },
        { "Arábia Saudita",63 }, { "Argélia",       63 },
        { "Costa do Marfim",62 }, { "Camarões",     61 },
        { "Tunísia",       60 }, { "Gana",          60 },
        { "Paraguai",      59 }, { "Venezuela",     58 },
        // Tier E (50-57)
        { "Catar",         56 }, { "Escócia",       55 },
        { "Nova Zelândia", 53 }, { "Costa Rica",    52 },
        { "Panamá",        51 }, { "Jamaica",       50 },
    };

    public static int Obter(string nomeTime) =>
        _forcas.TryGetValue(nomeTime, out var f) ? f : 65;
}