using CopaMundo2026.Models;
using MySqlConnector;

namespace CopaMundo2026.Data;

public class RepositorioGrupos
{
    public async Task<List<Grupo>> ListarTodosAsync()
    {
        var grupos = new List<Grupo>();

        using var conexao = ConexaoBanco.Criar();
        await conexao.OpenAsync();

        const string sql = "SELECT id, nome FROM grupos ORDER BY nome;";

        using var comando = new MySqlCommand(sql, conexao);
        using var leitor = await comando.ExecuteReaderAsync();

        while (await leitor.ReadAsync())
        {
            grupos.Add(new Grupo
            {
                Id = leitor.GetInt32("id"),
                Nome = leitor.GetString("nome")
            });
        }

        return grupos;
    }
}