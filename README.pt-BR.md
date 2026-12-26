# AcudeMonitor

![CI](https://github.com/Hernandessn/AcudeMonitor/actions/workflows/ci.yml/badge.svg)

[English](README.md) | **Português (Brasil)**

Conhecer o relevo do fundo de um açude e acompanhar o assoreamento e a qualidade da água
ao longo do tempo é caro com barco tripulado e equipamento profissional. O AcudeMonitor é
o backend de um barco autônomo pequeno e barato que repete o levantamento ao longo do
tempo: recebe as medições do barco (profundidade, temperatura, turbidez), guarda e
devolve os dados. Por enquanto, o barco é simulado.

**Destaques técnicos**

- Ingestão de lotes idempotente: um barco que perdeu o sinal pode reenviar com segurança
- Retry em escritas concorrentes, provado por testes de integração que forçam a corrida
- Paginação por cursor (keyset) apoiada em índice composto
- Testes de integração contra MySQL real (Testcontainers), nunca SQLite ou in-memory
- Clean Architecture, CQRS, JWT com papéis, erros em ProblemDetails

```mermaid
flowchart LR
    B[Barco / Simulador] -->|HTTP + JWT| A[API .NET 10]
    A --> D[(MySQL)]
    W[Dashboard React] -.planejado.-> A
    M[Servidor MCP + agente de IA] -.planejado.-> A
```

Quer ir direto ao código? Comece em `src/AcudeMonitor.Domain/Entities/Survey.cs`.

## Status

API completa (escrita e leitura). 284 testes, incluindo testes de integração com MySQL
real. O simulador é o próximo passo; o hardware está pausado: o software vem primeiro,
com dados simulados.

## Decisões de design

### Ingestão idempotente de medições

O `Id` da medição é gerado pelo cliente. O barco pode reenviar um lote até receber a
confirmação, então o mesmo lote pode chegar mais de uma vez.

- O `Survey` ignora ids que já possui; o primeiro conteúdo recebido para um id vence.
- O resultado informa `Accepted` e `AlreadyExisted`.
- Ids repetidos dentro do mesmo lote contam como já existentes.
- Um lote enviado depois de o levantamento ser concluído é rejeitado.

### Chave composta

A medição usa a chave primária `(SurveyId, Id)`. O mesmo id pode existir em dois
levantamentos diferentes, mas nunca duas vezes no mesmo. `SurveyId` é uma propriedade
sombra. A escrita sempre passa pelo `Survey`, que aplica as regras de domínio.

### Lado da leitura

A leitura não passa pelo agregado `Survey`: carregar todas as medições só para mostrar
uma página seria O(n). O `SurveyReadService` (Infrastructure) consulta
`Set<Measurement>()` direto, com `AsNoTracking()`. Nada lido assim é salvo de volta.

A paginação é por cursor (keyset), não por offset:

- A ordem é `(MeasuredAt, Id)` e a próxima página começa depois da última linha devolvida.
  O custo por página não cresce com o número da página.
- O índice composto `IX_Measurements_SurveyId_MeasuredAt_Id` atende a consulta. O
  `EXPLAIN` com volume pequeno mostrou range scan e nenhum filesort; precisa ser
  conferido de novo com volume realista.
- O serviço busca `pageSize + 1` linhas para saber se há próxima página. Uma última
  página exatamente cheia não tem `nextCursor`.
- O cursor é opaco e versionado (`v1`), então o formato pode mudar sem quebrar o contrato.

### Concorrência e retry

Duas requisições simultâneas podem carregar o mesmo levantamento antes de qualquer uma
salvar. As duas tentam inserir os mesmos ids, e o banco rejeita a segunda com o erro 1062
do MySQL.

1. O `UnitOfWork` traduz o erro 1062 em `DuplicateKeyException` (camada Application).
2. O handler de `ReceiveMeasurements` captura, recarrega o levantamento e decide de novo.
   O domínio então informa os ids como `AlreadyExisted`.
3. São no máximo 3 tentativas. Se todas falharem, a API responde `409` e o cliente
   reenvia; o reenvio é idempotente.

Isso é coberto por testes de integração que forçam a corrida. Sem o retry, eles falham.
Após a exceção, o `UnitOfWork` limpa o `ChangeTracker` do EF Core, senão as medições
que falharam continuariam como `Added` e seriam inseridas de novo.

### Autenticação

Duas identidades fixas (`admin`, `device`) vêm da configuração. O login compara hashes
SHA-256 dos segredos em tempo constante, e usuários desconhecidos passam pela mesma
comparação, então a resposta não revela o que estava errado. O token é validado quanto a
emissor, audiência, assinatura, validade e algoritmo (só HS256). Uma política de fallback
exige usuário autenticado em todo endpoint, exceto os marcados como anônimos.

### Detalhes de persistência

- Datas ficam em UTC em `datetime(6)`. O MySQL não guarda o offset original: o instante
  é preservado, o offset não.
- `Outline` e `Position` ficam em JSON. Dados inválidos no banco falham na leitura com
  `DomainException`.
- `Survey` → `Reservoir` usa `Restrict`; `Survey` → `Measurement` usa `Cascade`.
- A versão do MySQL é fixada só no Docker e na fixture dos testes.

## Arquitetura

Clean Architecture:

- **Domain**: entidades e value objects (`Reservoir`, `Survey`, `Measurement`, `Coordinate`, `Depth`).
- **Application**: CQRS com MediatR e FluentValidation.
- **Infrastructure**: EF Core + MySQL (provider `MySql.EntityFrameworkCore` da Oracle).
- **Api**: controllers ASP.NET Core, JWT, autorização por papéis, erros em ProblemDetails,
  OpenAPI (só em Development).
- **Mcp, Simulator**: planejados.

A Infrastructure referencia só a Application. Domain e Application não têm pacotes do EF Core.

## Como rodar

Início rápido (detalhes abaixo): subir o banco, configurar os segredos, rodar a API.

```powershell
Copy-Item .env.example .env && docker compose up -d
# configure os User Secrets (veja "Configuração da API")
dotnet run --project .\src\AcudeMonitor.Api
```

### Banco de dados

```powershell
Copy-Item .env.example .env   # depois edite os valores
docker compose up -d
docker compose ps             # espere ficar "healthy"
```

A imagem do MySQL é fixada (`mysql:8.4.13`) no `docker-compose.yml` e deve ficar igual à
de `MySqlFixture.cs`. Nunca use `latest`. O `.env` é ignorado pelo Git; nunca o commite.

O banco é publicado só em `127.0.0.1`, na porta `MYSQL_HOST_PORT` (padrão `3306`). Use
`127.0.0.1`, não `localhost`, na connection string. Se outro MySQL já usa a 3306 (por
exemplo um serviço do Windows), não o pare: defina `MYSQL_HOST_PORT=3307` no `.env`.

**Nunca rode `docker compose down -v`**: ele apaga o volume com os dados.

### Configuração da API

A API se recusa a iniciar se as configurações de segurança faltarem ou forem fracas. Os
segredos não ficam no repositório; em desenvolvimento use
[User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets):

```powershell
$api = ".\src\AcudeMonitor.Api"
function NewSecret { [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(32)) }

# A porta deve ser a mesma de MYSQL_HOST_PORT
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1;Port=3306;Database=...;User=...;Password=..." --project $api
dotnet user-secrets set "Jwt:Key" (NewSecret) --project $api
dotnet user-secrets set "Authentication:Admin:Username" "<usuario admin>" --project $api
dotnet user-secrets set "Authentication:Admin:Secret" (NewSecret) --project $api
dotnet user-secrets set "Authentication:Device:Username" "<usuario device>" --project $api
dotnet user-secrets set "Authentication:Device:Secret" (NewSecret) --project $api
```

### Executar

```powershell
dotnet run --project .\src\AcudeMonitor.Api
```

A API escuta em `http://localhost:5260` no perfil `Development`. Só em `Development`, o
documento OpenAPI fica em `/openapi/v1.json` e a interface Scalar em `/scalar/v1`.

### Migrations

A factory de design-time lê a connection string do ambiente. Defina só para a sessão
atual e remova depois (comandos completos no [README em inglês](README.md#migrations)).

## API

Todo endpoint exige JWT, exceto `POST /api/auth/token` e `GET /health`.

| Método e rota | Papéis | Sucesso |
|---|---|---|
| `POST /api/auth/token` | anônimo | `200` com `token` e `expirationInSeconds` |
| `GET /health` | anônimo | `200` |
| `POST /api/reservoirs` | `admin` | `201` |
| `GET /api/reservoirs/{id}` | `admin` | `200` com o reservatório e o contorno |
| `POST /api/surveys` | `admin` | `201` |
| `GET /api/surveys/{id}` | `admin` | `200` com status, datas e `measurementCount` |
| `POST /api/surveys/{id}/measurements` | `admin`, `device` | `200` com `accepted` e `alreadyExisted` |
| `GET /api/surveys/{id}/measurements` | `admin` | `200` com `items` e `nextCursor` (paginado) |
| `POST /api/surveys/{id}/complete` | `admin` | `200` |

- `admin` cria reservatórios, inicia e conclui levantamentos e lê tudo.
- `device` (o barco) só envia medições; não lê.
- Ainda não há papel somente leitura. Um papel `viewer` está planejado junto com o dashboard.

Corpos de requisição, paginação, semântica e tabela de erros estão no
[README em inglês](README.md#api). Pontos principais:

- Reenviar o mesmo lote é seguro: os ids voltam em `alreadyExisted`.
- Enviar o mesmo lote ao mesmo tempo devolve `200` ou `409`, nunca `500`, e nunca duplica.
  Em caso de `409`, reenvie.
- `completedAt` vem do cliente (momento em que o barco terminou de coletar), pode estar
  no máximo 5 minutos no futuro e não pode ser anterior à última medição.
- Um levantamento não pode ser concluído sem medições.
- Erros usam ProblemDetails: `title` em inglês (estável), `detail` e mensagens de campo
  em português, sem nunca expor o texto de exceções internas.

## Testes

```powershell
dotnet test --configuration Release
```

- Os testes de Domain e Application são rápidos e não precisam de nada além do .NET.
- Os testes de Infrastructure e Api são de integração e sobem um MySQL real com
  Testcontainers, então **o Docker precisa estar rodando**. SQLite e in-memory não são
  usados de propósito: não provam unicidade de chave, chaves estrangeiras nem a ordenação
  da paginação.
- Os testes de API rodam a aplicação inteira em memória (`WebApplicationFactory`), com
  chaves e credenciais próprias, sem tocar no banco de desenvolvimento.
- Os testes importantes foram provados por mutação: a regra foi quebrada de propósito e
  o teste foi visto falhando antes de ser restaurado (retry, `ChangeTracker.Clear()`,
  cascade e a cláusula de desempate do cursor).

## Limitações conhecidas

- `SurveyRepository.GetByIdAsync` carrega todas as medições do levantamento (O(n) por
  lote de escrita). É necessário para a idempotência; a leitura usa o serviço próprio.
- Só `admin` lê. Não existe papel `viewer` ainda, e `device` não lê.
- Ler um levantamento em andamento não é um snapshot: uma medição atrasada, com
  `measuredAt` anterior ao ponto que o leitor já passou, escapa dele.
- `ThenBy(Id)` na consulta de leitura não é provado pelos testes (o índice já ordena os
  empates). A cláusula de desempate do cursor é coberta.
- A paginação assume que a ordenação de `char(36)` minúsculo no MySQL é igual ao
  `Guid.CompareTo` do .NET. Há teste, mas mudar collation ou provider pode quebrar.
- O `Location` é uma URL absoluta montada a partir do host da requisição; atrás de proxy
  exige cabeçalhos encaminhados.
- O `UnitOfWork` referencia `MySql.Data` (driver), vindo de forma transitiva pelo provider.
- `Microsoft.Bcl.Cryptography` está fixado em 10.0.16 por causa do GHSA-jhxf-6qff-p2jg.
- O limite de 100 caracteres do nome do `Reservoir` está no validator e no banco, não no
  construtor do domínio.
- Autenticação pensada para poucos clientes fixos: sem refresh token, sem limite de
  tentativas de login e sem revogação de token.
- Segredos com SHA-256 simples: aceitável só porque as credenciais são longas, aleatórias
  e fixas. Não serve para senhas de usuários.
- Sem token de concorrência em `Complete` e `ReceiveMeasurements`: um lote que chega junto
  com a conclusão pode ser aceito ou rejeitado conforme o momento.
- `AllowedHosts` é `*` e o redirecionamento HTTPS precisa de porta configurada; atrás de
  proxy, ambos devem ser revisados.
- `Reservoir.Contains` e `IsSuspect` (medições fora do contorno) ainda não existem.

## Licenças

- **MediatR** é usado sob a Lucky Penny Community License. Uma chave só é exigida em
  produção; sem ela, a biblioteca registra um aviso e continua funcionando. Antes de
  qualquer uso em produção, confirme a elegibilidade do projeto ou troque o despachante.
- O provider `MySql.EntityFrameworkCore` da Oracle usa
  `GPL-2.0-only WITH Universal-FOSS-exception-1.0`. Revise os termos antes de qualquer
  distribuição comercial.

## Roadmap

- [x] Domain + testes
- [x] Application (MediatR)
- [x] Infrastructure (EF Core + MySQL + Docker)
- [x] API (JWT, papéis, erros, OpenAPI, testes de integração, leitura)
- [ ] Simulador (açude falso de volume conhecido, ruído, perda de sinal, animação no terminal)
- [ ] Volume (IDW) e mapa
- [ ] Dashboard React (com papel `viewer` somente leitura)
- [ ] Servidor MCP e agente
- [ ] Dados reais (Arduino → API)
- [ ] Hardware do barco (pausado; depende de autorização e orçamento)

## Aviso

Dados de qualidade da água de sensores caseiros indicam tendências e não comprovam
poluição. O projeto fala em "indicadores" e os compara com dados oficiais.