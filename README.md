# PriorityTicket API

> **Sistema de Priorização de Chamados de TI com Base em Critérios Inteligentes**
> Trabalho de Conclusão de Curso — FAETERJ

API REST do **PriorityTicket**, desenvolvida em **.NET 8**, que recebe chamados de TI, calcula automaticamente a prioridade de cada um por **soma ponderada** de critérios configuráveis e devolve um **ranking** do mais crítico para o mais simples.

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-12-239120?logo=csharp&logoColor=white)
![PostgreSQL 16](https://img.shields.io/badge/PostgreSQL-16-4169E1?logo=postgresql&logoColor=white)
![Dapper](https://img.shields.io/badge/ORM-Dapper-orange)
![Redis](https://img.shields.io/badge/Cache-Redis-DC382D?logo=redis&logoColor=white)
![JWT](https://img.shields.io/badge/Auth-JWT-black?logo=jsonwebtokens)
![Docker](https://img.shields.io/badge/Docker-ready-2496ED?logo=docker&logoColor=white)

|                              |                                                                                                                      |
| ---------------------------- | -------------------------------------------------------------------------------------------------------------------- |
| **API publicada**            | <https://priorityticket-api.onrender.com> (Swagger em [`/swagger`](https://priorityticket-api.onrender.com/swagger)) |
| **Front-end publicado**      | <https://priority-ticket-front.vercel.app>                                                                           |
| **Repositório do front-end** | [PriorityTicket-Front](https://github.com/FelipeSutter/PriorityTicket-Front)                                         |

> A API está no plano gratuito do Render: depois de 15 minutos sem acessos ela “dorme” e a primeira requisição pode levar cerca de 1 minuto.

---

## Sumário

1. [O problema e a solução](#1-o-problema-e-a-solução)
2. [Funcionalidades](#2-funcionalidades)
3. [Modelo de priorização](#3-modelo-de-priorização)
4. [Arquitetura](#4-arquitetura)
5. [Tecnologias](#5-tecnologias)
6. [Estrutura de pastas](#6-estrutura-de-pastas)
7. [Banco de dados](#7-banco-de-dados)
8. [Perfis e permissões](#8-perfis-e-permissões)
9. [Endpoints](#9-endpoints)
10. [Como executar](#10-como-executar)
11. [Configuração (variáveis de ambiente)](#11-configuração-variáveis-de-ambiente)
12. [Deploy](#12-deploy)
13. [Segurança](#13-segurança)
14. [Evoluções futuras](#14-evoluções-futuras)

---

## 1. O problema e a solução

Em muitas equipes de suporte, os chamados são atendidos **por ordem de chegada** ou por uma matriz simples de **Impacto × Urgência**. Com isso, problemas críticos podem esperar atrás de solicitações simples.

O PriorityTicket propõe uma priorização baseada em **critérios ponderados** (inspirada em ITIL, SLA e matrizes de priorização):

1. O usuário abre um chamado e dá uma **nota de 1 a 5** para cada critério (variável) cadastrado pelo administrador.
2. A API calcula, de forma **assíncrona**, um **score de 0 a 5** e classifica o chamado em **Baixa, Média, Alta ou Crítica**.
3. Analistas e administradores trabalham sobre um **ranking dinâmico**, do mais crítico para o mais simples.

## 2. Funcionalidades

| Área             | Funcionalidades                                                                                                                                                                                                                                                      |
| ---------------- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| **Autenticação** | Login com JWT (expiração configurável), cadastro público de Usuário ou Analista, troca de senha com política de senha forte.                                                                                                                                         |
| **Chamados**     | Abertura com nota por variável; priorização assíncrona em fila; ranking com filtros por status, nível e busca textual; detalhe com o cálculo de cada variável; mudança de status (o analista assume o chamado; voltar para Aberto o devolve à fila; Fechado e Cancelado são definitivos); repriorização com os pesos atuais; exclusão (Admin). |
| **Variáveis**    | CRUD de critérios de priorização (Admin), com validação de que a soma dos pesos ativos não passa de 1.00; exclusão lógica (o critério continua nos chamados antigos).                                                                                                |
| **Comentários**  | Comentários no chamado por quem pode vê-lo; edição e exclusão apenas pelo autor.                                                                                                                                                                                     |
| **Usuários**     | Perfil (nome e e-mail), listagem e exclusão (Admin), alteração de função apenas pelo Admin.                                                                                                                                                                          |
| **Dashboards**   | Volume por status e nível, tempo médio em cada status, tempo médio até o 1º atendimento e até a resolução por nível, e comparação do modelo ponderado com a matriz Impacto × Urgência (Analista/Admin), com filtro de período.                                         |
| **Histórico**    | Log de cada mudança de status com quem a fez (ou “Sistema”) e a data de início e de fim de cada status, exibido como linha do tempo no detalhe do chamado.                                                                                                            |
| **Cache**        | Cache dos chamados (ranking, detalhe e histórico) no **Redis**, com invalidação a cada alteração; sem Redis configurado, usa a memória da API. Se o Redis cair, a API continua respondendo direto do banco.                                                              |
| **Operação**     | Criação do banco e carga de exemplo automáticas na inicialização, health check, Swagger, Docker e Blueprint do Render.                                                                                                                                               |

## 3. Modelo de priorização

### Fórmula

```text
score = Σ (nota_i × peso_i)        → limitado a [0, 5] e arredondado em 2 casas
```

As variáveis iniciais (carga do script do banco) seguem o modelo proposto no TCC:

| Variável               | Peso | Escala de referência                                 |
| ---------------------- | ---- | ---------------------------------------------------- |
| Impacto                | 0.35 | 1 = apenas um usuário … 5 = empresa inteira          |
| Urgência               | 0.30 | 1 = pode esperar dias … 5 = resolver imediatamente   |
| Criticidade do serviço | 0.20 | 1 = sistema secundário … 5 = financeiro/operacional  |
| Solução alternativa    | 0.15 | 1 = existe _workaround_ … 5 = não existe alternativa |

**Exemplo:** notas Impacto 5, Urgência 4, Criticidade 3, Solução alternativa 1
→ `5×0.35 + 4×0.30 + 3×0.20 + 1×0.15 = 1.75 + 1.20 + 0.60 + 0.15 =` **3.70 → Alta**.

### Classificação

| Score       | Nível          | `PriorityLevelEnum` |
| ----------- | -------------- | ------------------- |
| —           | Não priorizado | `-1 NotPrioritized` |
| 0 a < 2     | Baixa          | `0 Low`             |
| 2 a < 3.5   | Média          | `1 Medium`          |
| 3.5 a < 4.5 | Alta           | `2 High`            |
| 4.5 a 5     | Crítica        | `3 Critical`        |

### Regras do cálculo

- Cada nota vai de **1 a 5**, e cada variável aparece uma única vez por chamado.
- Pesos entre 0 e 1 (exclusivo), com até 2 casas; a **soma dos pesos das variáveis ativas não pode passar de 1.00**.
- O peso usado fica gravado no chamado (`weight_applied`), então Σ(nota × peso aplicado) é sempre igual ao score exibido.
- A **repriorização** recalcula com os pesos atuais (ou o último peso aplicado, se a variável foi excluída).

### Ranking

1. Chamados ativos antes dos finalizados (Resolvido, Fechado, Cancelado);
2. nível de prioridade (maior primeiro);
3. score (maior primeiro);
4. data de abertura (o mais antigo primeiro, em caso de empate).

## 4. Arquitetura

Clean Architecture simplificada, com a priorização desacoplada da requisição por uma fila em memória.

```mermaid
flowchart LR
    FE["Front-end React<br/>(Vercel)"] -- "HTTPS + JWT" --> API

    subgraph API["PriorityTicket.API (.NET 8)"]
        direction TB
        C["Controllers<br/>+ FluentValidation"] --> S["Services<br/>(regras de negócio e permissões)"]
        S --> R["Repositories<br/>(Dapper, SQL parametrizado)"]
        S -- "leituras / invalidação" --> CA["ITicketCacheService<br/>(IDistributedCache)"]
        S -- "enfileira id" --> Q[["Channel&lt;Guid&gt;<br/>fila em memória"]]
        Q --> H["TicketPrioritizationHostedService<br/>(BackgroundService)"]
        H --> P["PrioritizationService<br/>score = Σ(nota × peso)"]
        H --> R
        F["ApiExceptionFilter"] -.-> C
    end

    R --> DB[("PostgreSQL<br/>schema priority_ticket")]
    CA --> RD[("Redis<br/>Render Key Value")]
```

| Camada                 | Projeto                      | Responsabilidade                                                                                                    |
| ---------------------- | ---------------------------- | ------------------------------------------------------------------------------------------------------------------- |
| Apresentação           | `PriorityTicket.API`         | Controllers, validação (FluentValidation), filtro global de exceções, JWT, CORS, Swagger, health check              |
| Aplicação              | `PriorityTicket.Application` | Services de negócio e de permissão, fila de priorização e _hosted service_                                          |
| Domínio                | `PriorityTicket.Domain`      | DTOs, entidades, enums, exceções e interfaces                                                                       |
| Infraestrutura         | `PriorityTicket.Infra`       | Repositórios Dapper, queries SQL, conexão Npgsql, JWT, hash de senha, cálculo de prioridade, inicialização do banco, cache |
| Injeção de dependência | `PriorityTicket.IoC`         | Registro de serviços, Postgres, Dapper, Swagger e cache (Redis ou memória)                                          |

### Fluxo de abertura e priorização de um chamado

```mermaid
sequenceDiagram
    autonumber
    actor U as Usuário
    participant API as API
    participant DB as PostgreSQL
    participant Q as Fila (Channel)
    participant W as HostedService

    U->>API: POST /api/Ticket (título, descrição, notas)
    API->>API: Valida variáveis ativas e Σ pesos ≤ 1.00
    API->>DB: Grava chamado (Pendente priorização) + variáveis + log
    API->>Q: Enfileira o id do chamado
    API-->>U: 201 Created (chamado ainda sem prioridade)
    Q->>W: Entrega o id
    W->>DB: Lê o chamado e os pesos atuais
    W->>W: score = Σ(nota × peso) → nível
    W->>DB: Atualiza para "Aberto" com score e nível + log
    U->>API: GET /api/Ticket (ranking)
    API-->>U: Chamado na posição correta
```

Resiliência da fila: até **3 tentativas** por chamado e, ao iniciar, a API **reenfileira** os chamados que ficaram pendentes (por exemplo, depois de uma reinicialização).

### Cache com Redis

As leituras de chamados (ranking por página/filtro/busca/usuário, detalhe e histórico) passam pelo `ITicketCacheService`, implementado sobre `IDistributedCache`: **Redis** quando `Redis__ConnectionString` está preenchida e **memória da API** quando não está.

```mermaid
flowchart LR
    R["GET /api/Ticket..."] --> C{"Está no cache<br/>(versão atual)?"}
    C -- "sim (HIT)" --> OK["Resposta"]
    C -- "não (MISS)" --> DB[("PostgreSQL")] --> S["Guarda no Redis<br/>TTL 60 s"] --> OK
    W["Qualquer alteração<br/>(status, repriorização, exclusão,<br/>usuário, variável...)"] --> V["Troca a versão<br/>priorityticket:tickets:version"]
```

- **Invalidação por versão:** toda chave leva a versão atual (`priorityticket:tickets:v{versão}:list:all:p1:s10:...`). Uma alteração troca a versão e todas as listagens, detalhes e históricos ficam obsoletos de uma vez; as chaves antigas expiram pelo TTL.
- **Permissões continuam valendo:** o cache guarda dados, não respostas; a regra de acesso roda em toda requisição. As gravações sempre leem do banco.
- **Degradação controlada:** se o Redis cair, a API registra um aviso, responde direto do banco e tenta o Redis de novo depois de 30 s. O cache é otimização, não dependência.
- Com o volume do TCC o ganho é pequeno; o Redis prepara a API para rodar em várias instâncias com o mesmo cache, o que o cache em memória não permite.

### Ciclo de vida do status

```mermaid
stateDiagram-v2
    [*] --> PendentePriorizacao: POST /Ticket
    PendentePriorizacao --> Aberto: HostedService calcula o score
    Aberto --> EmProgresso: Analista/Admin (assume)
    EmProgresso --> Aberto: devolve à fila (sem responsável)
    Aberto --> Repriorizado: POST /reprioritize
    EmProgresso --> Repriorizado: POST /reprioritize
    Repriorizado --> EmProgresso: PUT /Ticket/{id}
    EmProgresso --> Resolvido
    Resolvido --> EmProgresso: reabre
    EmProgresso --> Fechado
    Aberto --> Cancelado
    EmProgresso --> Cancelado
    Resolvido --> Fechado
    Fechado --> [*]
    Cancelado --> [*]
```

- Quem altera o status passa a ser o **analista responsável**. Voltar para **Aberto** remove o responsável, e outro analista pode assumir o chamado.
- **Fechado** e **Cancelado** são definitivos: depois deles o chamado não aceita mais alterações (`409`).
- Cada mudança fica em `tb_logs` com quem a fez (`user_id`; nulo = sistema) e pode ser consultada em `GET /api/Ticket/{id}/history`.

| Status               | Valor | Definido por                               |
| -------------------- | ----- | ------------------------------------------ |
| Pendente priorização | 0     | sistema (criação)                          |
| Aberto               | 1     | sistema (após priorizar) ou analista/admin |
| Em progresso         | 2     | analista/admin                             |
| Resolvido            | 3     | analista/admin                             |
| Fechado              | 4     | analista/admin                             |
| Cancelado            | 5     | analista/admin                             |
| Repriorizado         | 6     | sistema (repriorização)                    |

## 5. Tecnologias

| Tecnologia                                        | Uso                                              |
| ------------------------------------------------- | ------------------------------------------------ |
| .NET 8 / ASP.NET Core Web API                     | API REST                                         |
| Dapper 2.1 + Npgsql 8                             | Acesso a dados com SQL parametrizado             |
| PostgreSQL 16                                     | Banco de dados                                   |
| FluentValidation 11                               | Validação dos requests                           |
| JWT Bearer (HS256)                                | Autenticação e autorização por perfil            |
| PBKDF2-SHA256                                     | Hash de senha (10.000 iterações, salt aleatório) |
| `System.Threading.Channels` + `BackgroundService` | Fila e processamento assíncrono da priorização   |
| Redis (StackExchange.Redis + `IDistributedCache`) | Cache dos chamados (Render Key Value no deploy)  |
| Swashbuckle (Swagger / OpenAPI)                   | Documentação interativa                          |
| Docker + Render                                   | Contêiner e deploy                               |

## 6. Estrutura de pastas

```text
PriorityTicket/
├── Dockerfile                      # imagem de produção da API
├── render.yaml                     # Blueprint do Render (API + PostgreSQL + Key Value/Redis)
├── docs/images/                    # imagens deste README
├── infra/
│   └── SQL/
│       ├── create-tables-priority-ticket.sql   # schema + carga mínima (idempotente)
│       ├── migrations/001-ajustes-revisao.sql  # migração para bancos antigos
│       └── seed/seed-chamados-exemplo.sql      # carga de exemplo (33 chamados)
└── src/
    ├── PriorityTicket.sln
    ├── PriorityTicket.API/             # Controllers, Validation, Filters, Program.cs
    ├── PriorityTicket.Application/     # Services, Queues, HostedServices
    ├── PriorityTicket.Domain/          # DTOs, Entities, Enums, Exceptions, Interfaces
    ├── PriorityTicket.Infra/           # Repositories, Data (Queries, Settings), Security, Cache
    └── PriorityTicket.IoC/             # Configuration (DI, Postgres, Dapper, Swagger, Cache)
```

## 7. Banco de dados

![Diagrama entidade-relacionamento](docs/images/der.svg)

O diagrama mostra as 7 tabelas do schema `priority_ticket`, com as colunas reais, as chaves (**PK**, **FK** e **UK** = única) e, em cada relação, a cardinalidade (notação pé de galinha) e a ação ao excluir o registro pai (`CASCADE`, `SET NULL` ou `RESTRICT`).

| Tabela | Conteúdo |
| ------ | -------- |
| `tb_user` | Usuários e perfil de acesso (`role`: 0 Usuário, 1 Analista, 2 Admin) |
| `tb_ticket` | Chamados: criador, status, nível e score de prioridade e analista responsável (`user_updated_id`, pode ser nulo) |
| `tb_ticket_variables` | Nota (1 a 5) dada a cada variável no chamado e o peso aplicado no cálculo |
| `tb_variables` | Critérios de priorização e seus pesos; `deleted_at` marca a exclusão lógica |
| `tb_comments` | Comentários dos chamados |
| `tb_logs` | Histórico de status do chamado (`ended_at` = quando saiu daquele status; `user_id` = quem fez a mudança, nulo quando foi o sistema) |
| `tb_status` | Domínio dos status (ids 0 a 6, iguais ao `StatusEnum`) |

> A imagem é gerada pelo script `docs/tools/gerar-der-readme.py` do projeto do TCC.

### Regras de exclusão

| Exclusão | Efeito                                                                                                                                     |
| -------- | ------------------------------------------------------------------------------------------------------------------------------------------ |
| Usuário  | Remove os chamados que **criou** e os comentários dele; os chamados que **assumiu** ficam sem analista responsável e o histórico que ele movimentou fica sem autor (`ON DELETE SET NULL`). |
| Variável | **Exclusão lógica** (`deleted_at`): some da criação de novos chamados, libera o peso e continua nos chamados antigos.                      |
| Chamado  | Remove as variáveis, os comentários e os logs dele.                                                                                        |

### Scripts

| Script                                         | Quando usar                                                                                                                                                                              |
| ---------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `infra/SQL/create-tables-priority-ticket.sql`  | Banco novo: cria schema, tabelas, índices e a carga mínima (status 0–6, 4 variáveis do modelo e o administrador inicial). Idempotente.                                                   |
| `infra/SQL/seed/seed-chamados-exemplo.sql`     | Carga de exemplo: 13 usuários e 33 chamados cobrindo todas as combinações de status × nível, com comentários e histórico. Idempotente; aborta se a soma dos pesos ativos passar de 1.00. |
| `infra/SQL/migrations/001-ajustes-revisao.sql` | Bancos criados com a versão antiga do script.                                                                                                                                            |
| `infra/SQL/migrations/002-logs-usuario.sql`    | Acrescenta `tb_logs.user_id` (quem fez a mudança). O script principal também aplica, por ser idempotente; rodar a carga de exemplo de novo preenche o autor do histórico já gravado.        |

Os dois primeiros também podem ser executados **pela própria API** na inicialização (`Database__InitializeOnStartup` / `Database__SeedOnStartup`).

### Usuários de exemplo

| Perfil          | E-mail                                                                                      | Senha       |
| --------------- | ------------------------------------------------------------------------------------------- | ----------- |
| Admin (inicial) | `admin@priorityticket.com`                                                                  | `Admin@123` |
| Admin           | `patricia.gomes@priorityticket.com`                                                         | `Teste@123` |
| Analista        | `bruno.lima@priorityticket.com` (também `eduarda.pires`, `rafael.costa`, `juliana.martins`) | `Teste@123` |
| Usuário         | `carla.mendes@priorityticket.com` (também `diego.ferreira`, `fernanda.rocha` e outros)      | `Teste@123` |

> Troque a senha do administrador após o primeiro acesso em ambientes públicos.

## 8. Perfis e permissões

Todas as regras abaixo são validadas **na API** (nos services), não apenas no front-end.

| Ação                                      |  Usuário (0)   |  Analista (1)  |      Admin (2)       |
| ----------------------------------------- | :------------: | :------------: | :------------------: |
| Cadastro público                          |       ✔        |       ✔        |  só por outro Admin  |
| Abrir chamado                             |       ✔        |       ✔        |          ✔           |
| Ver ranking completo                      |       —        |       ✔        |          ✔           |
| Ver/comentar chamado                      | só os próprios |     todos      |        todos         |
| Alterar status / assumir chamado          |       —        |      ✔ ¹       |         ✔ ¹          |
| Repriorizar chamado                       |       —        |      ✔ ²       |         ✔ ²          |
| Ver histórico de status                   | só os próprios |     todos      |        todos         |
| Dashboards                                |       —        |       ✔        |          ✔           |
| Editar/excluir comentário                 | só os próprios | só os próprios |    só os próprios    |
| Editar nome/e-mail                        |   o próprio    |   o próprio    |   qualquer usuário   |
| Alterar função de um usuário              |       —        |       —        | ✔ (exceto a própria) |
| CRUD de variáveis                         |       —        |       —        |          ✔           |
| Listar/excluir usuários, excluir chamados |       —        |       —        |          ✔           |

¹ Não pode ser o criador do chamado; o chamado não pode estar atribuído a outro analista, aguardando priorização, Fechado nem Cancelado.
² O chamado não pode estar aguardando priorização nem finalizado (Resolvido, Fechado ou Cancelado).

## 9. Endpoints

Base: `/api`. Todas as rotas, exceto login e cadastro, exigem o cabeçalho `Authorization: Bearer <token>`.

![Swagger da API](docs/images/swagger.png)

### Visão geral

| Método   | Rota                         | Acesso                    | Descrição                                  |
| -------- | ---------------------------- | ------------------------- | ------------------------------------------ |
| `POST`   | `/Authorization/login`       | público                   | Autentica e retorna o JWT                  |
| `POST`   | `/User/register`             | público ¹                 | Cadastra Usuário ou Analista               |
| `GET`    | `/User/{id}`                 | autenticado               | Busca um usuário                           |
| `GET`    | `/User/list`                 | Admin                     | Lista os usuários                          |
| `PUT`    | `/User/{id}`                 | o próprio ou Admin        | Atualiza nome, e-mail e (Admin) função     |
| `PUT`    | `/User/change-password`      | autenticado               | Troca a senha do usuário logado            |
| `DELETE` | `/User/{id}`                 | Admin                     | Exclui um usuário                          |
| `POST`   | `/Ticket`                    | autenticado               | Abre um chamado                            |
| `GET`    | `/Ticket`                    | Analista/Admin            | Ranking completo, paginado e filtrável     |
| `GET`    | `/Ticket/user`               | autenticado               | Chamados do usuário logado                 |
| `GET`    | `/Ticket/{id}`               | criador ou Analista/Admin | Detalhe com variáveis                      |
| `PUT`    | `/Ticket/{id}`               | Analista/Admin            | Altera status e assume o chamado           |
| `POST`   | `/Ticket/{id}/reprioritize`  | Analista/Admin            | Recalcula a prioridade com os pesos atuais |
| `GET`    | `/Ticket/{id}/history`       | Criador ou Analista/Admin | Histórico de status com quem fez cada mudança |
| `GET`    | `/Dashboard/overview?days`   | Analista/Admin            | Dashboards gerais (volume e tempos)           |
| `GET`    | `/Dashboard/model-comparison?days` | Analista/Admin      | Modelo ponderado × matriz Impacto × Urgência  |
| `DELETE` | `/Ticket/{id}`               | Admin                     | Exclui um chamado                          |
| `GET`    | `/Variable/list`             | autenticado               | Lista as variáveis ativas                  |
| `GET`    | `/Variable/{id}`             | autenticado               | Busca uma variável                         |
| `POST`   | `/Variable`                  | Admin                     | Cria uma variável                          |
| `PUT`    | `/Variable/{id}`             | Admin                     | Atualiza uma variável                      |
| `DELETE` | `/Variable/{id}`             | Admin                     | Exclui (logicamente) uma variável          |
| `POST`   | `/Comment`                   | quem vê o chamado         | Comenta em um chamado                      |
| `GET`    | `/Comment/ticket/{ticketId}` | quem vê o chamado         | Comentários de um chamado                  |
| `GET`    | `/Comment/{id}`              | quem vê o chamado         | Busca um comentário                        |
| `GET`    | `/Comment`                   | Admin                     | Lista todos os comentários                 |
| `PUT`    | `/Comment/{id}`              | autor                     | Edita o próprio comentário                 |
| `DELETE` | `/Comment/{id}`              | autor                     | Exclui o próprio comentário                |
| `GET`    | `/health` (sem `/api`)       | público                   | Health check (não consulta o banco)        |

¹ Criar um **Admin** exige o token de outro Admin.

### Padrão de erros

Toda resposta de erro tem o formato `{ "message": "..." }`. Erros de validação trazem também o detalhe por campo:

```json
{
  "message": "Descrição deve ter no mínimo 10 caracteres.",
  "errors": { "Description": ["Descrição deve ter no mínimo 10 caracteres."] }
}
```

| Código | Quando                                                                                        |
| ------ | --------------------------------------------------------------------------------------------- |
| `400`  | Dados inválidos (validação, status não permitido, senha atual incorreta)                      |
| `401`  | Token ausente/expirado ou e-mail/senha inválidos                                              |
| `403`  | Sem permissão (perfil, criador assumindo o próprio chamado, comentário de outra pessoa)       |
| `404`  | Registro não encontrado                                                                       |
| `409`  | Conflito de regra (e-mail em uso, soma de pesos > 1.00, chamado em priorização, fechado/cancelado ou finalizado na repriorização) |
| `500`  | Erro inesperado (mensagem genérica; detalhes apenas no log)                                   |

### Autenticação

#### `POST /api/Authorization/login`

```json
{ "email": "bruno.lima@priorityticket.com", "password": "Teste@123" }
```

Resposta `200`:

```json
{
  "userId": "74adb308-deba-4b5b-96bc-97651f8c15cf",
  "name": "Bruno Lima",
  "email": "bruno.lima@priorityticket.com",
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "role": "Analyst",
  "expiresAt": "2026-11-25T02:43:56.5061607Z"
}
```

### Usuários

#### `POST /api/User/register`

`role`: `0` Usuário, `1` Analista (`2` Admin somente com token de Admin). Senha de 6 a 128 caracteres, com maiúscula, minúscula, número e caractere especial.

```json
{
  "name": "Felipe Sutter",
  "email": "felipe.sutter@teste.com",
  "role": 1,
  "password": "Teste@123"
}
```

Resposta `201`:

```json
{
  "id": "74adb308-deba-4b5b-96bc-97651f8c15cf",
  "name": "Felipe Sutter",
  "email": "felipe.sutter@teste.com",
  "role": 1,
  "createdAt": "2026-11-24T20:20:14.227013",
  "updatedAt": null
}
```

#### `PUT /api/User/{id}`

`role` é opcional: sem ela, a função atual é mantida. Somente o Admin altera a função (e não a própria).

```json
{ "name": "Felipe Sutter", "email": "felipe.sutter@teste.com" }
```

#### `PUT /api/User/change-password`

```json
{
  "currentPassword": "Teste@123",
  "newPassword": "Nova@1234",
  "confirmPassword": "Nova@1234"
}
```

### Chamados

#### `POST /api/Ticket`

O criador é sempre o usuário do token. Use os ids de `GET /api/Variable/list`.

```json
{
  "name": "Impressora do RH não conecta na rede",
  "description": "Desde a troca do roteador, a impressora do RH não aparece para nenhuma estação.",
  "variables": [
    { "variableId": "a3ebddac-1938-4ad5-b3f2-c1825033561c", "value": 3 },
    { "variableId": "7e419980-3d2b-4dd5-af98-23cc26d76ca1", "value": 4 }
  ]
}
```

Resposta `201`: o chamado com `status: 0` (Pendente priorização) e `priorityLevel: -1`. Em poucos instantes ele passa para `status: 1` (Aberto), já com `priorityScore` e `priorityLevel`.

#### `GET /api/Ticket` e `GET /api/Ticket/user`

| Parâmetro       | Tipo   | Descrição                                                   |
| --------------- | ------ | ----------------------------------------------------------- |
| `page`          | int    | Página (padrão 1)                                           |
| `pageSize`      | int    | Itens por página (1–100, padrão 10)                         |
| `status`        | int    | Filtra por status (0–6)                                     |
| `priorityLevel` | int    | Filtra por nível (-1–3)                                     |
| `search`        | string | Busca no título e na descrição (sem diferenciar maiúsculas) |

Exemplo: `GET /api/Ticket?page=1&pageSize=10&status=2&search=servidor`. Resposta `200` (resumida):

```json
{
  "data": [
    {
      "id": "c9a43e67-1596-14c2-070d-f216e5ba40b1",
      "name": "Servidor de produção fora do ar",
      "description": "O servidor principal de aplicação parou de responder por volta das 14h...",
      "userId": "1bbce8e4-4b6b-449c-8c4a-c34654097845",
      "userName": "Carla Mendes",
      "userEmail": "carla.mendes@priorityticket.com",
      "status": 2,
      "priorityLevel": 3,
      "priorityScore": 5.0,
      "createdAt": "2026-11-23T17:43:00",
      "updatedAt": "2026-11-24T18:08:00",
      "userUpdatedId": "74adb308-deba-4b5b-96bc-97651f8c15cf",
      "userUpdatedName": "Bruno Lima",
      "userUpdatedEmail": "bruno.lima@priorityticket.com",
      "variables": [
        {
          "id": "c2351b73-36d1-4f6f-a914-4ebb7ae6e6c4",
          "variableId": "a3ebddac-1938-4ad5-b3f2-c1825033561c",
          "variableName": "Impacto",
          "value": 5,
          "weightApplied": 0.35,
          "variableDeleted": false
        }
      ]
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalItems": 33,
  "totalPages": 4,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

#### `PUT /api/Ticket/{id}`

Quem altera passa a ser o analista responsável; com `1` (Aberto) o chamado volta à fila **sem** responsável. `status` permitido: `1` Aberto, `2` Em progresso, `3` Resolvido, `4` Fechado, `5` Cancelado. Chamados Fechados ou Cancelados respondem `409`.

```json
{
  "name": "Servidor de produção fora do ar",
  "description": "O servidor principal de aplicação parou de responder por volta das 14h.",
  "status": 2
}
```

#### `POST /api/Ticket/{id}/reprioritize`

Sem corpo. Recalcula o score com os pesos atuais, atualiza os pesos aplicados e muda o status para `6` (Repriorizado).

#### `GET /api/Ticket/{id}/history`

Lista as mudanças de status em ordem cronológica. `userId`/`userName` nulos = mudança feita pelo sistema (abertura e priorização); `endedAt` nulo = status atual.

```json
[
  { "id": "…", "ticketId": "…", "status": 0, "userId": null, "userName": null, "createdAt": "2026-11-20T09:12:00", "endedAt": "2026-11-20T09:12:01" },
  { "id": "…", "ticketId": "…", "status": 1, "userId": null, "userName": null, "createdAt": "2026-11-20T09:12:01", "endedAt": "2026-11-20T10:30:00" },
  { "id": "…", "ticketId": "…", "status": 2, "userId": "…", "userName": "Bruno Lima", "createdAt": "2026-11-20T10:30:00", "endedAt": null }
]
```

### Dashboards

Somente Analista/Admin. `days` (1 a 3650) filtra os chamados **abertos** nos últimos N dias; sem ele, todo o período. Tempos em segundos. Nada novo é gravado: tudo é calculado em SQL sobre `tb_ticket`, `tb_logs` e `tb_ticket_variables`, com cache.

#### `GET /api/Dashboard/overview?days=30`

- **Ativos** = Pendente, Aberto, Em progresso e Repriorizado; **resolvidos** = Resolvido ou Fechado.
- **Tempo em cada status** = média de `ended_at − created_at` dos registros do histórico já encerrados.
- **1º atendimento** = da abertura até a primeira entrada em Em progresso; **resolução** = até a última entrada em Resolvido (ou em Fechado), só para chamados resolvidos ou fechados. É o “SLA observado” por nível, sem metas.

```json
{
  "days": 30,
  "totalTickets": 32, "activeTickets": 21, "resolvedTickets": 7, "averageResolutionSeconds": 100037,
  "byStatus": [ { "status": 1, "total": 10 }, { "status": 2, "total": 7 } ],
  "byPriorityLevel": [ { "priorityLevel": 3, "total": 9 }, { "priorityLevel": 2, "total": 8 } ],
  "timeInStatus": [ { "status": 1, "averageSeconds": 98280, "samples": 23 } ],
  "timeByPriorityLevel": [
    { "priorityLevel": 3, "tickets": 9, "averageFirstResponseSeconds": 53460, "averageResolutionSeconds": 133200, "resolved": 2 }
  ]
}
```

#### `GET /api/Dashboard/model-comparison?days=30`

Compara o nível do modelo ponderado com o da matriz tradicional, que usa só **Impacto + Urgência**: ≥ 9 Crítica, ≥ 7 Alta, ≥ 5 Média, senão Baixa. As duas variáveis são encontradas pelo nome (sem diferenciar maiúsculas e acentos); sem elas, `available` vem `false`. `matrix[ponderado][matriz]` usa os níveis 0 (Baixa) a 3 (Crítica). O motivo de cada divergência cita as variáveis fora da matriz com nota ≥ 4 (ponderado acima) ou ≤ 2 (ponderado abaixo).

```json
{
  "days": 30, "available": true, "impactVariableName": "Impacto", "urgencyVariableName": "Urgência",
  "comparedTickets": 32, "agreementCount": 28, "agreementPercent": 87.5, "weightedHigher": 3, "weightedLower": 1,
  "matrix": [[7,0,0,0],[3,5,0,0],[0,0,7,1],[0,0,0,9]],
  "divergences": [
    { "ticketId": "…", "ticketName": "Sistema de ponto eletrônico travando", "weightedLevel": 2, "weightedScore": 3.70,
      "matrixLevel": 3, "impact": 5, "urgency": 4, "reason": "Solução alternativa 1 reduziu o score." }
  ]
}
```

### Variáveis

#### `POST /api/Variable` e `PUT /api/Variable/{id}`

```json
{
  "name": "Impacto",
  "description": "Alcance do problema na organização.",
  "weight": 0.35
}
```

Resposta (`GET /api/Variable/list`, um item):

```json
{
  "id": "a3ebddac-1938-4ad5-b3f2-c1825033561c",
  "name": "Impacto",
  "description": "Alcance do problema: de 1 (apenas um usuário) a 5 (empresa inteira).",
  "weight": 0.35,
  "createdAt": "2026-11-24T20:17:31.168288",
  "updatedAt": null
}
```

Se a soma dos pesos ativos passar de 1.00, a API responde `409` informando o peso ainda disponível.

### Comentários

#### `POST /api/Comment`

```json
{
  "content": "Olá, algum retorno sobre o chamado?",
  "ticketId": "c9a43e67-1596-14c2-070d-f216e5ba40b1"
}
```

Resposta (`GET /api/Comment/ticket/{ticketId}`, um item):

```json
{
  "id": "67b90ec5-c992-4cbb-b669-1eab0a62430f",
  "ticketId": "c9a43e67-1596-14c2-070d-f216e5ba40b1",
  "userId": "74adb308-deba-4b5b-96bc-97651f8c15cf",
  "userName": "Bruno Lima",
  "content": "Time de infraestrutura já está investigando. Identificamos pico de CPU no host.",
  "createdAt": "2026-11-23T18:43:00",
  "updatedAt": "2026-11-23T18:43:00"
}
```

#### `PUT /api/Comment/{id}`

```json
{ "content": "Atualizando: o serviço foi reiniciado." }
```

> Há exemplos prontos para executar em `src/PriorityTicket.API/PriorityTicket.API.http` (REST Client do VS Code ou Visual Studio).

## 10. Como executar

### Pré-requisitos

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [PostgreSQL 16](https://www.postgresql.org/download/) (ou Docker)

### Passo a passo (local)

1. Crie o banco e rode os scripts:

   ```powershell
   psql -U postgres -c "CREATE DATABASE priority_ticket;"
   ```

   ```powershell
   psql -U postgres -d priority_ticket -f infra/SQL/create-tables-priority-ticket.sql
   ```

   ```powershell
   psql -U postgres -d priority_ticket -f infra/SQL/seed/seed-chamados-exemplo.sql
   ```

2. Ajuste a connection string em `src/PriorityTicket.API/appsettings.Development.json`, se necessário (padrão: `localhost:5432`, usuário `postgres`).

3. Rode a API:

   ```powershell
   dotnet run --project src/PriorityTicket.API --launch-profile https
   ```

4. Acesse o Swagger em <https://localhost:7263/swagger> (perfil `http`: <http://localhost:5019/swagger>). Use **Authorize** com `Bearer <token>` obtido no login.

> No Windows, rode os scripts SQL por arquivo (`psql -f`); texto com acento passado em `psql -c` pode chegar com a codificação errada.

### Com Docker

```powershell
docker build -t priorityticket-api .
```

```powershell
docker run -p 5000:8080 -e Postgres__ConnectionString="Host=host.docker.internal;Database=priority_ticket;Username=postgres;Password=123456" -e Jwt__SecretKey="uma_chave_com_mais_de_32_caracteres_aqui" -e Cors__AllowedOrigins__0="http://localhost:8080" -e Database__InitializeOnStartup=true -e Swagger__Enabled=true priorityticket-api
```

A API fica em <http://localhost:5000> (Swagger em `/swagger`). O projeto do TCC também tem um `docker-compose.yml` que sobe banco, Redis, API e front juntos. Sem `Redis__ConnectionString`, a API usa cache em memória.

## 11. Configuração (variáveis de ambiente)

| Variável                        | Padrão                | Descrição                                                                                                                               |
| ------------------------------- | --------------------- | --------------------------------------------------------------------------------------------------------------------------------------- |
| `Postgres__ConnectionString`    | —                     | Connection string no formato Npgsql (`Host=...;Database=...`) **ou** URL (`postgresql://usuario:senha@host:5432/banco?sslmode=require`) |
| `Jwt__SecretKey`                | —                     | Chave de assinatura do JWT (mínimo de 32 caracteres)                                                                                    |
| `Jwt__TokenExpirationMinutes`   | `60`                  | Validade do token                                                                                                                       |
| `Cors__AllowedOrigins__0`       | —                     | Origem do front-end (aceita curinga de subdomínio, ex.: `https://*.vercel.app`)                                                         |
| `Database__InitializeOnStartup` | `false`               | Executa o script de criação na inicialização (idempotente)                                                                              |
| `Database__SeedOnStartup`       | `false`               | Executa a carga de exemplo na inicialização (idempotente)                                                                               |
| `Database__TimeZone`            | `America/Sao_Paulo`   | Fuso da sessão do banco (datas corretas mesmo com servidor em UTC)                                                                      |
| `Swagger__Enabled`              | `true` em Development | Exibe o Swagger em `/swagger`                                                                                                           |
| `Redis__ConnectionString`       | —                     | Redis do cache: `host:6379[,password=...]` ou URL `redis://usuario:senha@host:6379` (`rediss://` com TLS). Vazia = cache em memória    |
| `Cache__Enabled`                | `true`                | Liga/desliga o cache dos chamados                                                                                                       |
| `Cache__TtlSeconds`             | `60`                  | Tempo máximo de cada item no cache                                                                                                      |
| `Cache__RetryAfterSeconds`      | `30`                  | Depois de uma falha do Redis, por quanto tempo o cache é ignorado antes de tentar de novo                                               |
| `PORT`                          | `8080`                | Porta HTTP dentro do contêiner                                                                                                          |

Em desenvolvimento, os valores ficam em `appsettings.Development.json`.

## 12. Deploy

A API, o banco e o cache são publicados no **Render** pelo Blueprint `render.yaml`:

1. No Render: **New → Blueprint** → selecione este repositório.
2. Informe `Cors__AllowedOrigins__0` (URL do front) e `Database__SeedOnStartup` (`true` no primeiro deploy, depois `false`).
3. O Render cria o PostgreSQL 16 gratuito e o Key Value (Redis) gratuito, liga as URLs internas à API (`fromDatabase` / `fromService`) e publica o contêiner a partir do `Dockerfile`. A API cria as tabelas e carrega os dados de exemplo sozinha.

O PostgreSQL gratuito do Render **expira 30 dias após a criação**; para renová-lo, o banco é recriado antes do prazo (com a carga de exemplo ou com `pg_dump`/`pg_restore`). O Key Value gratuito não expira, mas não guarda dados em disco: se reiniciar, volta vazio e a API o preenche de novo.

## 13. Segurança

- SQL 100% parametrizado (Dapper), sem concatenação de valores.
- Senhas com PBKDF2-SHA256 (salt aleatório, comparação em tempo constante).
- JWT com validação de emissor, audiência, assinatura e expiração.
- Regras de permissão aplicadas nos services (respostas `403`), independentes do front-end.
- CORS restrito às origens configuradas; segredos fora do `appsettings.json` em produção.
- Erros `500` com mensagem genérica (sem detalhes internos).
- Contêiner executado com usuário sem privilégios.

## 14. Evoluções futuras

- Metas de SLA por nível com alerta de violação (os dashboards já mostram o tempo médio observado).
- Comparação do modelo ponderado com a matriz Impacto × Urgência.
- Message broker externo com DLQ, notificações por e-mail e integração com Microsoft Teams.
- Alteração manual de prioridade pelo analista.
