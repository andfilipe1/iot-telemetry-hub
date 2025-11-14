# API Contract - IoT Telemetry Hub

## Base URL

```
http://localhost:5197/v1
```

## Versionamento

API versionada via URL path (`/v1/...`).

## Autenticação

Atualmente não há autenticação (apropriado para take-home). Em produção, usar API keys ou JWT.

## Endpoints

### 1. Listar Dispositivos

**GET** `/v1/devices`

**Query Parameters:**
- `q` (string, optional): Busca por nome, ID ou descrição
- `status` (enum, optional): Filtro por status (Unknown, Active, InMaintenance, Inactive, Decommissioned)
- `page` (int, default: 1): Número da página
- `pageSize` (int, default: 50): Tamanho da página

**Response:**
```json
{
  "items": [
    {
      "id": "device-001",
      "name": "Sensor de Temperatura - Sala 1",
      "description": "Sensor de temperatura ambiente",
      "location": "Sala 1 - Andar 1",
      "status": "Active",
      "metadata": {}
    }
  ],
  "total": 1,
  "page": 1,
  "pageSize": 50,
  "totalPages": 1
}
```

### 2. Detalhes do Dispositivo

**GET** `/v1/devices/{id}`

**Path Parameters:**
- `id` (string): ID do dispositivo

**Response:**
```json
{
  "id": "device-001",
  "name": "Sensor de Temperatura - Sala 1",
  "description": "Sensor de temperatura ambiente",
  "location": "Sala 1 - Andar 1",
  "status": "Active",
  "metadata": {}
}
```

**Status Codes:**
- `200 OK`: Dispositivo encontrado
- `404 Not Found`: Dispositivo não encontrado

### 3. Telemetria Raw

**GET** `/v1/devices/{id}/telemetry/{metric}`

**Path Parameters:**
- `id` (string): ID do dispositivo
- `metric` (string): Nome da métrica (ex: `temperature`, `vibration`, `humidity`)

**Query Parameters:**
- `start` (datetime, optional): Data/hora de início (ISO 8601). Default: 1 hora atrás
- `end` (datetime, optional): Data/hora de fim (ISO 8601). Default: agora
- `page` (int, default: 1): Número da página
- `pageSize` (int, default: 50): Tamanho da página

**Response:**
```json
{
  "items": [
    {
      "eventId": "evt-001",
      "deviceId": "device-001",
      "metric": "temperature",
      "timestamp": "2025-01-11T10:00:00Z",
      "value": 23.4,
      "metadata": null
    }
  ],
  "total": 1,
  "page": 1,
  "pageSize": 50,
  "totalPages": 1
}
```

**Status Codes:**
- `200 OK`: Dados retornados
- `400 Bad Request`: Parâmetros inválidos

### 4. Agregados Atuais

**GET** `/v1/devices/{id}/aggregates/current`

**Path Parameters:**
- `id` (string): ID do dispositivo

**Response:**
```json
[
  {
    "deviceId": "device-001",
    "metric": "temperature",
    "lastUpdatedAt": "2025-01-11T10:00:00Z",
    "value": 23.4,
    "sampleCount": 100
  }
]
```

**Status Codes:**
- `200 OK`: Dados retornados

### 5. Histórico Agregado

**GET** `/v1/devices/{id}/aggregates/{metric}/history`

**Path Parameters:**
- `id` (string): ID do dispositivo
- `metric` (string): Nome da métrica

**Query Parameters:**
- `start` (datetime, optional): Data/hora de início (ISO 8601). Default: 1 dia atrás
- `end` (datetime, optional): Data/hora de fim (ISO 8601). Default: agora
- `bucket` (enum, optional): Granularidade (`hour` ou `day`). Default: `hour`

**Response:**
```json
[
  {
    "deviceId": "device-001",
    "metric": "temperature",
    "bucketStart": "2025-01-11T10:00:00Z",
    "bucketEnd": "2025-01-11T11:00:00Z",
    "granularity": "Hour",
    "count": 60,
    "min": 22.1,
    "max": 24.5,
    "sum": 1386.0
  }
]
```

**Status Codes:**
- `200 OK`: Dados retornados
- `400 Bad Request`: Parâmetros inválidos

### 6. Alertas

**GET** `/v1/devices/{id}/alerts`

**Path Parameters:**
- `id` (string): ID do dispositivo

**Query Parameters:**
- `start` (datetime, optional): Data/hora de início (ISO 8601). Default: 1 dia atrás
- `end` (datetime, optional): Data/hora de fim (ISO 8601). Default: agora
- `severity` (enum, optional): Filtro por severidade (Info, Warning, Error, Critical)
- `page` (int, default: 1): Número da página
- `pageSize` (int, default: 50): Tamanho da página

