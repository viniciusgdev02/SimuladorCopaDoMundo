using CopaMundo2026.Models;
using MySqlConnector;

namespace CopaMundo2026.Data;

public class RepositorioPartidas
{
    /// <summary>
    /// Helper: lê uma coluna que pode ser NULL.
    /// IsDBNull do MySqlConnector só aceita índice (int), não nome (string).
    /// Por isso convertemos o nome em índice via GetOrdinal.
    /// </summary>
    private static int? LerInteiroOuNulo(MySqlDataReader leitor, string nomeColuna)
    {
        int indice = leitor.GetOrdinal(nomeColuna);
        return leitor.IsDBNull(indice) ? null : leitor.GetInt32(indice);
    }

    /// <summary>
    /// Lista todas as partidas. Filtra por fase se nomeFase for informado.
    /// </summary>
    public async Task<List<Partida>> ListarTodasAsync(string? nomeFase = null)
    {
        var partidas = new List<Partida>();

        using var conexao = ConexaoBanco.Criar();
        await conexao.OpenAsync();

        var sql = @"
            SELECT
                p.id,
                p.gols_casa,
                p.gols_visitante,
                p.status,
                f.nome AS fase_nome,
                tc.id AS casa_id, tc.nome AS casa_nome, tc.grupo_id AS casa_grupo_id,
                tv.id AS vis_id,  tv.nome AS vis_nome,  tv.grupo_id AS vis_grupo_id
            FROM partidas p
            INNER JOIN times tc ON tc.id = p.time_casa_id
            INNER JOIN times tv ON tv.id = p.time_visitante_id
            INNER JOIN fases f  ON f.id  = p.fase_id";

        if (!string.IsNullOrWhiteSpace(nomeFase))
            sql += " WHERE f.nome = @fase";

        sql += " ORDER BY f.id, p.id;";

        using var comando = new MySqlCommand(sql, conexao);
        if (!string.IsNullOrWhiteSpace(nomeFase))
            comando.Parameters.AddWithValue("@fase", nomeFase);

        using var leitor = await comando.ExecuteReaderAsync();
        while (await leitor.ReadAsync())
        {
            partidas.Add(new Partida
            {
                Id            = leitor.GetInt32("id"),
                GolsCasa      = LerInteiroOuNulo(leitor, "gols_casa"),
                GolsVisitante = LerInteiroOuNulo(leitor, "gols_visitante"),
                Status        = leitor.GetString("status"),
                Fase          = leitor.GetString("fase_nome"),
                TimeCasa = new Time
                {
                    Id      = leitor.GetInt32("casa_id"),
                    Nome    = leitor.GetString("casa_nome"),
                    GrupoId = leitor.GetInt32("casa_grupo_id")
                },
                TimeVisitante = new Time
                {
                    Id      = leitor.GetInt32("vis_id"),
                    Nome    = leitor.GetString("vis_nome"),
                    GrupoId = leitor.GetInt32("vis_grupo_id")
                }
            });
        }
        return partidas;
    }

    /// <summary>
    /// Insere uma partida AGENDADA e devolve o ID gerado.
    /// </summary>
    public async Task<int> InserirAgendadaAsync(int timeCasaId, int timeVisitanteId, int faseId)
    {
        using var conexao = ConexaoBanco.Criar();
        await conexao.OpenAsync();

        const string sql = @"
            INSERT INTO partidas (time_casa_id, time_visitante_id, fase_id, status)
            VALUES (@casa, @vis, @fase, 'AGENDADA');
            SELECT LAST_INSERT_ID();";

        using var comando = new MySqlCommand(sql, conexao);
        comando.Parameters.AddWithValue("@casa", timeCasaId);
        comando.Parameters.AddWithValue("@vis",  timeVisitanteId);
        comando.Parameters.AddWithValue("@fase", faseId);

        var idGerado = Convert.ToInt32(await comando.ExecuteScalarAsync());
        return idGerado;
    }

    /// <summary>
    /// Marca uma partida como FINALIZADA com o placar.
    /// </summary>
    public async Task FinalizarAsync(int partidaId, int golsCasa, int golsVisitante)
    {
        using var conexao = ConexaoBanco.Criar();
        await conexao.OpenAsync();

        const string sql = @"
            UPDATE partidas SET
                gols_casa = @golsCasa,
                gols_visitante = @golsVisitante,
                status = 'FINALIZADA'
            WHERE id = @id;";

        using var comando = new MySqlCommand(sql, conexao);
        comando.Parameters.AddWithValue("@golsCasa",      golsCasa);
        comando.Parameters.AddWithValue("@golsVisitante", golsVisitante);
        comando.Parameters.AddWithValue("@id",            partidaId);

        await comando.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Apaga todas as partidas (usado no reset do torneio).
    /// </summary>
    public async Task ApagarTodasAsync()
    {
        using var conexao = ConexaoBanco.Criar();
        await conexao.OpenAsync();

        const string sql = "DELETE FROM partidas;";

        using var comando = new MySqlCommand(sql, conexao);
        await comando.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Obtém o ID de uma fase pelo nome.
    /// </summary>
    public async Task<int> ObterIdFaseAsync(string nomeFase)
    {
        using var conexao = ConexaoBanco.Criar();
        await conexao.OpenAsync();

        const string sql = "SELECT id FROM fases WHERE nome = @nome LIMIT 1;";
        using var comando = new MySqlCommand(sql, conexao);
        comando.Parameters.AddWithValue("@nome", nomeFase);

        var resultado = await comando.ExecuteScalarAsync();
        if (resultado == null)
            throw new InvalidOperationException($"Fase '{nomeFase}' não encontrada.");
        return Convert.ToInt32(resultado);
    }
}