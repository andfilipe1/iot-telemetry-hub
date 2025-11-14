# Runbook - IoT Telemetry Hub

## Inicialização

### 1. Subir Dependências (Docker)

```bash
docker compose up -d
```

Verifica se os serviços estão rodando:
```bash
docker compose ps
```

**Serviços:**
- MongoDB: `localhost:27017`
- PostgreSQL: `localhost:5432`
- RabbitMQ: `localhost:5672`
- Mongo Express: `http://localhost:8081`
- pgAdmin: `http://localhost:5050`
- RabbitMQ Management: `http://localhost:15672` (guest/guest)

### 2. Seeds (Dispositivos)

```bash
dotnet run --project src/TelemetryHub.Seed
```

Isso cria 5 dispositivos de exemplo:
- `device-001` - Sensor de Temperatura - Sala 1
- `device-002` - Sensor de Vibração - Máquina A
- `device-003` - Sensor de Umidade - Estufa
- `device-004` - Sensor de Pressão - Tanque (InMaintenance)
- `device-005` - Sensor de Temperatura - Sala 2

### 3. Iniciar Worker

```bash
dotnet run --project src/TelemetryHub.Worker
```

O Worker:
- Conecta ao RabbitMQ
- Cria a fila `telemetry.raw` se não existir
- Aguarda mensagens para processar

### 4. Iniciar API

```bash
dotnet run --project src/TelemetryHub.Api
```

A API estará disponível em:
- Swagger: `http://localhost:5197/swagger`
- Health: `http://localhost:5197/health`

## Publicar Telemetria

### Via RabbitMQ Management UI

1. Acesse `http://localhost:15672` (guest/guest)
2. Vá em **Queues** → `telemetry.raw`
3. Clique em **Publish message**
4. Configure:
   - **Content type:** `application/json`
   - **Payload:** 
   ```json
   {
     "eventId": "evt-001",
     "deviceId": "device-001",
     "metric": "temperature",
     "timestamp": "2025-01-11T10:00:00Z",
     "value": 23.4
   }
   ```
5. Clique em **Publish message**

### Via cURL (RabbitMQ HTTP API)

```bash
curl -u guest:guest -X POST http://localhost:15672/api/exchanges/%2F/amq.default/publish \
  -H "Content-Type: application/json" \
  -d '{
    "properties": {},
    "routing_key": "telemetry.raw",
    "payload": "{\"eventId\":\"evt-001\",\"deviceId\":\"device-001\",\"metric\":\"temperature\",\"timestamp\":\"2025-01-11T10:00:00Z\",\"value\":23.4}",
    "payload_encoding": "string"
  }'
```

### Via .NET (Exemplo)

```csharp
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;

var factory = new ConnectionFactory { HostName = "localhost" };
using var connection = factory.CreateConnection();
using var channel = connection.CreateModel();

channel.QueueDeclare(queue: "telemetry.raw", durable: true, exclusive: false, autoDelete: false);

var message = JsonSerializer.Serialize(new
{
    eventId = Guid.NewGuid().ToString("N"),
    deviceId = "device-001",
    metric = "temperature",
    timestamp = DateTimeOffset.UtcNow,
    value = 23.4
});

var body = Encoding.UTF8.GetBytes(message);

channel.BasicPublish(exchange: "", routingKey: "telemetry.raw", basicProperties: null, body: body);
```

## Consultar Dados

### Listar Dispositivos

```bash
curl http://localhost:5197/v1/devices
```

### Detalhes do Dispositivo

```bash
curl http://localhost:5197/v1/devices/device-001
```

### Telemetria Raw

```bash
curl "http://localhost:5197/v1/devices/device-001/telemetry/temperature?start=2025-01-11T00:00:00Z&end=2025-01-11T23:59:59Z&page=1&pageSize=50"
```

### Agregados Atuais

```bash
curl http://localhost:5197/v1/devices/device-001/aggregates/current
```

### Histórico Agregado

```bash
# Rollup horário
curl "http://localhost:5197/v1/devices/device-001/aggregates/temperature/history?start=2025-01-11T00:00:00Z&end=2025-01-11T23:59:59Z&bucket=hour"

# Rollup diário
curl "http://localhost:5197/v1/devices/device-001/aggregates/temperature/history?start=2025-01-01T00:00:00Z&end=2025-01-11T23:59:59Z&bucket=day"
```

