# 📘 Manual da Equipe — Copa do Mundo 2026

> **Para:** Vitoria, Thalles e Antonia
> **De:** Equipe Frontend (UI WinForms)
> **Stack:** C# (.NET 8) + MySQL + MySqlConnector
> **Objetivo:** Dividir o desenvolvimento em **3 camadas independentes**, cada pessoa responsável por uma pasta do projeto.

---

## 📑 Sumário

1. [Visão geral do projeto](#1-visão-geral-do-projeto)
2. [Como a UI conversa com o backend](#2-como-a-ui-conversa-com-o-backend)
3. [Como cada um trabalha em paralelo (modo MOCK)](#3-como-cada-um-trabalha-em-paralelo-modo-mock)
4. [Banco de dados — script SQL](#4-banco-de-dados--script-sql)
5. [Seed das 48 seleções](#5-seed-das-48-seleções)
6. [👤 VITORIA — Camada Data (banco)](#6--vitoria--camada-data-banco)
7. [👤 THALLES — Camada Simulacao (lógica)](#7--thalles--camada-simulacao-lógica)
8. [👤 ANTONIA — Camada Servicos (orquestração)](#8--antonia--camada-servicos-orquestração)
9. [Como rodar e testar tudo junto](#9-como-rodar-e-testar-tudo-junto)
10. [Boas práticas e versionamento](#10-boas-práticas-e-versionamento)
11. [Checklist final](#11-checklist-final)

---

## 1. Visão geral do projeto

O projeto é **um único executável WinForms em C#** dividido em camadas:

```
Forms (UI)  →  Servicos (lógica)  →  Data (MySQL)
                      ↓
                 Simulacao (cálculo)
```

- **Não tem API.** Tudo roda no mesmo processo.
- **Não tem servidor.** O app conecta direto no MySQL.
- A nossa divisão é por **pastas e classes**, não por aplicações separadas.

### Formato do torneio
- **48 seleções** divididas em **12 grupos de 4** (formato oficial 2026)
- Fase de grupos: cada time joga 3 partidas → **72 partidas**
- Eliminatórias: **Oitavas (16) → Quartas (8) → Semi (4) → Final (1)** = 29 partidas
- **Total: 101 partidas**
- Classificam para as oitavas: **2 primeiros de cada grupo (24) + 8 melhores terceiros = 32 times**

---

## 2. Como a UI conversa com o backend

A UI consome apenas uma **interface**:

```csharp
public interface IServicoCopa
{
    Task<List<Grupo>>   ObterGruposAsync();
    Task<List<Partida>> ObterPartidasAsync(string? fase = null);
    Task                SimularTorneioAsync();
    Task                ResetarTorneioAsync();
}
```

Essa interface tem **duas implementações** no projeto:

| Implementação        | Onde está                          | Quando usar |
|----------------------|------------------------------------|-------------|
| `ServicoCopaMock`    | `Servicos/ServicoCopaMock.cs`      | Pronto. Dados em memória. UI testa enquanto vocês codam. |
| `ServicoCopa`        | `Servicos/ServicoCopa.cs`          | Vocês completam. Acessa MySQL de verdade. |

A escolha é via flag `usarMock` no `appsettings.json`:
```json
{ "usarMock": true }   // usa mock
{ "usarMock": false }  // usa MySQL real
```

> 💡 **Por que essa separação?** Permite a Vitoria, Thalles e Antonia trabalharem em paralelo sem se atrapalhar. Cada uma codifica suas classes, e quando todas as 3 estiverem prontas, basta trocar a flag.

---

## 3. Como cada um trabalha em paralelo (modo MOCK)

### Para QUALQUER pessoa testar suas classes isoladamente:

1. Mantenha `"usarMock": true` no appsettings.json
2. Rode o app — ele funciona com dados em memória
3. Codifique sua parte
4. Para testar **a sua parte específica**, crie um arquivo `Tests.cs` temporário com um `Main` alternativo ou simplesmente chame seu código a partir do construtor de uma classe.

### Quem depende de quem?

```
Vitoria (Data)        ← não depende de ninguém. Pode começar agora.
Thalles (Simulacao)   ← não depende de ninguém. Pode começar agora.
Antonia (Servicos)    ← depende dos dois acima.
```

**Antonia começa por último**, mas pode adiantar revisando a classe `ServicoCopa.cs` que já está estruturada com TODO comentários.

---

## 4. Banco de dados — script SQL

Salve como **`banco/schema.sql`** no repositório:

```sql
-- =====================================================================
-- Schema MySQL - Copa do Mundo 2026
-- =====================================================================

CREATE DATABASE IF NOT EXISTS copa2026
    CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci;

USE copa2026;

DROP TABLE IF EXISTS partidas;
DROP TABLE IF EXISTS times;
DROP TABLE IF EXISTS fases;
DROP TABLE IF EXISTS grupos;

CREATE TABLE grupos (
    id   INT AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(2) NOT NULL UNIQUE
) ENGINE=InnoDB;

CREATE TABLE fases (
    id   INT AUTO_INCREMENT PRIMARY KEY,
    nome VARCHAR(20) NOT NULL UNIQUE
) ENGINE=InnoDB;

CREATE TABLE times (
    id           INT AUTO_INCREMENT PRIMARY KEY,
    nome         VARCHAR(50) NOT NULL UNIQUE,
    grupo_id     INT NOT NULL,
    pontos       INT NOT NULL DEFAULT 0,
    vitorias     INT NOT NULL DEFAULT 0,
    empates      INT NOT NULL DEFAULT 0,
    derrotas     INT NOT NULL DEFAULT 0,
    gols_pro     INT NOT NULL DEFAULT 0,
    gols_contra  INT NOT NULL DEFAULT 0,
    FOREIGN KEY (grupo_id) REFERENCES grupos(id)
) ENGINE=InnoDB;

CREATE TABLE partidas (
    id                INT AUTO_INCREMENT PRIMARY KEY,
    time_casa_id      INT NOT NULL,
    time_visitante_id INT NOT NULL,
    gols_casa         INT,
    gols_visitante    INT,
    fase_id           INT NOT NULL,
    status            VARCHAR(15) NOT NULL DEFAULT 'AGENDADA',
    FOREIGN KEY (time_casa_id)      REFERENCES times(id),
    FOREIGN KEY (time_visitante_id) REFERENCES times(id),
    FOREIGN KEY (fase_id)           REFERENCES fases(id),
    CHECK (status IN ('AGENDADA', 'FINALIZADA'))
) ENGINE=InnoDB;

-- Índices para performance (requisito SENAI: consultas < 200ms)
CREATE INDEX idx_times_grupo     ON times(grupo_id);
CREATE INDEX idx_partidas_fase   ON partidas(fase_id);
CREATE INDEX idx_partidas_status ON partidas(status);

-- Dados fixos: as 5 fases
INSERT INTO fases (nome) VALUES
    ('GRUPOS'), ('OITAVAS'), ('QUARTAS'), ('SEMI'), ('FINAL');

-- Os 12 grupos
INSERT INTO grupos (nome) VALUES
    ('A'), ('B'), ('C'), ('D'), ('E'), ('F'),
    ('G'), ('H'), ('I'), ('J'), ('K'), ('L');
```

---

## 5. Seed das 48 seleções

Salve como **`banco/seed.sql`**. Ajustem as seleções se quiserem:

```sql
USE copa2026;

-- Grupo A
INSERT INTO times (nome, grupo_id) VALUES ('México',         1);
INSERT INTO times (nome, grupo_id) VALUES ('Argentina',      1);
INSERT INTO times (nome, grupo_id) VALUES ('Coreia do Sul',  1);
INSERT INTO times (nome, grupo_id) VALUES ('Egito',          1);

-- Grupo B
INSERT INTO times (nome, grupo_id) VALUES ('Canadá',         2);
INSERT INTO times (nome, grupo_id) VALUES ('Bélgica',        2);
INSERT INTO times (nome, grupo_id) VALUES ('Japão',          2);
INSERT INTO times (nome, grupo_id) VALUES ('Marrocos',       2);

-- Grupo C
INSERT INTO times (nome, grupo_id) VALUES ('França',         3);
INSERT INTO times (nome, grupo_id) VALUES ('Brasil',         3);
INSERT INTO times (nome, grupo_id) VALUES ('Austrália',      3);
INSERT INTO times (nome, grupo_id) VALUES ('Senegal',        3);

-- Grupo D
INSERT INTO times (nome, grupo_id) VALUES ('EUA',            4);
INSERT INTO times (nome, grupo_id) VALUES ('Inglaterra',     4);
INSERT INTO times (nome, grupo_id) VALUES ('Equador',        4);
INSERT INTO times (nome, grupo_id) VALUES ('Tunísia',        4);

-- Grupo E
INSERT INTO times (nome, grupo_id) VALUES ('Espanha',        5);
INSERT INTO times (nome, grupo_id) VALUES ('Portugal',       5);
INSERT INTO times (nome, grupo_id) VALUES ('Uruguai',        5);
INSERT INTO times (nome, grupo_id) VALUES ('Costa Rica',     5);

-- Grupo F
INSERT INTO times (nome, grupo_id) VALUES ('Alemanha',       6);
INSERT INTO times (nome, grupo_id) VALUES ('Países Baixos',  6);
INSERT INTO times (nome, grupo_id) VALUES ('Sérvia',         6);
INSERT INTO times (nome, grupo_id) VALUES ('Gana',           6);

-- Grupo G
INSERT INTO times (nome, grupo_id) VALUES ('Itália',         7);
INSERT INTO times (nome, grupo_id) VALUES ('Croácia',        7);
INSERT INTO times (nome, grupo_id) VALUES ('Polônia',        7);
INSERT INTO times (nome, grupo_id) VALUES ('Irã',            7);

-- Grupo H
INSERT INTO times (nome, grupo_id) VALUES ('Suíça',          8);
INSERT INTO times (nome, grupo_id) VALUES ('Dinamarca',      8);
INSERT INTO times (nome, grupo_id) VALUES ('Colômbia',       8);
INSERT INTO times (nome, grupo_id) VALUES ('Catar',          8);

-- Grupo I
INSERT INTO times (nome, grupo_id) VALUES ('Chile',          9);
INSERT INTO times (nome, grupo_id) VALUES ('Peru',           9);
INSERT INTO times (nome, grupo_id) VALUES ('Nigéria',        9);
INSERT INTO times (nome, grupo_id) VALUES ('Arábia Saudita', 9);

-- Grupo J
INSERT INTO times (nome, grupo_id) VALUES ('Paraguai',       10);
INSERT INTO times (nome, grupo_id) VALUES ('Venezuela',      10);
INSERT INTO times (nome, grupo_id) VALUES ('Argélia',        10);
INSERT INTO times (nome, grupo_id) VALUES ('Nova Zelândia',  10);

-- Grupo K
INSERT INTO times (nome, grupo_id) VALUES ('Áustria',        11);
INSERT INTO times (nome, grupo_id) VALUES ('Escócia',        11);
INSERT INTO times (nome, grupo_id) VALUES ('Camarões',       11);
INSERT INTO times (nome, grupo_id) VALUES ('Panamá',         11);

-- Grupo L
INSERT INTO times (nome, grupo_id) VALUES ('Turquia',        12);
INSERT INTO times (nome, grupo_id) VALUES ('Noruega',        12);
INSERT INTO times (nome, grupo_id) VALUES ('Costa do Marfim',12);
INSERT INTO times (nome, grupo_id) VALUES ('Jamaica',        12);
```

Para rodar (no terminal):
```bash
mysql -u root -p < banco/schema.sql
mysql -u root -p < banco/seed.sql
```

---

## 6. 👤 VITORIA — Camada Data (banco)

**Pasta:** `CopaMundo2026/Data/`
**Branch sugerida:** `feature/banco-dados`
**Peso na nota:** ~30%

### Tarefas

1. **Escrever os scripts SQL** (`banco/schema.sql` e `banco/seed.sql`) — copie das seções 4 e 5.

2. **Revisar/completar as classes do projeto:**
   - `ConexaoBanco.cs` — **já está pronta**. Só leia para entender.
   - `RepositorioTimes.cs` — **já tem implementação base**. Confira os SQLs e teste.
   - `RepositorioGrupos.cs` — **pronta**. Só leia.
   - `RepositorioPartidas.cs` — **já tem implementação base**. Confira e teste.

3. **Testar cada método isoladamente.** Crie um arquivo temporário `Data/TesteRepositorio.cs`:

```csharp
// TEMPORÁRIO - apaga antes da entrega
namespace CopaMundo2026.Data;

public static class TesteRepositorio
{
    public static async Task RodarAsync()
    {
        ConexaoBanco.Configurar("Server=localhost;Database=copa2026;User=root;Password=root;");

        var repo = new RepositorioTimes();
        var times = await repo.ListarTodosAsync();
        Console.WriteLine($"Total de times: {times.Count}");
        foreach (var t in times.Take(5))
            Console.WriteLine($"  {t.GrupoNome} - {t.Nome}");
    }
}
```

E chame `await TesteRepositorio.RodarAsync()` no Program.cs antes de `Application.Run`.

### Pontos de atenção

- ✅ **Sempre usar `@parametros`** — nunca concatenar strings em SQL
- ✅ **Sempre usar `using`** nas conexões para garantir fechamento
- ✅ Use `IsDBNull("col")` antes de ler colunas que podem ser NULL (`gols_casa`, `gols_visitante`)
- ❌ Nunca colocar senha hardcoded — sempre vir da `ConexaoBanco.Configurar()`

### Performance (requisito SENAI: < 200ms)

- ✅ Os índices estão no schema.sql
- ✅ Use `JOIN` em vez de loops de SELECT
- ✅ A query do `RepositorioTimes.ListarTodosAsync()` já é otimizada (1 JOIN, sem N+1)

---

## 7. 👤 THALLES — Camada Simulacao (lógica)

**Pasta:** `CopaMundo2026/Simulacao/`
**Branch sugerida:** `feature/simulacao`
**Peso na nota:** ~25%

### Tarefas

1. **Revisar `SimuladorPartida.cs`** — **já está pronta**. Lógica:
   - `SimularFaseGrupos()`: gera 0 a 4 gols para cada lado (pode empatar)
   - `SimularMataMata()`: gera resultado e desempata em caso de empate

2. **Revisar `GeradorEliminatorias.cs`** — **já está pronta**. Lógica:
   - `ObterClassificadosParaOitavas()`: pega 1º + 2º de cada grupo + 8 melhores terceiros
   - `GerarPares()`: transforma lista [A,B,C,D] em pares [(A,B), (C,D)]

3. **Decidir a estratégia de simulação:**
   - **Opção A (simples):** mantém o random puro como está. **Documente no README** que é aleatória.
   - **Opção B (avançada — para nota maior):** crie uma classe `ForcaSelecao.cs` com um dicionário de forças e use no cálculo. Exemplo:

```csharp
public static class ForcaSelecao
{
    private static readonly Dictionary<string, int> _forcas = new()
    {
        { "Brasil",     95 },
        { "Argentina",  93 },
        { "França",     92 },
        { "Espanha",    90 },
        // ... etc
    };

    public static int Obter(string nomeTime) =>
        _forcas.TryGetValue(nomeTime, out var f) ? f : 70;
}

// E no SimuladorPartida:
public (int, int) SimularFaseGrupos(string nomeCasa, string nomeVisitante)
{
    int fc = ForcaSelecao.Obter(nomeCasa);
    int fv = ForcaSelecao.Obter(nomeVisitante);
    double probCasa = (double)fc / (fc + fv);

    int golsCasa      = (int)Math.Round(_random.NextDouble() * 4 * probCasa * 1.5);
    int golsVisitante = (int)Math.Round(_random.NextDouble() * 4 * (1 - probCasa) * 1.5);
    return (golsCasa, golsVisitante);
}
```

> ⚠️ **Importante:** se mudar a assinatura dos métodos, avise a Antonia para ela ajustar o `ServicoCopa.cs`.

4. **Documente o método escolhido** no README — o SENAI cobra isso.

### Pontos de atenção

- ✅ Classes puras: **não acessam banco** (quem persiste é a Antonia)
- ✅ Cuidado com aleatoriedade: use `new Random(seed)` em testes para resultados reproduzíveis
- ✅ Mata-mata **nunca** pode empatar — sempre desempate

---

## 8. 👤 ANTONIA — Camada Servicos (orquestração)

**Pasta:** `CopaMundo2026/Servicos/`
**Branch sugerida:** `feature/servico-copa`
**Peso na nota:** ~25%

### Tarefas

1. **`IServicoCopa.cs`** — **pronta**. Só leia para entender o contrato.

2. **`ServicoCopaMock.cs`** — **pronta**. Não mexa. É o que o frontend usa enquanto vocês desenvolvem.

3. **`ServicoCopa.cs`** — **já está implementada com base completa**. Sua tarefa:
   - Ler e entender cada método
   - Testar a integração quando Vitoria e Thalles terminarem
   - Tratar exceções que possam vir do banco

4. **`ConfiguracaoService.cs`** — **pronta**.

### Como funciona o orquestrador

A classe `ServicoCopa` é a **cola** entre o banco (Vitoria) e a simulação (Thalles).

Fluxo de `SimularTorneioAsync()`:
```
1. Pega partidas AGENDADAS de grupos (Vitoria/RepositorioPartidas)
2. Para cada partida:
   a. Chama Thalles/SimuladorPartida → gera placar
   b. Chama Vitoria/RepositorioPartidas.FinalizarAsync → salva no banco
   c. Atualiza estatísticas dos dois times (Vitoria/RepositorioTimes.AtualizarEstatisticasAsync)
3. Verifica se já existem oitavas
   - Se não: chama Thalles/GeradorEliminatorias.ObterClassificadosParaOitavas
   - Gera as partidas de cada fase em cascata (OITAVAS → QUARTAS → SEMI → FINAL)
4. Cada fase é simulada antes de gerar a próxima
```

### Pontos de atenção

- ✅ Use `try/catch` envolvendo `await _repoX...` em pontos críticos
- ✅ A simulação faz **muitos UPDATEs sequenciais** (72 partidas × 2 times = 144 updates só nos grupos). Para melhor performance, considere uma transação:

```csharp
using var conexao = ConexaoBanco.Criar();
await conexao.OpenAsync();
using var transacao = await conexao.BeginTransactionAsync();
try
{
    // ... várias operações ...
    await transacao.CommitAsync();
}
catch
{
    await transacao.RollbackAsync();
    throw;
}
```

(Opcional, mas melhora performance e atende ao requisito de < 200ms.)

---

## 9. Como rodar e testar tudo junto

### Antes da integração (modo MOCK)
Cada um pode rodar o app a qualquer momento com `"usarMock": true` para ver a UI funcionando.

### Para integrar (modo REAL)

1. **Vitoria garante que o banco está pronto:**
   ```bash
   mysql -u root -p < banco/schema.sql
   mysql -u root -p < banco/seed.sql
   # Confere se 48 times foram inseridos:
   mysql -u root -p -e "USE copa2026; SELECT COUNT(*) FROM times;"
   ```

2. **Configure `appsettings.json`:**
   ```json
   {
     "stringConexao": "Server=localhost;Port=3306;Database=copa2026;User=root;Password=SUA_SENHA;",
     "usarMock": false
   }
   ```

3. **Rode o app:**
   ```bash
   dotnet run --project CopaMundo2026
   ```

4. **Validações:**
   - Aba **Grupos**: 12 cards com 4 times cada (estatísticas zeradas)
   - Clique **▶ Simular Torneio**
   - Aba **Grupos**: top 2 destacados em verde, estatísticas preenchidas
   - Aba **Partidas**: 101 partidas no total (72 grupos + 16 oitavas + 8 quartas + 4 semi + 1 final)
   - Aba **Chaveamento**: mata-mata visual com vencedores em amarelo

### Erros comuns

| Erro                                       | Causa provável                | Solução |
|--------------------------------------------|-------------------------------|---------|
| `Access denied for user 'root'@'localhost'`| Senha errada no appsettings   | Conferir senha do MySQL |
| `Unknown database 'copa2026'`              | Schema não foi rodado         | `mysql < banco/schema.sql` |
| Grupos vazios na UI                        | Seed não foi rodado           | `mysql < banco/seed.sql` |
| `ConexaoBanco.Criar() called before Configurar()` | Program.cs não chamou Configurar | Verificar Program.cs |
| Placar sempre "vs"                         | Status não está "FINALIZADA" exato | Maiúsculas! |

---

## 10. Boas práticas e versionamento

### Git (10% da nota)

**Branches por funcionalidade:**
```bash
# Vitoria
git checkout -b feature/banco-dados
git add CopaMundo2026/Data/ banco/
git commit -m "feat(data): implementa repositórios de times e partidas"
git push origin feature/banco-dados
# abrir Pull Request no GitHub

# Thalles
git checkout -b feature/simulacao
# ...

# Antonia
git checkout -b feature/servico-copa
# ...
```

**Commits descritivos (no imperativo, em português):**
- ✅ `feat(data): adiciona RepositorioTimes com SQL parametrizado`
- ✅ `fix(simulacao): corrige desempate de mata-mata em empate`
- ✅ `refactor(servico): extrai cálculo de estatísticas para método privado`
- ✅ `docs: atualiza README com instruções de seed`
- ❌ `update`, `wip`, `aaa`, `mudei coisas`

**Prefixos úteis:** `feat:`, `fix:`, `docs:`, `refactor:`, `test:`, `chore:`

### Código (regras do SENAI)

- ❌ **NUNCA** comitar `appsettings.json` com senha real (já está no `.gitignore`)
- ✅ Sempre usar `.env.example` para mostrar o formato
- ✅ Nomes de variáveis em **português** e descritivos (`golsCasa`, não `gc`)
- ✅ Comentário XML (`/// <summary>...</summary>`) em funções principais
- ✅ `try/catch` em operações que podem falhar
- ✅ SQL **sempre** parametrizado (`@param`)

---

## 11. Checklist final

### Antes da entrega no SENAI

#### Banco (Vitoria)
- [ ] `banco/schema.sql` criado e testado
- [ ] `banco/seed.sql` com as 48 seleções
- [ ] Índices criados (verificar com `SHOW INDEX FROM times`)
- [ ] Consultas em < 200ms (verificar com `EXPLAIN`)

#### Simulação (Thalles)
- [ ] Estratégia escolhida (aleatória ou por força) documentada
- [ ] Mata-mata nunca empata
- [ ] Função testada com seed fixa

#### Serviço (Antonia)
- [ ] `SimularTorneioAsync` simula grupos E eliminatórias em cascata
- [ ] `ResetarTorneioAsync` zera estatísticas e regera partidas de grupos
- [ ] Tratamento de exceções nos pontos de banco

#### Geral
- [ ] App roda com `usarMock: false`
- [ ] 101 partidas geradas após simulação
- [ ] README completo com: propósito, stack, como rodar, estrutura
- [ ] `.env.example` no repositório
- [ ] `appsettings.json` **NÃO** no repositório
- [ ] Cada integrante tem commits e pelo menos 1 PR aprovado
- [ ] Repositório público OU acesso concedido ao instrutor

---

## 🆘 Dúvidas? Pergunte para o pessoal do frontend!

Qualquer dúvida sobre o contrato da `IServicoCopa`, ordem de execução, ou estrutura, fala com a gente **antes** de mudar algo. Trocar o nome de um método ou de uma propriedade quebra a UI inteira.

**Boa sorte, equipe! 🏆⚽**
