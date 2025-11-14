# Decisões de Arquitetura

## Datastore: MongoDB + PostgreSQL (Option B)

**Escolhido:** Option B - Raw = MongoDB, Aggregates/Rules/Alerts = PostgreSQL

### Justificativa

- **MongoDB para Raw Telemetry:**
  - Inserções rápidas e escaláveis para séries temporais
  - Schema flexível (suporta metadata opcional)
  - Índices compostos eficientes para queries por device/metric/timestamp
  - Idempotência garantida via índice único (deviceId + metric + eventId)
  - Adequado para append-only workloads

- **PostgreSQL para Aggregates:**
  - Queries SQL eficientes para rollups e agregações
  - Transações ACID para consistência em atualizações de agregados
  - Suporte nativo a JSONB para metadata de devices
  - Facilita joins futuros (se necessário)
  - Performance excelente para leituras de agregados pré-calculados

- **Trade-offs:**
  - Operação de dois bancos (complexidade operacional)
  - Necessidade de sincronização entre sistemas
  - Em produção, consideraria Cassandra para raw se escala fosse crítica

## Mensageria: RabbitMQ

**Escolhido:** RabbitMQ (Option A)

### Justificativa

- **Simplicidade operacional:**
  - Setup rápido e simples com Docker
  - Management UI incluída para debugging
  - Configuração mínima necessária

- **At-least-once delivery:**
  - Ack manual após persistência garante processamento
  - Dead letter queues para tratamento de erros
  - Replay simples de mensagens

- **Performance adequada:**
  - Throughput suficiente para telemetria IoT (milhares de mensagens/segundo)
  - Latência baixa para processamento near-real-time

- **Trade-offs:**
  - Kafka ofereceria melhor throughput e retenção, mas maior complexidade
  - RabbitMQ é suficiente para o escopo do desafio

## Outcome: Read-Only REST API (Outcome 2)

**Escolhido:** Outcome 2 - Read-Only REST API

### Justificativa

- **Foco em consultas históricas:**
  - API estável para integradores terceiros
  - Queries eficientes com buckets pré-calculados
  - Paginação para grandes volumes de dados

- **Simplicidade:**
  - Sem necessidade de gerenciar estado de regras complexas
  - Endpoint de alerts existe mas retorna vazio (conforme documentado)

- **Escalabilidade:**
  - Leitura otimizada com agregados pré-calculados
  - Queries raw eficientes com índices no MongoDB

- **Stretch (opcional):**
  - Estrutura de Rules/Alerts já existe no domínio
  - Pode ser implementado posteriormente se necessário

## Arquitetura de Processamento

### Worker Background

- **Consumo de mensagens:**
  - Single consumer por instância (pode escalar horizontalmente)
  - Ack após persistência bem-sucedida (at-least-once)

- **Idempotência:**
  - EventId único garante processamento idempotente
  - Índice único no MongoDB previne duplicatas
  - Upserts no PostgreSQL garantem atualizações determinísticas

- **Ordering Guarantees:**
  - Queries ordenadas por timestamp (ascendente)
  - Índice composto (deviceId + metric + timestamp) garante ordenação eficiente
  - Ordenação garantida por device e metric nas consultas raw

- **Agregação:**
  - Current value: atualizado a cada evento
  - Rollup horário: calculado e armazenado em buckets
  - Rollup diário: pode ser calculado offline ou em batch

## Estratégia de Agregação

### Pré-cálculo vs On-Read

- **Pré-cálculo (escolhido):**
  - Rollups calculados no Worker durante ingestão
  - Latência de leitura baixa (queries diretas)
  - Trade-off: mais writes, mas reads muito rápidos

- **On-Read (não escolhido):**
  - Agregação feita na hora da consulta
  - Menos writes, mas queries mais lentas
  - Não adequado para janelas grandes de tempo

### Buckets

- **Granularidade:**
  - Hour: para consultas recentes (últimas 24-48 horas)
  - Day: para consultas históricas (semanas/meses)

- **Preenchimento:**
  - Buckets são criados quando o primeiro evento chega
  - Buckets vazios não são retornados (API retorna apenas buckets com dados)

## Versionamento de API

- **Estratégia:** URL versioning (`/v1/...`)
- **Justificativa:**
  - Simples e explícito
  - Permite evolução sem quebrar clientes existentes
  - Facilita deprecação de versões antigas

## Observabilidade

- **Logs:** Estruturados via ILogger do .NET (pode ser substituído por Serilog)
- **Health Checks:** Endpoint `/health` verifica conectividade com MongoDB e PostgreSQL quando configurados
- **Métricas:** Não implementadas (opcional para produção)

## Limitações Conhecidas

1. **Security:** Sem autenticação/autorização (apropriado para take-home)
2. **Rate Limiting:** Não implementado (opcional)
3. **Rules/Alerts:** Estrutura existe mas não é avaliada (Outcome 2)
4. **Cache:** Não implementado (pode ser adicionado para melhorar performance)
5. **Backpressure:** Estratégia básica (rejeição de mensagens inválidas)

## Próximos Passos (Roadmap)

1. **Security:** Adicionar autenticação básica (API keys ou JWT)
2. **Health Checks:** Melhorar health checks (verificar latência, métricas de performance)
3. **Métricas:** Expor métricas Prometheus/OpenTelemetry
4. **Cache:** Redis para agregados frequentemente consultados
5. **Rules/Alerts:** Implementar avaliação de regras (se Outcome 1 for necessário)
6. **Batch Processing:** Rollups diários em job separado
7. **Data Retention:** Política de retenção para raw telemetry (TTL no MongoDB)