**Response:**
```json
{
  "items": [],
  "total": 0,
  "page": 1,
  "pageSize": 50,
  "totalPages": 0
}
```

**Nota:** No Outcome 2, este endpoint sempre retorna vazio, pois regras/alerts não são avaliados.

**Status Codes:**
- `200 OK`: Dados retornados (vazio no Outcome 2)

### 7. Health Check

**GET** `/health`

**Response:**
```json
{
  "status": "Healthy",
  "checks": [
    {
      "name": "mongodb",
      "status": "Healthy",
      "description": null,
      "exception": null,
      "duration": 12.5
    },
    {
      "name": "postgresql",
      "status": "Healthy",
      "description": null,
      "exception": null,
      "duration": 8.3
    }
  ]
}
```

**Status Codes:**
- `200 OK`: Sistema saudável (todos os checks passaram)
- `503 Service Unavailable`: Um ou mais checks falharam

**Nota:** O health check verifica a conectividade com MongoDB e PostgreSQL quando as connection strings estão configuradas. Se não estiverem configuradas, apenas retorna o status básico da aplicação.

## Modelos de Dados

### Device

```json
{
  "id": "string",
  "name": "string",
  "description": "string (optional)",
  "location": "string (optional)",
  "status": "Unknown | Active | InMaintenance | Inactive | Decommissioned",
  "metadata": "object (optional)"
}
```

### TelemetryPoint

```json
{
  "eventId": "string",
  "deviceId": "string",
  "metric": "string",
  "timestamp": "datetime (ISO 8601)",
  "value": "number",
  "metadata": "object (optional)"
}
```

### CurrentMetricAggregate

```json
{
  "deviceId": "string",
  "metric": "string",
  "lastUpdatedAt": "datetime (ISO 8601)",
  "value": "number",
  "sampleCount": "number"
}
```

### TelemetryRollupBucket

```json
{
  "deviceId": "string",
  "metric": "string",
  "bucketStart": "datetime (ISO 8601)",
  "bucketEnd": "datetime (ISO 8601)",
  "granularity": "Hour | Day",
  "count": "number",
  "min": "number",
  "max": "number",
  "sum": "number"
}
```

### Alert

```json
{
  "id": "uuid",
  "deviceId": "string",
  "metric": "string",
  "ruleId": "string",
  "severity": "Info | Warning | Error | Critical",
  "message": "string",
  "triggeredAt": "datetime (ISO 8601)"
}
```

### PagedResult

```json
{
  "items": "array",
  "total": "number",
  "page": "number",
  "pageSize": "number",
  "totalPages": "number"
}
```

## Códigos de Erro

### 400 Bad Request
- Parâmetros inválidos
- Datas inválidas
- Valores fora do range esperado

### 404 Not Found
- Dispositivo não encontrado
- Recurso não existe

### 500 Internal Server Error
- Erro interno do servidor
- Erro de conexão com banco de dados

## Paginação

Todos os endpoints que retornam listas suportam paginação:
- `page`: Número da página (inicia em 1)
- `pageSize`: Tamanho da página (máximo recomendado: 1000)

## Filtros de Data

Datas devem ser fornecidas em formato ISO 8601:
- `2025-01-11T10:00:00Z`
- `2025-01-11T10:00:00+00:00`

## Exemplos de Uso

### Listar dispositivos ativos

```bash
curl "http://localhost:5197/v1/devices?status=Active&page=1&pageSize=10"
```

### Buscar dispositivo por nome

```bash
curl "http://localhost:5197/v1/devices?q=temperatura"
```

### Telemetria das últimas 24 horas

```bash
curl "http://localhost:5197/v1/devices/device-001/telemetry/temperature?start=2025-01-10T00:00:00Z&end=2025-01-11T00:00:00Z"
```

### Rollup diário do último mês

```bash
curl "http://localhost:5197/v1/devices/device-001/aggregates/temperature/history?start=2025-01-01T00:00:00Z&end=2025-01-31T23:59:59Z&bucket=day"
```

## Swagger/OpenAPI

A API expõe documentação Swagger em:
```
http://localhost:5197/swagger
```

## Rate Limiting

Atualmente não há rate limiting. Em produção, implementar limites por IP/API key.

## Versionamento Futuro

Para adicionar novas versões:
- Criar novo grupo de endpoints (`/v2/...`)
- Manter versão anterior ativa
- Documentar breaking changes
- Deprecar versão antiga após período de transição

