using CopaMundo2026.Models;
using CopaMundo2026.Servicos;

namespace CopaMundo2026.Forms;

/// <summary>
/// Janela principal do simulador. Contém quatro abas:
/// Grupos, Partidas, Chaveamento e Sobre.
///
/// Não conhece nada sobre MySQL — conversa apenas com a interface
/// <see cref="IServicoCopa"/>, que pode ser o mock ou a implementação real.
/// </summary>
public partial class FormPrincipal : Form
{
    // ===== Cores do tema =====
    private readonly Color _corPrimaria      = Color.FromArgb(0, 87, 184);
    private readonly Color _corDestaque      = Color.FromArgb(252, 209, 22);
    private readonly Color _corErro          = Color.FromArgb(220, 53, 69);
    private readonly Color _corClassificado  = Color.FromArgb(212, 237, 218);
    private readonly Color _corFundoLeve     = Color.FromArgb(245, 247, 250);
    private readonly Color _corTextoEscuro   = Color.FromArgb(33, 37, 41);

    // ===== Serviço (injetado via construtor) =====
    private readonly IServicoCopa _servico;
    private readonly bool _modoMock;

    // ===== Controles =====
    private Button _btnSimular = null!;
    private Button _btnAtualizar = null!;
    private Button _btnResetar = null!;
    private TabControl _tabControl = null!;

    private FlowLayoutPanel _panelGrupos = null!;
    private DataGridView _gridPartidas = null!;
    private ComboBox _filtroFase = null!;
    private Panel _panelChaveamento = null!;

    private Label _lblStatus = null!;
    private Label _lblModo = null!;
    private ProgressBar _progressBar = null!;

    // ===== Cache de dados =====
    private List<Grupo> _grupos = new();
    private List<Partida> _partidas = new();

    /// <summary>
    /// Construtor — recebe a implementação de <see cref="IServicoCopa"/> via injeção.
    /// </summary>
    public FormPrincipal(IServicoCopa servico, bool modoMock)
    {
        _servico  = servico ?? throw new ArgumentNullException(nameof(servico));
        _modoMock = modoMock;

        InitializeComponent();
        ConfigurarFormulario();
        ConstruirInterface();

        _lblModo.Text = _modoMock
            ? "Modo: MOCK (sem MySQL)"
            : "Modo: MySQL";

        Shown += async (s, e) => await CarregarTudoAsync();
    }

    // =====================================================================
    // CONSTRUÇÃO DA INTERFACE
    // =====================================================================

