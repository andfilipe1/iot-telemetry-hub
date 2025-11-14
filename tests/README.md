# Testes - IoT Telemetry Hub

Este diretório contém os testes unitários e de integração do projeto.

## Estrutura

```
tests/
├── TelemetryHub.Domain.Tests/          # Testes unitários
│   ├── Telemetry/                       # Testes de modelos de telemetria
│   ├── Devices/                         # Testes de modelos de dispositivos
│   ├── Common/                          # Testes de utilitários comuns
│   └── Infrastructure/                  # Testes de repositórios InMemory
│
└── TelemetryHub.Tests.Integration/     # Testes de integração
    ├── Api/                             # Testes de endpoints da API
    ├── Infrastructure/                  # Testes de repositórios reais
    ├── Fixtures/                        # Fixtures para containers de teste
    └── Collections/                     # Definições de collections xUnit
```

## Executando os Testes

### Todos os Testes

```bash
dotnet test
```

### Apenas Testes Unitários

```bash
dotnet test tests/TelemetryHub.Domain.Tests
```

### Apenas Testes de Integração

```bash
dotnet test tests/TelemetryHub.Tests.Integration
```

### Com Cobertura de Código

```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

## Testes Unitários

Os testes unitários focam em:
- **Modelos de Domínio**: Validação de criação, normalização, invariantes
- **Utilitários**: Paginação, TimeRange, etc.
- **Repositórios InMemory**: Lógica de consulta e persistência em memória

### Exemplos

- `TelemetryPointTests`: Testa criação, validação e normalização de pontos de telemetria
- `DeviceTests`: Testa criação e atualização de dispositivos
- `PaginationTests`: Testa lógica de paginação
- `TimeRangeTests`: Testa intervalos de tempo

## Testes de Integração

Os testes de integração usam **Testcontainers** para criar containers Docker isolados de:
- **MongoDB**: Para testes do repositório de telemetria raw
- **PostgreSQL**: Para testes do repositório de agregados

### Pré-requisitos

- Docker Desktop instalado e rodando
- .NET SDK 8.0

### Fixtures

Os fixtures (`MongoDbFixture` e `PostgreSqlFixture`) gerenciam o ciclo de vida dos containers:
- Inicializam containers antes dos testes
- Limpam dados após cada teste
- Descartam containers após todos os testes

### Collections

Os testes são organizados em collections para compartilhar fixtures:
- `[Collection("MongoDb")]`: Compartilha instância do MongoDB
- `[Collection("PostgreSql")]`: Compartilha instância do PostgreSQL

## Estrutura de um Teste

```csharp
[Fact]
public async Task AppendAsync_ShouldStoreTelemetryPoint()
{
    // Arrange - Preparar dados e dependências
    var point = TelemetryPoint.Create(...);

    // Act - Executar ação sendo testada
    await _repository.AppendAsync(point);

    // Assert - Verificar resultados
    var result = await _repository.QueryAsync(...);
    result.Items.Should().ContainSingle();
}
```

## Boas Práticas

1. **Nomes Descritivos**: Nomes de testes devem descrever o comportamento esperado
2. **AAA Pattern**: Arrange, Act, Assert
3. **Isolamento**: Cada teste deve ser independente
4. **FluentAssertions**: Usar para assertions mais legíveis
5. **Async/Await**: Sempre usar corretamente em testes assíncronos

## Troubleshooting

### Containers não iniciam

- Verifique se o Docker Desktop está rodando
- Verifique se há portas disponíveis
- Tente remover containers antigos: `docker container prune`

### Testes de integração falham

- Verifique se os containers estão acessíveis
- Verifique logs dos containers
- Execute testes individualmente para isolar problemas

### Erros de compilação

```bash
dotnet restore
dotnet build
```

## Cobertura de Código

Para gerar relatório de cobertura:

```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=cobertura
```

Relatórios podem ser visualizados com ferramentas como:
- ReportGenerator
- Visual Studio Code Coverage
- SonarQube

