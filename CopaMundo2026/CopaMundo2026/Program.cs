using CopaMundo2026.Data;
using CopaMundo2026.Forms;
using CopaMundo2026.Servicos;

namespace CopaMundo2026;

internal static class Program
{
    /// <summary>
    /// Ponto de entrada principal da aplicação.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // Força modo PerMonitorV2 para corrigir layouts em telas com escala alta (125%/150%)
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // Carrega configuração de appsettings.json
        var config = ConfiguracaoService.Carregar();

        // Escolhe entre implementação real ou mock
        IServicoCopa servico;
        if (config.UsarMock || string.IsNullOrWhiteSpace(config.StringConexao))
        {
            // Modo MOCK: dados em memória, sem MySQL.
            servico = new ServicoCopaMock();
        }
        else
        {
            // Modo REAL: configura conexão com MySQL e usa ServicoCopa.
            ConexaoBanco.Configurar(config.StringConexao);
            servico = new ServicoCopa();
        }

        Application.Run(new FormPrincipal(servico, config.UsarMock));
    }
}