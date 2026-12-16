# Controle Financeiro API

API REST para controle financeiro pessoal, desenvolvida em **.NET 10** como projeto de estudo e portfólio. Permite cadastrar contas, categorias e transações (receitas e despesas), consultar o saldo de cada conta, filtrar e paginar o histórico e gerar um resumo mensal. O acesso é protegido por autenticação **JWT**.

> **Status:** em desenvolvimento. Veja os [próximos passos](#próximos-passos).

## Funcionalidades

- Cadastro e login de usuários, com senha armazenada como hash e token JWT.
- CRUD de **contas**, **categorias** e **transações**.
- **Saldo calculado na hora** (saldo inicial + receitas − despesas), sem coluna de saldo para ficar dessincronizada.
- Listagem de transações com **filtros** (conta, categoria, tipo, período, busca por texto), **ordenação** (data ou valor) e **paginação**.
- **Resumo mensal**: total de receitas, total de despesas, resultado do mês e total por categoria.
- Erros padronizados no formato **ProblemDetails** (RFC 9457).
- Logs estruturados com **Serilog** (console legível e arquivo em JSON).
- Health checks (`/health/live` e `/health/ready`) e CORS configurável por ambiente.

## Tecnologias

| Área | Tecnologia |
|---|---|
| Plataforma | .NET 10, ASP.NET Core (Controllers) |
| Banco de dados | SQL Server (LocalDB em desenvolvimento) com Entity Framework Core 10 e Migrations |
| Autenticação | JWT Bearer, `PasswordHasher` (PBKDF2) |
| Configuração | Options pattern com validação na inicialização, `user-secrets` |
| Logs | Serilog (console + arquivo JSON com rotação diária) |
| Documentação | OpenAPI nativo + Scalar |

## Arquitetura

Fluxo de uma requisição: `Controller → Service → DbContext`.

```
ControleFinanceiro.Api/
├── Controllers/      # Camada HTTP: recebe e responde, sem regra de negócio
├── Services/         # Regras de negócio (um serviço por área)
├── Dtos/             # Contratos de entrada e saída da API
├── Domain/           # Entidades e enums
├── Data/             # AppDbContext e seed de desenvolvimento
├── Migrations/       # Histórico do schema (EF Core)
├── Handlers/         # GlobalExceptionHandler (exceções de negócio -> HTTP)
├── Exceptions/       # NotFound, Conflict, BusinessRule, Unauthorized
├── HealthChecks/     # Verificação do banco
├── Settings/         # Options tipadas (JwtOptions)
├── Extensions/       # Helpers (ex.: obter o id do usuário no token)
└── Infrastructure/   # Esquema Bearer no documento OpenAPI
```

Decisões que valem destaque:

- **DTOs separados das entidades**, para não expor o modelo do banco nem aceitar campos indevidos.
- **Exceções de negócio + handler global**: os services lançam `NotFoundException`, `ConflictException`, `BusinessRuleException` ou `UnauthorizedException`, e um único handler converte em 404, 409, 422 e 401.
- **Regra de saldo verificada dentro de uma transação de banco**: a operação é aplicada, o saldo das contas afetadas é conferido e, se ficar negativo, tudo é desfeito. A mesma regra cobre criar, editar e excluir.
- **Secure by default**: `MapControllers().RequireAuthorization()` protege todos os controllers, e só `register` e `login` são marcados como anônimos.
- **Segredo fora do repositório**: a chave do JWT vem do `user-secrets` (desenvolvimento) ou de variável de ambiente (produção). Se faltar ou for curta demais, a API não sobe.

## Regras de negócio

- O saldo de uma conta nunca fica negativo: criar, editar ou excluir uma transação que o negativasse é recusado (422).
- Não é possível excluir uma conta ou categoria que já possui transações (409).
- O nome da categoria é único, sem diferenciar maiúsculas de minúsculas (409).
- O e-mail do usuário é único (409). A senha exige de 8 a 100 caracteres, com letras e números.
- O saldo inicial da conta só é definido na criação.
- Transações só podem referenciar contas e categorias existentes (422).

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
| 404 | Recurso não encontrado |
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

A API sobe em `http://localhost:5027` (perfil `http`). Em desenvolvimento, ela também popula uma conta de teste com 60 transações na primeira execução.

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

## Próximos passos

- [ ] Isolar os dados por usuário. **Hoje qualquer usuário autenticado enxerga todas as contas, categorias e transações.**
- [ ] Testes automatizados (xUnit) para as regras de negócio e os endpoints.
- [ ] Pipeline de CI no GitHub Actions (build e testes).
- [ ] Limitar tentativas de login (rate limiting).

## Autor

Marcelo Borges de Oliveira Junior — [github.com/Marcelojr29](https://github.com/Marcelojr29)