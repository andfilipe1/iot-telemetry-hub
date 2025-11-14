## IoT Telemetry Hub — .NET 8

Solução de referência para ingestão de telemetria IoT, processamento near-real-time, persistência e API REST somente leitura com consultas históricas.

### Decisões principais
- Datastore: MongoDB (raw) + PostgreSQL (agregados)
- Mensageria: RabbitMQ
- Outcome implementado: API REST read-only (Outcome 2). Rotas de alertas existem, mas sem regra ativa por enquanto.

### Arquitetura (alto nível)
- API (`TelemetryHub.Api`): endpoints de leitura (devices, raw telemetry, current aggregates, rollups, alerts) e health check.
- Worker (`TelemetryHub.Worker`): consumidor do RabbitMQ; persiste raw no Mongo e mantém agregados no Postgres.
- Domain (`TelemetryHub.Domain`): modelos, contratos (ports) e utilitários (paginação, janelas de tempo).
- Infrastructure (`TelemetryHub.Infrastructure`): adapters e repositórios (MongoDB, PostgreSQL, InMemory).
- Seeds (`TelemetryHub.Seed`): console app para inicializar devices no PostgreSQL.

### Pré-requisitos
- Docker + Docker Compose
- .NET SDK 8.x (para rodar a API/Worker localmente)

### Subir dependências com Docker
Crie um arquivo `.env` (opcional). O `docker-compose.yml` já possui defaults.

Com Docker Desktop aberto:

```bash
docker compose up -d
```

Serviços expostos (defaults):
- MongoDB: `localhost:27017` (Mongo Express: `http://localhost:8081`)
- PostgreSQL: `localhost:5432` (pgAdmin: `http://localhost:5050`)
- RabbitMQ: `localhost:5672` (Management UI: `http://localhost:15672`)

Variáveis suportadas (exemplos para `.env`):
- Mongo: `MONGO_PORT`, `MONGO_INITDB_ROOT_USERNAME`, `MONGO_INITDB_ROOT_PASSWORD`, `MONGO_EXPRESS_PORT`
- Postgres: `POSTGRES_PORT`, `POSTGRES_USER`, `POSTGRES_PASSWORD`, `POSTGRES_DB`, `PGADMIN_PORT`, `PGADMIN_DEFAULT_EMAIL`, `PGADMIN_DEFAULT_PASSWORD`
- RabbitMQ: `RABBITMQ_PORT`, `RABBITMQ_MANAGEMENT_PORT`, `RABBITMQ_DEFAULT_USER`, `RABBITMQ_DEFAULT_PASS`

### Rodando a API

```bash
dotnet build
dotnet run --project src/TelemetryHub.Api
```

URLs úteis (porta pode variar conforme o Kestrel):
- Swagger/OpenAPI: `http://localhost:5197/swagger`
- Health: `http://localhost:5197/health`

### Executando o Worker (ingestão + agregação)

```bash
dotnet run --project src/TelemetryHub.Worker
```

- Fila consumida: `telemetry.raw` (RabbitMQ)
- Persistência raw: MongoDB (`database=telemetryhub`, `collection=raw`)
- Agregados: PostgreSQL (`current_metrics`, `rollup_buckets`), com rollup horário

Formato da mensagem (JSON) esperado na fila:
```json
{
  "eventId": "optional-string-guid-like",
  "deviceId": "device-001",
  "metric": "temperature",
  "timestamp": "2025-01-01T10:00:00Z",
  "value": 23.4
}
```

Como publicar rapidamente pela UI do RabbitMQ:
- Acesse `http://localhost:15672` (guest/guest) → Queues → `telemetry.raw` → Publish message
- Content type: `application/json`
- Payload: use o JSON acima.

### Endpoints (v1)
- `GET /v1/devices`
- `GET /v1/devices/{id}`
- `GET /v1/devices/{id}/telemetry/{metric}?start&end&page&pageSize`
- `GET /v1/devices/{id}/aggregates/current`
- `GET /v1/devices/{id}/aggregates/{metric}/history?start&end&bucket=hour|day`
- `GET /v1/devices/{id}/alerts?start&end&severity&page&pageSize`

Observações:
- A consulta de histórico retorna buckets ordenados (hora/dia) quando disponíveis.
- A API usa repositórios reais (MongoDB/PostgreSQL) quando as connection strings estão configuradas no `appsettings.json`.
- Se as connection strings não estiverem configuradas, a API usa repositórios InMemory (fallback para desenvolvimento).

### Seeds (Dispositivos)

```bash
dotnet run --project src/TelemetryHub.Seed
```

Isso cria 5 dispositivos de exemplo no PostgreSQL.

### Fluxo end-to-end (rápido)
1) Suba dependências: `docker compose up -d`
2) Execute seeds: `dotnet run --project src/TelemetryHub.Seed`
3) Rode o Worker: `dotnet run --project src/TelemetryHub.Worker`
4) Publique 2-3 mensagens na fila `telemetry.raw` (UI do RabbitMQ)
5) Rode a API: `dotnet run --project src/TelemetryHub.Api`
6) Consulte no Swagger:
   - `/v1/devices` para listar dispositivos
   - `/v1/devices/{id}/telemetry/{metric}` para ver raw
   - `/v1/devices/{id}/aggregates/current` para valor atual
   - `/v1/devices/{id}/aggregates/{metric}/history?bucket=hour` para rollups

### Estrutura do repositório
```
src/
  TelemetryHub.Api/           # API read-only + health
  TelemetryHub.Worker/        # Worker para ingest/rollups (RabbitMQ -> Mongo/Postgres)
  TelemetryHub.Domain/        # Domínio, contratos (ports), comuns
  TelemetryHub.Infrastructure/ # Repositórios/adapters (MongoDB, PostgreSQL, InMemory)
  TelemetryHub.Seed/          # Seeds iniciais (devices)
docs/                          # Documentação (architecture, decisions, runbook, api-contract)
docker-compose.yml            # Mongo, Postgres, RabbitMQ e UIs
TelemetryHub.sln
```

### Documentação

Documentação completa disponível em `docs/`:
- `docs/architecture.md` - Arquitetura e componentes
- `docs/decisions.md` - Decisões de arquitetura e justificativas
- `docs/runbook.md` - Como executar, publicar telemetria e consultar dados
- `docs/api-contract.md` - Contrato da API (endpoints, modelos, exemplos)
- `docs/ai-usage.md` - Uso de ferramentas de IA durante o desenvolvimento
- `docs/STATUS.md` - Status do desafio (o que foi implementado)

### Observabilidade e confiabilidade
- Health checks expostos em `/health`
- Logs estruturados via ILogger do .NET
- Estratégia de at-least-once via ack no worker (RabbitMQ) com idempotência no raw
- Idempotência garantida via EventId único

### Limitações atuais
- Sem autenticação/autorização (apropriado para take-home)
- Sem rate limiting
- Rules/Alerts não são avaliadas (Outcome 2 - endpoint retorna vazio)
- Health checks verificam conexões com MongoDB e PostgreSQL quando configurados

### Licença
Uso livre para finalidade do desafio/avaliação.