### Alertas

```bash
curl "http://localhost:5197/v1/devices/device-001/alerts?start=2025-01-11T00:00:00Z&end=2025-01-11T23:59:59Z"
```

## Observar Fluxos

### Logs do Worker

O Worker imprime logs no console:
- Mensagens consumidas
- Erros de processamento
- Persistência bem-sucedida

### RabbitMQ Management

- **Queues:** Ver mensagens na fila
- **Connections:** Ver conexões ativas
- **Channels:** Ver canais abertos

### MongoDB (Mongo Express)

1. Acesse `http://localhost:8081`
2. Selecione database `telemetryhub`
3. Collection `raw` contém telemetria raw

### PostgreSQL (pgAdmin)

1. Acesse `http://localhost:5050` (admin@local/admin)
2. Conecte ao servidor PostgreSQL:
   - Host: `postgres`
   - Port: `5432`
   - Database: `telemetryhub`
   - Username: `postgres`
   - Password: `postgrespassword`
3. Tabelas:
   - `devices` - Dispositivos
   - `current_metrics` - Agregados atuais
   - `rollup_buckets` - Rollups horários/diários
   - `alerts` - Alertas (vazio no Outcome 2)

## Troubleshooting

### Worker não processa mensagens

1. Verifique se o Worker está rodando
2. Verifique conexão com RabbitMQ
3. Verifique logs do Worker
4. Verifique se a fila `telemetry.raw` existe

### API não retorna dados

1. Verifique se a API está rodando
2. Verifique conexão com MongoDB/PostgreSQL
3. Verifique se há dados nos bancos
4. Verifique logs da API

### Erros de conexão

1. Verifique se os serviços Docker estão rodando
2. Verifique as connection strings no `appsettings.json`
3. Verifique credenciais (usuário/senha)

### Mensagens não são processadas

1. Verifique se o Worker está consumindo a fila
2. Verifique se há mensagens na fila (RabbitMQ Management)
3. Verifique logs do Worker para erros
4. Verifique se o EventId é único (duplicatas são ignoradas)

## Manutenção

### Limpar Dados

**MongoDB:**
```bash
docker exec -it telemetryhub-mongo mongosh -u root -p rootpassword --authenticationDatabase admin
use telemetryhub
db.raw.deleteMany({})
```

**PostgreSQL:**
```bash
docker exec -it telemetryhub-postgres psql -U postgres -d telemetryhub
TRUNCATE TABLE current_metrics, rollup_buckets, alerts;
```

### Reiniciar Serviços

```bash
# Reiniciar todos os serviços
docker compose restart

# Reiniciar serviço específico
docker compose restart mongo
docker compose restart postgres
docker compose restart rabbitmq
```

### Parar Serviços

```bash
docker compose down
```

### Remover Volumes (Dados)

```bash
docker compose down -v
```

## Monitoramento

### Health Check

```bash
curl http://localhost:5197/health
```

O health check retorna o status de saúde da aplicação e verifica a conectividade com MongoDB e PostgreSQL:

```json
{
  "status": "Healthy",
  "checks": [
    {
      "name": "mongodb",
      "status": "Healthy",
      "duration": 12.5
    },
    {
      "name": "postgresql",
      "status": "Healthy",
      "duration": 8.3
    }
  ]
}
```

### Métricas (Futuro)

- Prometheus endpoint: `/metrics`
- OpenTelemetry: traces e métricas

## Backup

### MongoDB

```bash
docker exec telemetryhub-mongo mongodump -u root -p rootpassword --authenticationDatabase admin --db telemetryhub --out /backup
```

### PostgreSQL

```bash
docker exec telemetryhub-postgres pg_dump -U postgres telemetryhub > backup.sql
```

## Restore

### MongoDB

```bash
docker exec telemetryhub-mongo mongorestore -u root -p rootpassword --authenticationDatabase admin --db telemetryhub /backup/telemetryhub
```

### PostgreSQL

```bash
docker exec -i telemetryhub-postgres psql -U postgres telemetryhub < backup.sql
```

