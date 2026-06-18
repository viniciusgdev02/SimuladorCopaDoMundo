using System.Text.Json;

namespace CopaMundo2026.Servicos;

/// <summary>
/// Lê o arquivo appsettings.json e devolve as configurações da aplicação.
/// Mantém credenciais fora do código-fonte (boa prática exigida pelo SENAI).
/// </summary>
public static class ConfiguracaoService
{
    private const string NomeArquivo = "appsettings.json";

    public class Configuracao
    {
        public string StringConexao { get; set; } = string.Empty;
        public bool   UsarMock      { get; set; } = true;
    }

    /// <summary>
    /// Carrega as configurações do arquivo. Em caso de erro, devolve
    /// configuração padrão com UsarMock = true (modo seguro).
    /// </summary>
    public static Configuracao Carregar()
    {
        var resultado = new Configuracao { UsarMock = true };

        try
        {
            var caminho = Path.Combine(AppContext.BaseDirectory, NomeArquivo);
            if (!File.Exists(caminho))
                return resultado;

            var json = File.ReadAllText(caminho);
            using var doc = JsonDocument.Parse(json);

            if (doc.RootElement.TryGetProperty("stringConexao", out var elemConexao))
            {
                resultado.StringConexao = elemConexao.GetString() ?? string.Empty;
            }

            if (doc.RootElement.TryGetProperty("usarMock", out var elemMock))
            {
                resultado.UsarMock = elemMock.ValueKind == JsonValueKind.True;
            }
        }
        catch
        {
            // Falha silenciosa — devolve config padrão (modo mock).
        }

        return resultado;
    }
}
