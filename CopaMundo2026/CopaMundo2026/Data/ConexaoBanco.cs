using MySqlConnector;

namespace CopaMundo2026.Data;

public static class ConexaoBanco
{
    private static string? _stringConexao;

    /// <summary>
    /// Define a string de conexão lida do appsettings.json.
    /// Deve ser chamado uma única vez no Program.cs antes de qualquer operação.
    /// </summary>
    public static void Configurar(string stringConexao)
    {
        if (string.IsNullOrWhiteSpace(stringConexao))
            throw new ArgumentException("String de conexão não pode ser vazia.", nameof(stringConexao));
        _stringConexao = stringConexao;
    }

    /// <summary>
    /// Cria uma nova conexão MySQL (ainda fechada — chame OpenAsync antes de usar).
    /// </summary>
    public static MySqlConnection Criar()
    {
        if (string.IsNullOrWhiteSpace(_stringConexao))
            throw new InvalidOperationException(
                "ConexaoBanco.Configurar() precisa ser chamado antes de Criar().");
        return new MySqlConnection(_stringConexao);
    }
}
