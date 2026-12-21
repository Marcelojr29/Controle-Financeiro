# Controle Financeiro API

[![CI](https://github.com/Marcelojr29/Controle-Financeiro/actions/workflows/ci.yml/badge.svg)](https://github.com/Marcelojr29/Controle-Financeiro/actions/workflows/ci.yml)

API REST para controle financeiro pessoal, desenvolvida em **.NET 10** como projeto de estudo e portfólio. Permite cadastrar contas, categorias e transações (receitas e despesas), consultar o saldo de cada conta, filtrar e paginar o histórico e gerar um resumo mensal. O acesso é protegido por autenticação **JWT** e cada usuário enxerga apenas os próprios dados.

> **Status:** Projeto concluído (v1.0.0): CRUDs, autenticação JWT, isolamento de dados por usuário, testes automatizados e CI.

## Funcionalidades

- Cadastro e login de usuários, com senha armazenada como hash e token JWT.
- **Isolamento de dados por usuário**: cada usuário acessa apenas as próprias contas, categorias e transações.
- CRUD de **contas**, **categorias** e **transações**.
- **Saldo calculado na hora** (saldo inicial + receitas − despesas), sem coluna de saldo para ficar dessincronizada.
- Listagem de transações com **filtros** (conta, categoria, tipo, período, busca por texto), **ordenação** (data ou valor) e **paginação**.
- **Resumo mensal**: total de receitas, total de despesas, resultado do mês e total por categoria.
- Erros padronizados no formato **ProblemDetails** (RFC 9457).
- Logs estruturados com **Serilog** (console legível e arquivo em JSON).
- Health checks (`/health/live` e `/health/ready`) e CORS configurável por ambiente.
- **24 testes de integração** rodando em CI a cada push e pull request.

## Tecnologias

| Área | Tecnologia |
|---|---|
| Plataforma | .NET 10, ASP.NET Core (Controllers) |
| Banco de dados | SQL Server (LocalDB em desenvolvimento) com Entity Framework Core 10 e Migrations |
| Autenticação | JWT Bearer, `PasswordHasher` (PBKDF2) |
| Configuração | Options pattern com validação na inicialização, `user-secrets` |
| Logs | Serilog (console + arquivo JSON com rotação diária) |
| Documentação | OpenAPI nativo + Scalar |
| Testes | xUnit, `WebApplicationFactory`, SQL Server real |
| CI | GitHub Actions (SQL Server em container) |

## Arquitetura

Fluxo de uma requisição: `Controller → Service → DbContext`.

```
ControleFinanceiro.Api/
├── Controllers/      # Camada HTTP: recebe e responde, sem regra de negócio
├── Services/         # Regras de negócio (um serviço por área) e usuário atual
├── Dtos/             # Contratos de entrada e saída da API
├── Domain/           # Entidades e enums
├── Data/             # AppDbContext (com filtros globais) e seed de desenvolvimento
├── Migrations/       # Histórico do schema (EF Core)
├── Handlers/         # GlobalExceptionHandler (exceções de negócio -> HTTP)
├── Exceptions/       # NotFound, Conflict, BusinessRule, Unauthorized
├── HealthChecks/     # Verificação do banco
├── Settings/         # Options tipadas (JwtOptions)
├── Extensions/       # Helpers (ex.: obter o id do usuário no token)
└── Infrastructure/   # Esquema Bearer no documento OpenAPI
```

Os testes ficam em `ControleFinanceiro.Tests/`, um projeto separado na mesma solution (`ControleFinanceiro.slnx`).

Decisões que valem destaque:

- **DTOs separados das entidades**, para não expor o modelo do banco nem aceitar campos indevidos.
- **Saldo calculado, nunca armazenado**: saldo = saldo inicial + receitas − despesas, calculado na própria consulta. Não há como "dessincronizar".
- **Exceções de negócio + handler global**: os services lançam `NotFoundException`, `ConflictException`, `BusinessRuleException` ou `UnauthorizedException`, e um único handler converte em 404, 409, 422 e 401.
- **Regra de saldo verificada dentro de uma transação de banco**: a operação é aplicada, o saldo das contas afetadas é conferido e, se ficar negativo, tudo é desfeito. A mesma regra cobre criar, editar e excluir (inclusive excluir uma receita).
- **Isolamento por usuário com filtro global do EF Core**: o `AppDbContext` aplica o filtro do usuário autenticado em contas, categorias e transações, então nenhuma consulta esquece de filtrar. Recursos de outro usuário respondem **404, não 403**, para não revelar que existem.
- **Secure by default**: `MapControllers().RequireAuthorization()` protege todos os controllers, e só `register` e `login` são marcados como anônimos.
- **Segredo fora do repositório**: a chave do JWT vem do `user-secrets` (desenvolvimento) ou de variável de ambiente (produção). Se faltar ou for curta demais, a API não sobe.
- **Testes com banco real**: SQL Server em vez de InMemory ou SQLite, porque a regra de saldo depende de transações explícitas e de `Sum` sobre `decimal`.

## Regras de negócio

- Cada usuário acessa **apenas as próprias** contas, categorias e transações. Recursos de outro usuário respondem 404.
- O saldo de uma conta nunca fica negativo: criar, editar ou excluir uma transação que o negativasse é recusado (422).
- Não é possível excluir uma conta ou categoria que já possui transações (409).
- O nome da categoria é único **por usuário**, sem diferenciar maiúsculas de minúsculas (409).
- O e-mail do usuário é único (409). A senha exige de 8 a 100 caracteres, com letras e números.
- O saldo inicial da conta só é definido na criação.
- Transações só podem referenciar contas e categorias **existentes e do próprio usuário** (422).

## Endpoints

Todos exigem `Authorization: Bearer <token>`, exceto os marcados como públicos.

| Método | Rota | Descrição |
|---|---|---|
| POST | `/api/auth/register` | Cadastra um usuário e já devolve o token (público) |
| POST | `/api/auth/login` | Autentica e devolve o token (público) |
| GET | `/api/auth/me` | Dados do usuário autenticado |
| GET, POST | `/api/categories` | Lista e cria categorias |
| GET, PUT, DELETE | `/api/categories/{id}` | Consulta, renomeia e exclui |
| GET, POST | `/api/accounts` | Lista e cria contas (com `currentBalance`) |
| GET, PUT, DELETE | `/api/accounts/{id}` | Consulta, renomeia e exclui |
| GET, POST | `/api/transactions` | Lista (com filtros e paginação) e cria |
| GET, PUT, DELETE | `/api/transactions/{id}` | Consulta, atualiza e exclui |
| GET | `/api/reports/monthly-summary` | Resumo mensal por categoria |
| GET | `/health/live`, `/health/ready` | Saúde da API e do banco (públicos) |

**Parâmetros de `GET /api/transactions`:** `accountId`, `categoryId`, `type` (`Income` ou `Expense`), `startDate`, `endDate` (`yyyy-MM-dd`), `search`, `sortBy` (`Date` ou `Amount`), `descending` (padrão `true`), `page` (padrão 1) e `pageSize` (1 a 100, padrão 20).

**Parâmetros de `GET /api/reports/monthly-summary`:** `year`, `month` e, opcionalmente, `accountId`.

### Formato dos erros

| Status | Quando |
|---|---|
| 400 | Dados inválidos (validação) |
| 401 | Sem token, token inválido/expirado ou credenciais erradas |
| 404 | Recurso não encontrado (ou pertencente a outro usuário) |
| 409 | Conflito (duplicidade ou exclusão bloqueada) |
| 422 | Regra de negócio violada (por exemplo, saldo negativo) |

## Como rodar localmente

**Pré-requisitos:** [.NET 10 SDK](https://dotnet.microsoft.com/download), SQL Server LocalDB (vem com o Visual Studio, só Windows) e a ferramenta do EF Core:

```bash
dotnet tool install --global dotnet-ef
```

**1. Clone o repositório**

```bash
git clone https://github.com/Marcelojr29/Controle-Financeiro.git
cd Controle-Financeiro/ControleFinanceiro.Api
```

**2. Configure a chave do JWT** (o segredo não vem no repositório; use uma chave aleatória de pelo menos 32 caracteres):

```bash
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)"
```

**3. Crie o banco**

```bash
dotnet ef database update
```

**4. Execute**

```bash
dotnet run
```

A API sobe em `http://localhost:5027` (perfil `http`). Em desenvolvimento, na primeira execução ela cria o usuário `demo@exemplo.com` (senha `Senha1234`) com uma conta de teste e 60 transações.

- Documentação interativa: `http://localhost:5027/scalar`
- Health check: `http://localhost:5027/health/ready`

**5. Teste**

Abra o arquivo [`ControleFinanceiro.Api.http`](ControleFinanceiro.Api/ControleFinanceiro.Api.http) no Visual Studio ou no VS Code (extensão REST Client). Ele cobre cadastro, login, CRUDs, filtros, resumo mensal e os casos de erro. No Scalar, faça login em `/api/auth/login` e cole o `accessToken` no campo de autenticação.

## Configuração

| Chave | Descrição | Onde fica |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | Conexão com o SQL Server | `appsettings.json` |
| `Jwt:Key` | **Segredo** de assinatura (mín. 32 caracteres) | `user-secrets` ou variável `Jwt__Key` |
| `Jwt:Issuer`, `Jwt:Audience` | Emissor e público do token | `appsettings.json` |
| `Jwt:ExpirationMinutes` | Validade do token (1 a 1440) | `appsettings.json` |
| `Cors:AllowedOrigins` | Origens permitidas (front-end) | `appsettings.{Ambiente}.json` |
| `Serilog` | Níveis e destinos dos logs (arquivos em `logs/`) | `appsettings.json` |

## Testes

Testes de integração (xUnit + `WebApplicationFactory`) contra um SQL Server real. O banco de teste é recriado a cada execução com as migrations, e cada teste cria os próprios usuários, então eles não interferem entre si.

```bash
dotnet test ControleFinanceiro.slnx
```

O que está coberto:

- **Isolamento entre usuários:** listagens vazias para um usuário novo, 404 ao acessar, alterar ou excluir contas e transações de outro usuário, 422 ao referenciar conta ou categoria alheia e resumo mensal sem vazamento.
- **Regras de saldo:** cálculo do saldo, recusa de despesa maior que o saldo e de exclusão de receita que o negativaria, sempre com rollback.
- **Integridade:** 409 ao excluir conta ou categoria com transações e ao repetir nome de categoria.
- **Segurança:** 401 sem token, login com senha errada e health checks públicos.

Configuração do banco de teste:

- **Windows:** usa o SQL Server LocalDB por padrão (`ControleFinanceiroTests`).
- **Outros ambientes:** defina `TEST_DB_CONNECTION` apontando para um SQL Server. O nome do banco precisa conter `Test` (trava de segurança contra apagar o banco errado).
- **CI:** o GitHub Actions roda os mesmos testes contra um SQL Server em container.

## Próximos passos

- [ ] Limitar tentativas de login (rate limiting).
- [ ] Refresh tokens.
- [ ] Dockerfile e deploy.

## Licença

Distribuído sob a licença MIT. Veja o arquivo [LICENSE](LICENSE).

## Autor

Marcelo Borges de Oliveira Junior — [github.com/Marcelojr29](https://github.com/Marcelojr29)