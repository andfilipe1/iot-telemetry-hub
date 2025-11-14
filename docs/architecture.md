# Arquitetura - IoT Telemetry Hub

## Visão Geral

Solução .NET 8 para ingestão, processamento e consulta de telemetria IoT com arquitetura event-driven e separação de responsabilidades entre escrita (Worker) e leitura (API).

## Componentes

### 1. API (`TelemetryHub.Api`)

**Responsabilidade:** Exposição de endpoints read-only para consulta de dados.

**Stack:**
- ASP.NET Core 8 (Minimal APIs)
- Swagger/OpenAPI
- Health checks

**Repositórios:**
- `IDeviceReadRepository` → PostgreSQL
- `ITelemetryRawRepository` → MongoDB
- `ITelemetryAggregateRepository` → PostgreSQL
- `IAlertReadRepository` → PostgreSQL

**Endpoints:**
- `GET /v1/devices` - Lista dispositivos
- `GET /v1/devices/{id}` - Detalhes do dispositivo
- `GET /v1/devices/{id}/telemetry/{metric}` - Telemetria raw
- `GET /v1/devices/{id}/aggregates/current` - Agregados atuais
- `GET /v1/devices/{id}/aggregates/{metric}/history` - Histórico agregado
- `GET /v1/devices/{id}/alerts` - Alertas (retorna vazio no Outcome 2)
- `GET /health` - Health check

### 2. Worker (`TelemetryHub.Worker`)

**Responsabilidade:** Consumo de mensagens, persistência raw e manutenção de agregados.

**Stack:**
- .NET Worker Service
- RabbitMQ Client
- MongoDB Driver
- Npgsql (PostgreSQL)

**Fluxo:**
1. Consome mensagens da fila `telemetry.raw`
2. Valida e cria `TelemetryPoint`
3. Persiste raw no MongoDB (idempotente)
4. Atualiza agregados no PostgreSQL:
   - Current value (upsert)
   - Rollup horário (upsert)
5. Ack da mensagem (após sucesso)

**Idempotência:**
- EventId único por evento
- Índice único no MongoDB (deviceId + metric + eventId)
- Upserts no PostgreSQL

### 3. Domain (`TelemetryHub.Domain`)

**Responsabilidade:** Modelos de domínio e contratos (ports).

**Estrutura:**
- `Devices/` - Device, DeviceStatus, DeviceFilter
- `Telemetry/` - TelemetryPoint, TelemetryQueryCriteria
- `Aggregates/` - CurrentMetricAggregate, TelemetryRollupBucket, RollupGranularity
- `Rules/` - ThresholdRule, Alert, AlertSeverity
- `Common/` - Pagination, TimeRange
- `Abstractions/` - Interfaces de repositórios e serviços

### 4. Infrastructure (`TelemetryHub.Infrastructure`)

**Responsabilidade:** Implementação de adapters (repositórios e integrações).

**Implementações:**
- `InMemory/` - Repositórios em memória (desenvolvimento)
- `Mongo/` - MongoTelemetryRawRepository
- `Postgres/` - PostgresTelemetryAggregateRepository, PostgresDeviceReadRepository, PostgresAlertReadRepository

### 5. Seed (`TelemetryHub.Seed`)

**Responsabilidade:** Inicialização de dados (devices).

**Uso:**
```bash
dotnet run --project src/TelemetryHub.Seed
```

## Fluxo de Dados

### Ingestão

```
Device → RabbitMQ (telemetry.raw) → Worker → MongoDB (raw) + PostgreSQL (aggregates)
```

1. Dispositivo (ou bridge) publica mensagem JSON no RabbitMQ
2. Worker consome mensagem
3. Worker persiste raw no MongoDB
4. Worker atualiza agregados no PostgreSQL
5. Worker faz ack da mensagem

### Consulta

```
Client → API → Repository → MongoDB/PostgreSQL → Response
```

1. Cliente faz requisição na API
2. API delega para repositório
3. Repositório consulta banco de dados
4. Resposta é retornada ao cliente

## Armazenamento

### MongoDB (Raw Telemetry)

**Database:** `telemetryhub`
**Collection:** `raw`

**Schema:**
```json
{
  "eventId": "string",
  "deviceId": "string",
  "metric": "string",
  "timestamp": "ISODate",
  "value": "double",
  "metadata": "object (optional)"
}
```

**Índices:**
- Único: `deviceId + metric + eventId` (idempotência)
- Range: `deviceId + metric + timestamp` (queries temporais)

### PostgreSQL (Aggregates, Devices, Alerts)

**Database:** `telemetryhub`

**Tabelas:**
- `devices` - Dispositivos
- `current_metrics` - Valores atuais por device/metric
- `rollup_buckets` - Rollups horários/diários
- `alerts` - Alertas (estrutura existe, dados vazios no Outcome 2)

**Índices:**
- `devices`: status, name
- `current_metrics`: device_id + metric (PK)
- `rollup_buckets`: device_id + metric + bucket_start + granularity (PK)
- `alerts`: device_id, triggered_at, severity

## Mensageria

### RabbitMQ

**Fila:** `telemetry.raw`
- Durable: Sim
- Auto-delete: Não
- Ack: Manual (após persistência)

**Formato da Mensagem:**
```json
{
  "eventId": "optional-string",
  "deviceId": "device-001",
  "metric": "temperature",
  "timestamp": "2025-01-01T10:00:00Z",
  "value": 23.4
}
```

## Escalabilidade

### Horizontal Scaling

- **API:** Múltiplas instâncias (stateless)
- **Worker:** Múltiplas instâncias (RabbitMQ distribui mensagens)
- **MongoDB:** Sharding por deviceId (futuro)
- **PostgreSQL:** Read replicas (futuro)

### Performance

- **Writes:** MongoDB otimizado para inserções
- **Reads:** Agregados pré-calculados no PostgreSQL
- **Queries:** Índices adequados para padrões de acesso

## Confiabilidade

### At-least-once Processing

- Ack manual após persistência
- Idempotência via EventId
- Tratamento de erros com logs

### Tolerância a Falhas

- Worker reinicia e reprocessa mensagens não ackadas
- MongoDB e PostgreSQL com persistência duradoura
- RabbitMQ com mensagens duráveis

## Observabilidade

### Logs

- Estruturados via ILogger
- Níveis: Information, Warning, Error
- Contexto: deviceId, metric, eventId

### Health Checks

- Endpoint `/health` verifica conectividade com MongoDB e PostgreSQL quando configurados
- Retorna status detalhado de cada check (mongodb, postgresql)

### Métricas (Futuro)

- Prometheus/OpenTelemetry
- Throughput, latência, erros

## Segurança

### Estado Atual

- Sem autenticação (apropriado para take-home)
- API read-only (sem writes)

### Produção

- Autenticação (API keys ou JWT)
- Autorização (roles/permissions)
- Rate limiting
- HTTPS/TLS

## Limitações Conhecidas

1. Sem autenticação/autorização
2. Sem rate limiting
3. Rules/Alerts não avaliadas (Outcome 2)
4. Sem cache (pode ser adicionado)
5. Health checks verificam DBs quando configurados (podem ser melhorados com métricas de latência)

## Próximos Passos

1. Security: Autenticação básica
2. Observability: Métricas Prometheus/OpenTelemetry e health checks mais robustos (latência, performance)
3. Cache: Redis para agregados
4. Batch Processing: Rollups diários
5. Data Retention: TTL no MongoDB