    private void ConfigurarFormulario()
    {
        Text = "Copa do Mundo 2026 — Simulador";
        Size = new Size(1400, 900);
        MinimumSize = new Size(1200, 700);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9F);
        // None evita que o WinForms reescale controles em telas com DPI alto,
        // que era o que estava cortando o TabControl no topo.
        AutoScaleMode = AutoScaleMode.None;
        WindowState = FormWindowState.Maximized;
    }

    private void ConstruirInterface()
    {
        // ORDEM IMPORTANTE em WinForms com DockStyle:
        // o Fill deve ser adicionado PRIMEIRO para ocupar o espaço restante;
        // Top e Bottom (cabeçalho e rodapé) entram depois e empurram o Fill.
        ConstruirAbas();      // Fill
        ConstruirRodape();    // Bottom
        ConstruirCabecalho(); // Top
    }

    private void ConstruirCabecalho()
    {
        var painelTopo = new Panel
        {
            Dock = DockStyle.Top,
            Height = 80,
            BackColor = _corPrimaria
        };

        var lblTitulo = new Label
        {
            Text = "🏆  SIMULADOR DA COPA DO MUNDO 2026",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            Location = new Point(24, 24),
            AutoSize = true
        };
        painelTopo.Controls.Add(lblTitulo);

        _btnSimular   = CriarBotao("▶  Simular Torneio", _corDestaque, _corTextoEscuro, 170);
        _btnAtualizar = CriarBotao("🔄  Atualizar",       Color.White,  _corTextoEscuro, 120);
        _btnResetar   = CriarBotao("↺  Resetar",          _corErro,     Color.White,     110);

        _btnSimular.Click   += async (s, e) => await SimularAsync();
        _btnAtualizar.Click += async (s, e) => await CarregarTudoAsync();
        _btnResetar.Click   += async (s, e) => await ResetarAsync();

        painelTopo.Controls.Add(_btnSimular);
        painelTopo.Controls.Add(_btnAtualizar);
        painelTopo.Controls.Add(_btnResetar);

        painelTopo.Resize += (s, e) => PosicionarBotoesTopo(painelTopo);
        PosicionarBotoesTopo(painelTopo);

        Controls.Add(painelTopo);
    }

    private void PosicionarBotoesTopo(Panel painelTopo)
    {
        const int margem = 20;
        const int espaco = 8;
        int y = 20;

        _btnSimular.Location   = new Point(painelTopo.Width - _btnSimular.Width   - margem, y);
        _btnAtualizar.Location = new Point(_btnSimular.Left  - _btnAtualizar.Width - espaco, y);
        _btnResetar.Location   = new Point(_btnAtualizar.Left - _btnResetar.Width  - espaco, y);
    }

    private Button CriarBotao(string texto, Color fundo, Color textoCor, int largura)
    {
        var btn = new Button
        {
            Text = texto,
            Size = new Size(largura, 40),
            BackColor = fundo,
            ForeColor = textoCor,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            UseVisualStyleBackColor = false
        };
        btn.FlatAppearance.BorderSize = 0;
        return btn;
    }

    private void ConstruirRodape()
    {
        var painelRodape = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 30,
            BackColor = _corFundoLeve,
            BorderStyle = BorderStyle.FixedSingle
        };

        _lblStatus = new Label
        {
            Text = "Pronto",
            ForeColor = _corTextoEscuro,
            Location = new Point(10, 7),
            AutoSize = true,
            Font = new Font("Segoe UI", 9F)
        };

        _lblModo = new Label
        {
            Text = "Modo: -",
            ForeColor = Color.Gray,
            AutoSize = true,
            Font = new Font("Segoe UI", 9F)
        };

        _progressBar = new ProgressBar
        {
            Style = ProgressBarStyle.Marquee,
            MarqueeAnimationSpeed = 30,
            Size = new Size(150, 14),
            Visible = false
        };

        painelRodape.Controls.Add(_lblStatus);
        painelRodape.Controls.Add(_progressBar);
        painelRodape.Controls.Add(_lblModo);

        painelRodape.Resize += (s, e) =>
        {
            _lblModo.Location     = new Point(painelRodape.Width - _lblModo.Width - 10, 7);
            _progressBar.Location = new Point(_lblModo.Left - _progressBar.Width - 15, 8);
        };

        Controls.Add(painelRodape);
    }

    private void ConstruirAbas()
    {
        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            // Tamanho FIXO das abas garante que apareçam mesmo com DPI alto.
            SizeMode = TabSizeMode.Fixed,
            ItemSize = new Size(160, 36),
            Appearance = TabAppearance.Normal,
            Padding = new Point(0, 0)
        };

        _tabControl.TabPages.Add(CriarAbaGrupos());
        _tabControl.TabPages.Add(CriarAbaPartidas());
        _tabControl.TabPages.Add(CriarAbaChaveamento());
        _tabControl.TabPages.Add(CriarAbaSobre());

        Controls.Add(_tabControl);
    }

    private TabPage CriarAbaGrupos()
    {
        var aba = new TabPage("  Grupos  ") { BackColor = Color.White };

        _panelGrupos = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = _corFundoLeve,
            Padding = new Padding(15),
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true
        };

        aba.Controls.Add(_panelGrupos);
        return aba;
    }

    private TabPage CriarAbaPartidas()
    {
        var aba = new TabPage("  Partidas  ") { BackColor = Color.White };

        var painelFiltro = new Panel
        {
            Dock = DockStyle.Top,
            Height = 50,
            BackColor = Color.White,
            Padding = new Padding(15, 10, 15, 5)
        };

        var lblFiltro = new Label
        {
            Text = "Filtrar por fase:",
            Location = new Point(15, 17),
            AutoSize = true,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold)
        };

        _filtroFase = new ComboBox
        {
            Location = new Point(125, 13),
            Width = 200,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 10F)
        };
        _filtroFase.Items.AddRange(new object[]
        {
            "Todas as fases", "GRUPOS", "OITAVAS", "QUARTAS", "SEMI", "FINAL"
        });
        _filtroFase.SelectedIndex = 0;
        _filtroFase.SelectedIndexChanged += (s, e) => AplicarFiltroPartidas();

        painelFiltro.Controls.Add(lblFiltro);
        painelFiltro.Controls.Add(_filtroFase);

        _gridPartidas = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            Font = new Font("Segoe UI", 10F)
        };

        ConfigurarColunasPartidas();
        EstilizarDataGridView(_gridPartidas);

        aba.Controls.Add(_gridPartidas);
        aba.Controls.Add(painelFiltro);
        return aba;
    }

    private void ConfigurarColunasPartidas()
    {
        _gridPartidas.Columns.Clear();
        _gridPartidas.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "fase", HeaderText = "Fase", FillWeight = 12
        });
        _gridPartidas.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "casa", HeaderText = "Casa", FillWeight = 28,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight }
        });
        _gridPartidas.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "placar", HeaderText = "Placar", FillWeight = 12,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                Alignment = DataGridViewContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            }
        });
        _gridPartidas.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "visitante", HeaderText = "Visitante", FillWeight = 28
        });
        _gridPartidas.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "status", HeaderText = "Status", FillWeight = 20,
            DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
        });
    }

    private TabPage CriarAbaChaveamento()
    {
        var aba = new TabPage("  Chaveamento  ") { BackColor = Color.White };

        _panelChaveamento = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = _corFundoLeve,
            Padding = new Padding(20)
        };

        aba.Controls.Add(_panelChaveamento);
        return aba;
    }

    private TabPage CriarAbaSobre()
    {
        var aba = new TabPage("  Sobre  ") { BackColor = Color.White };

        var painel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(40) };

        var lblTitulo = new Label
        {
            Text = "Simulador da Copa do Mundo 2026",
            Font = new Font("Segoe UI", 18F, FontStyle.Bold),
            ForeColor = _corPrimaria,
            AutoSize = true,
            Location = new Point(40, 40)
        };

        var txtSobre = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 10F),
            Location = new Point(40, 100),
            Size = new Size(900, 500),
            ScrollBars = ScrollBars.Vertical,
            Text =
                "Projeto desenvolvido como atividade prática do SENAI.\r\n\r\n" +
                "TECNOLOGIAS:\r\n" +
                "  • Linguagem: C# (.NET 8)\r\n" +
                "  • Interface: Windows Forms\r\n" +
                "  • Banco de Dados: MySQL\r\n" +
                "  • Driver: MySqlConnector\r\n\r\n" +
                "ARQUITETURA EM CAMADAS:\r\n" +
                "  • Models     — entidades de domínio\r\n" +
                "  • Data       — acesso ao MySQL (Vitoria)\r\n" +
                "  • Simulacao  — lógica de simulação (Thalles)\r\n" +
                "  • Servicos   — orquestração (Antonia)\r\n" +
                "  • Forms      — interface gráfica (Frontend)\r\n\r\n" +
                "FUNCIONALIDADES:\r\n" +
                "  • Visualização da tabela de classificação de cada grupo\r\n" +
                "  • Listagem das partidas com filtro por fase\r\n" +
                "  • Chaveamento visual da fase eliminatória\r\n" +
                "  • Simulação completa do torneio\r\n" +
                "  • Reset do torneio\r\n\r\n" +
                "Times classificados (top 2 de cada grupo) aparecem destacados em verde\r\n" +
                "na tabela. Vencedores das eliminatórias aparecem destacados em amarelo."
        };

        painel.Controls.Add(lblTitulo);
        painel.Controls.Add(txtSobre);
        aba.Controls.Add(painel);
        return aba;
    }

    private void EstilizarDataGridView(DataGridView grid)
    {
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle.BackColor = _corPrimaria;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        grid.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        grid.ColumnHeadersHeight = 36;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.RowTemplate.Height = 32;
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(217, 226, 243);
        grid.DefaultCellStyle.SelectionForeColor = _corTextoEscuro;
        grid.GridColor = Color.LightGray;
    }

    // =====================================================================
    // CARGA DE DADOS
    // =====================================================================

    private async Task CarregarTudoAsync()
    {
        await ExecutarOperacaoAsync("Carregando dados…", async () =>
        {
            _grupos   = await _servico.ObterGruposAsync();
            _partidas = await _servico.ObterPartidasAsync();
            RenderizarGrupos();
            AplicarFiltroPartidas();
            RenderizarChaveamento();
        }, "Dados carregados.");
    }

    private async Task SimularAsync()
    {
        var resposta = MessageBox.Show(
            "Deseja simular todo o torneio agora?\n\nIsso vai gerar resultados para todas as partidas (grupos + eliminatórias).",
            "Confirmar simulação",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (resposta != DialogResult.Yes) return;

        await ExecutarOperacaoAsync("Simulando torneio…", async () =>
        {
            await _servico.SimularTorneioAsync();
            _grupos   = await _servico.ObterGruposAsync();
            _partidas = await _servico.ObterPartidasAsync();
            RenderizarGrupos();
            AplicarFiltroPartidas();
            RenderizarChaveamento();
        }, "Simulação concluída!");
    }

    private async Task ResetarAsync()
    {
        var resposta = MessageBox.Show(
            "Tem certeza que deseja resetar todo o torneio?\n\nTodos os resultados e estatísticas serão apagados.",
            "Confirmar reset",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning);

        if (resposta != DialogResult.Yes) return;

        await ExecutarOperacaoAsync("Resetando torneio…", async () =>
        {
            await _servico.ResetarTorneioAsync();
            _grupos   = await _servico.ObterGruposAsync();
            _partidas = await _servico.ObterPartidasAsync();
            RenderizarGrupos();
            AplicarFiltroPartidas();
            RenderizarChaveamento();
        }, "Torneio resetado.");
    }

    private async Task ExecutarOperacaoAsync(string mensagem, Func<Task> acao, string mensagemSucesso)
    {
        DefinirEstadoCarregando(true, mensagem);
        try
        {
            await acao();
            AtualizarStatus(mensagemSucesso, sucesso: true);
        }
        catch (Exception ex)
        {
            AtualizarStatus("Erro: " + ex.Message, sucesso: false);
            MessageBox.Show(ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            DefinirEstadoCarregando(false, string.Empty);
        }
    }

    private void DefinirEstadoCarregando(bool carregando, string mensagem)
    {
        _btnSimular.Enabled   = !carregando;
        _btnAtualizar.Enabled = !carregando;
        _btnResetar.Enabled   = !carregando;
        _progressBar.Visible  = carregando;

        if (carregando)
        {
            _lblStatus.Text = mensagem;
            _lblStatus.ForeColor = _corTextoEscuro;
        }
    }

    private void AtualizarStatus(string mensagem, bool sucesso)
    {
        _lblStatus.Text = mensagem;
        _lblStatus.ForeColor = sucesso ? Color.DarkGreen : _corErro;
    }

    // =====================================================================
    // RENDERIZAÇÃO: GRUPOS
    // =====================================================================

    private void RenderizarGrupos()
    {
        _panelGrupos.SuspendLayout();
        _panelGrupos.Controls.Clear();

        if (_grupos.Count == 0)
        {
            _panelGrupos.Controls.Add(CriarMensagemVazia(
                "Nenhum grupo carregado.",
                "Verifique a conexão com o banco de dados ou a configuração da aplicação."));
            _panelGrupos.ResumeLayout();
            return;
        }

        foreach (var grupo in _grupos.OrderBy(g => g.Nome))
        {
            _panelGrupos.Controls.Add(CriarCartaoGrupo(grupo));
        }

        _panelGrupos.ResumeLayout();
    }

    private Panel CriarCartaoGrupo(Grupo grupo)
    {
        var card = new Panel
        {
            Size = new Size(380, 260),
            Margin = new Padding(10),
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        var cabecalho = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = _corPrimaria
        };
        var lblNomeGrupo = new Label
        {
            Text = $"GRUPO {grupo.Nome}",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter
        };
        cabecalho.Controls.Add(lblNomeGrupo);

        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AllowUserToResizeColumns = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            Font = new Font("Segoe UI", 9F),
            ScrollBars = ScrollBars.None
        };
        EstilizarDataGridView(grid);
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grid.ColumnHeadersHeight = 28;
        grid.RowTemplate.Height = 28;

        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "#",    FillWeight = 8 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Time", FillWeight = 38 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "J",    FillWeight = 8 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "V",    FillWeight = 8 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "E",    FillWeight = 8 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "D",    FillWeight = 8 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "SG",   FillWeight = 10 });
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Pts",  FillWeight = 12 });

        for (int i = 2; i < grid.Columns.Count; i++)
        {
            grid.Columns[i].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }
        grid.Columns[7].DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

        // Defesa em profundidade — ordena novamente mesmo que o backend já ordene.
        var classificacao = grupo.Times
            .OrderByDescending(t => t.Pontos)
            .ThenByDescending(t => t.SaldoGols)
            .ThenByDescending(t => t.GolsPro)
            .ThenBy(t => t.Nome)
            .ToList();

        for (int i = 0; i < classificacao.Count; i++)
        {
            var time = classificacao[i];
            int posicao = i + 1;
            int idxLinha = grid.Rows.Add(
                posicao,
                time.Nome,
                time.Jogos,
                time.Vitorias,
                time.Empates,
                time.Derrotas,
                FormatarSaldo(time.SaldoGols),
                time.Pontos);

            if (posicao <= 2)
            {
                grid.Rows[idxLinha].DefaultCellStyle.BackColor = _corClassificado;
            }
        }

        card.Controls.Add(grid);
        card.Controls.Add(cabecalho);
        return card;
    }

    private static string FormatarSaldo(int saldo) =>
        saldo > 0 ? $"+{saldo}" : saldo.ToString();

    // =====================================================================
    // RENDERIZAÇÃO: PARTIDAS
    // =====================================================================

    private void AplicarFiltroPartidas()
    {
        var faseSelecionada = _filtroFase.SelectedIndex > 0
            ? _filtroFase.SelectedItem?.ToString()
            : null;

        var lista = string.IsNullOrEmpty(faseSelecionada)
            ? _partidas
            : _partidas.Where(p => string.Equals(p.Fase, faseSelecionada, StringComparison.OrdinalIgnoreCase)).ToList();

        var ordemFases = new Dictionary<string, int>
        {
            ["GRUPOS"]  = 1,
            ["OITAVAS"] = 2,
            ["QUARTAS"] = 3,
            ["SEMI"]    = 4,
            ["FINAL"]   = 5
        };

        lista = lista
            .OrderBy(p => ordemFases.TryGetValue(p.Fase ?? "", out var ordem) ? ordem : 99)
            .ThenBy(p => p.Id)
            .ToList();

        _gridPartidas.Rows.Clear();
        foreach (var partida in lista)
        {
            int idx = _gridPartidas.Rows.Add(
                partida.Fase,
                partida.TimeCasa?.Nome ?? "?",
                partida.Placar,
                partida.TimeVisitante?.Nome ?? "?",
                partida.Status);

            if (partida.Status == "FINALIZADA")
            {
                _gridPartidas.Rows[idx].Cells["status"].Style.ForeColor = Color.DarkGreen;
                _gridPartidas.Rows[idx].Cells["status"].Style.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            }
            else
            {
                _gridPartidas.Rows[idx].Cells["status"].Style.ForeColor = Color.DarkOrange;
            }
        }
    }

    // =====================================================================
    // RENDERIZAÇÃO: CHAVEAMENTO
    // =====================================================================

    private void RenderizarChaveamento()
    {
        _panelChaveamento.SuspendLayout();
        _panelChaveamento.Controls.Clear();

        var oitavas = _partidas.Where(p => p.Fase == "OITAVAS").OrderBy(p => p.Id).ToList();
        var quartas = _partidas.Where(p => p.Fase == "QUARTAS").OrderBy(p => p.Id).ToList();
        var semi    = _partidas.Where(p => p.Fase == "SEMI").OrderBy(p => p.Id).ToList();
        var final   = _partidas.Where(p => p.Fase == "FINAL").OrderBy(p => p.Id).ToList();

        if (oitavas.Count == 0 && quartas.Count == 0 && semi.Count == 0 && final.Count == 0)
        {
            _panelChaveamento.Controls.Add(CriarMensagemVazia(
                "Fase eliminatória ainda não foi gerada.",
                "Clique em \"Simular Torneio\" para gerar e simular as eliminatórias."));
            _panelChaveamento.ResumeLayout();
            return;
        }

        const int largura = 220;
        const int altura  = 70;
        const int espacoVertical = 24;
        const int espacoHorizontal = 60;
        const int margemTop = 50;
        const int margemLeft = 20;

        DesenharColuna("OITAVAS DE FINAL", oitavas, margemLeft, margemTop, largura, altura, espacoVertical);
        int colunaX = margemLeft + largura + espacoHorizontal;

        DesenharColuna("QUARTAS DE FINAL", quartas, colunaX,
            margemTop + (altura + espacoVertical) / 2,
            largura, altura, (altura + espacoVertical) * 2 - altura);
        colunaX += largura + espacoHorizontal;

        DesenharColuna("SEMIFINAIS", semi, colunaX,
            margemTop + (altura + espacoVertical) * 3 / 2,
            largura, altura, (altura + espacoVertical) * 4 - altura);
        colunaX += largura + espacoHorizontal;

        DesenharColuna("FINAL", final, colunaX,
            margemTop + (altura + espacoVertical) * 7 / 2,
            largura, altura, 0);

        _panelChaveamento.ResumeLayout();
    }

    private void DesenharColuna(string titulo, List<Partida> partidas, int x, int y,
                                int largura, int altura, int espacamentoVertical)
    {
        var lblTitulo = new Label
        {
            Text = titulo,
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = _corPrimaria,
            AutoSize = true,
            Location = new Point(x, y - 30)
        };
        _panelChaveamento.Controls.Add(lblTitulo);

        for (int i = 0; i < partidas.Count; i++)
        {
            var partida = partidas[i];
            int yAtual = y + i * (altura + espacamentoVertical);

            var cardPartida = CriarCardPartida(partida);
            cardPartida.Location = new Point(x, yAtual);
            cardPartida.Size = new Size(largura, altura);
            _panelChaveamento.Controls.Add(cardPartida);
        }
    }

    private Panel CriarCardPartida(Partida partida)
    {
        var card = new Panel
        {
            BackColor = Color.White,
            BorderStyle = BorderStyle.FixedSingle
        };

        bool finalizada = partida.Status == "FINALIZADA";
        string vencedor = partida.Vencedor;

        var lblCasa = new Label
        {
            Text = partida.TimeCasa?.Nome ?? "—",
            Font = new Font("Segoe UI", 9.5F,
                vencedor == partida.TimeCasa?.Nome && finalizada ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = _corTextoEscuro,
            Location = new Point(8, 6),
            Size = new Size(150, 22),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var lblGolsCasa = new Label
        {
            Text = partida.GolsCasa?.ToString() ?? "-",
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = finalizada ? _corPrimaria : Color.LightGray,
            Location = new Point(170, 4),
            Size = new Size(40, 26),
            TextAlign = ContentAlignment.MiddleCenter
        };

        var lblVisitante = new Label
        {
            Text = partida.TimeVisitante?.Nome ?? "—",
            Font = new Font("Segoe UI", 9.5F,
                vencedor == partida.TimeVisitante?.Nome && finalizada ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = _corTextoEscuro,
            Location = new Point(8, 34),
            Size = new Size(150, 22),
            TextAlign = ContentAlignment.MiddleLeft
        };

        var lblGolsVisitante = new Label
        {
            Text = partida.GolsVisitante?.ToString() ?? "-",
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            ForeColor = finalizada ? _corPrimaria : Color.LightGray,
            Location = new Point(170, 32),
            Size = new Size(40, 26),
            TextAlign = ContentAlignment.MiddleCenter
        };

        if (finalizada && !string.IsNullOrEmpty(vencedor))
        {
            if (vencedor == partida.TimeCasa?.Nome)
            {
                lblCasa.BackColor = _corDestaque;
                lblGolsCasa.BackColor = _corDestaque;
            }
            else if (vencedor == partida.TimeVisitante?.Nome)
            {
                lblVisitante.BackColor = _corDestaque;
                lblGolsVisitante.BackColor = _corDestaque;
            }
        }

        card.Controls.Add(lblCasa);
        card.Controls.Add(lblGolsCasa);
        card.Controls.Add(lblVisitante);
        card.Controls.Add(lblGolsVisitante);

        return card;
    }

    // =====================================================================
    // UTILITÁRIOS
    // =====================================================================

    private Label CriarMensagemVazia(string titulo, string subtitulo)
    {
        return new Label
        {
            Text = $"{titulo}\n\n{subtitulo}",
            Font = new Font("Segoe UI", 11F),
            ForeColor = Color.Gray,
            Size = new Size(600, 80),
            TextAlign = ContentAlignment.MiddleCenter,
            Margin = new Padding(30)
        };
    }
}