# Copa do Mundo 2026 — Simulador

Sistema desktop em **C# / .NET 8 WinForms** que simula a Copa do Mundo de 2026 com armazenamento em **MySQL**. Atividade prática do SENAI.

## Equipe e divisão de responsabilidades

| Integrante | Camada       | Pasta            |
|------------|--------------|------------------|
| [Seu nome] | UI / Forms   | `Forms/`         |
| Vitoria    | Banco de dados| `Data/`         |
| Thalles    | Simulação    | `Simulacao/`     |
| Antonia    | Orquestração | `Servicos/`      |

Veja o **[MANUAL_BACKEND.md](MANUAL_BACKEND.md)** para o passo a passo de cada pessoa.

## Tecnologias

- **.NET 8** + **Windows Forms** (C# 12)
- **MySQL 8** (banco de dados)
- **MySqlConnector** 2.3.7 (driver ADO.NET open source)

## Arquitetura em camadas

```
┌────────────────────────────────────────┐
│  Forms (UI)                            │ ← Frontend
│  - FormPrincipal                       │
└────────────────┬───────────────────────┘
                 ↓ usa
┌────────────────────────────────────────┐
│  Servicos                              │ ← Antonia
│  - IServicoCopa (interface)            │
│  - ServicoCopa (real)                  │
│  - ServicoCopaMock (testes)            │
└──────────┬───────────────┬─────────────┘
           ↓               ↓
┌──────────────────┐  ┌─────────────────┐
│  Data            │  │  Simulacao      │
│  - Conexao       │  │  - Simulador    │ ← Thalles
│  - Repositorios  │  │  - Gerador      │
└────────┬─────────┘  └─────────────────┘
         ↓ Vitoria
    ┌─────────┐
    │  MySQL  │
    └─────────┘
```

A separação por interface (`IServicoCopa`) permite que cada pessoa trabalhe em paralelo: o frontend pode usar o `ServicoCopaMock` (dados em memória) enquanto a equipe finaliza o backend.

## Estrutura de pastas

```
CopaMundo2026/
├── CopaMundo2026.sln
├── README.md
├── MANUAL_BACKEND.md
├── .gitignore
├── .env.example
├── banco/
│   ├── schema.sql            ← Vitoria cria
│   └── seed.sql              ← Vitoria cria
└── CopaMundo2026/
    ├── CopaMundo2026.csproj
    ├── Program.cs
    ├── appsettings.json
    ├── Models/
    │   ├── Time.cs
    │   ├── Grupo.cs
    │   └── Partida.cs
    ├── Data/                 ← Vitoria
    │   ├── ConexaoBanco.cs
    │   ├── RepositorioTimes.cs
    │   ├── RepositorioGrupos.cs
    │   └── RepositorioPartidas.cs
    ├── Simulacao/            ← Thalles
    │   ├── SimuladorPartida.cs
    │   └── GeradorEliminatorias.cs
    ├── Servicos/             ← Antonia
    │   ├── IServicoCopa.cs
    │   ├── ServicoCopa.cs
    │   ├── ServicoCopaMock.cs
    │   └── ConfiguracaoService.cs
    └── Forms/                ← Frontend
        ├── FormPrincipal.cs
        └── FormPrincipal.Designer.cs
```

## Como configurar o ambiente local

### Pré-requisitos
- Windows 10/11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- MySQL 8 rodando localmente (ou Docker)
- Visual Studio 2022 (Community já basta) ou VS Code com extensão C#

### Passo a passo

1. **Clone o repositório:**
   ```bash
   git clone <url-do-repo>
   cd CopaMundo2026
   ```

2. **Crie o banco no MySQL** (após a Vitoria entregar os scripts):
   ```bash
   mysql -u root -p < banco/schema.sql
   mysql -u root -p < banco/seed.sql
   ```

3. **Configure a conexão** editando `CopaMundo2026/appsettings.json`:
   ```json
   {
     "stringConexao": "Server=localhost;Port=3306;Database=copa2026;User=root;Password=SUA_SENHA;",
     "usarMock": false
   }
   ```

4. **Rode:**
   ```bash
   dotnet restore
   dotnet run --project CopaMundo2026
   ```

### Modo MOCK (sem MySQL)
Se o backend ainda não está pronto, deixe `"usarMock": true` no appsettings. O app vai funcionar com dados em memória.

## Como executar pelo Visual Studio
Abra `CopaMundo2026.sln`, defina `CopaMundo2026` como projeto de inicialização e pressione **F5**.

## Funcionalidades

| Aba              | Descrição |
|------------------|-----------|
| **Grupos**       | 12 cartões (A–L), cada um com tabela de classificação. Top 2 em verde. |
| **Partidas**     | Lista todas as partidas com filtro por fase. |
| **Chaveamento**  | Mata-mata visual em 4 colunas. Vencedor destacado em amarelo. |
| **Sobre**        | Informações do projeto. |

### Botões
- **▶ Simular Torneio** — simula todas as partidas (grupos + eliminatórias)
- **🔄 Atualizar** — recarrega do banco sem simular
- **↺ Resetar** — limpa resultados e regenera as partidas de grupos

## Boas práticas aplicadas

- ✅ Nomes de variáveis significativos em português
- ✅ Comentários XML nas funções principais
- ✅ Credenciais fora do código-fonte (appsettings.json + .env.example)
- ✅ Tratamento de exceções em todas as operações
- ✅ Consultas SQL parametrizadas (sem SQL injection)
- ✅ Separação clara em camadas
- ✅ Interface (`IServicoCopa`) permitindo trabalho em paralelo
