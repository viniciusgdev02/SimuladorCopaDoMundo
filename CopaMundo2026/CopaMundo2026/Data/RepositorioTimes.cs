using CopaMundo2026.Models;
using MySqlConnector;

namespace CopaMundo2026.Data;

public class RepositorioTimes
{
    /// <summary>
    /// Lista todos os times com o nome do grupo, já ordenados por classificação.
    /// </summary>
    public async Task<List<Time>> ListarTodosAsync()
    {
        var times = new List<Time>();

        using var conexao = ConexaoBanco.Criar();
        await conexao.OpenAsync();

        const string sql = @"
            SELECT t.id, t.nome, t.grupo_id, g.nome AS grupo_nome,
                   t.pontos, t.vitorias, t.empates, t.derrotas,
                   t.gols_pro, t.gols_contra
            FROM times t
            INNER JOIN grupos g ON g.id = t.grupo_id
            ORDER BY g.nome ASC,
                     t.pontos DESC,
                     (t.gols_pro - t.gols_contra) DESC,
                     t.gols_pro DESC,
                     t.nome ASC;";

        using var comando = new MySqlCommand(sql, conexao);
        using var leitor = await comando.ExecuteReaderAsync();

        while (await leitor.ReadAsync())
        {
            times.Add(new Time
            {
                Id          = leitor.GetInt32("id"),
                Nome        = leitor.GetString("nome"),
                GrupoId     = leitor.GetInt32("grupo_id"),
                GrupoNome   = leitor.GetString("grupo_nome"),
                Pontos      = leitor.GetInt32("pontos"),
                Vitorias    = leitor.GetInt32("vitorias"),
                Empates     = leitor.GetInt32("empates"),
                Derrotas    = leitor.GetInt32("derrotas"),
                GolsPro     = leitor.GetInt32("gols_pro"),
                GolsContra  = leitor.GetInt32("gols_contra")
            });
        }
        return times;
    }

    /// <summary>
    /// Soma estatísticas de uma partida nos totais existentes do time.
    /// </summary>
    public async Task AtualizarEstatisticasAsync(
        int timeId,
        int pontos, int vitorias, int empates, int derrotas,
        int golsPro, int golsContra)
    {
        using var conexao = ConexaoBanco.Criar();
        await conexao.OpenAsync();

        const string sql = @"
            UPDATE times SET
                pontos      = pontos      + @pontos,
                vitorias    = vitorias    + @vitorias,
                empates     = empates     + @empates,
                derrotas    = derrotas    + @derrotas,
                gols_pro    = gols_pro    + @golsPro,
                gols_contra = gols_contra + @golsContra
            WHERE id = @id;";

        using var comando = new MySqlCommand(sql, conexao);
        comando.Parameters.AddWithValue("@pontos",     pontos);
        comando.Parameters.AddWithValue("@vitorias",   vitorias);
        comando.Parameters.AddWithValue("@empates",    empates);
        comando.Parameters.AddWithValue("@derrotas",   derrotas);
        comando.Parameters.AddWithValue("@golsPro",    golsPro);
        comando.Parameters.AddWithValue("@golsContra", golsContra);
        comando.Parameters.AddWithValue("@id",         timeId);

        await comando.ExecuteNonQueryAsync();
    }

    /// <summary>
    /// Zera estatísticas de todos os times (usado no reset).
    /// </summary>
    public async Task ZerarEstatisticasAsync()
    {
        using var conexao = ConexaoBanco.Criar();
        await conexao.OpenAsync();

        const string sql = @"
            UPDATE times SET
                pontos = 0, vitorias = 0, empates = 0, derrotas = 0,
                gols_pro = 0, gols_contra = 0;";

        using var comando = new MySqlCommand(sql, conexao);
        await comando.ExecuteNonQueryAsync();
    }
}