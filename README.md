# PedidoService

Microsserviço responsável pelo gerenciamento de pedidos do sistema Tech Challenge.

## Tecnologias

- .NET 8.0
- MongoDB
- RabbitMQ (MassTransit)
- Docker

## Estrutura

```
PedidoService/
├── Api/                 # Controllers, DTOs, Program.cs
├── Core/                # Entidades, Interfaces, UseCases
├── Infrastructure/      # Repositórios, MongoDB
├── Compartilhado/       # Enums e Events compartilhados
├── Tests.Unit/          # Testes unitários
└── .github/workflows/   # CI/CD
```

## Execução

### Subir MongoDB

```
docker run -d --name mongodb -p 27017:27017 -e MONGO_INITDB_ROOT_USERNAME=admin -e MONGO_INITDB_ROOT_PASSWORD=admin123 mongo:7.0
```

### Executar serviço

```
dotnet run --project Api
```

### Executar com Docker

```
docker build -t pedido-service . && docker run -p 5001:8080 -e MongoDb__ConnectionString="mongodb://admin:admin123@host.docker.internal:27017" pedido-service
```

## Testes

### Executar testes

```
dotnet test Tests.Unit/Tests.Unit.csproj
```

### Testes com cobertura (relatório HTML)

```
dotnet test Tests.Unit/Tests.Unit.csproj --collect:"XPlat Code Coverage" --results-directory ./TestResults -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=cobertura && reportgenerator -reports:"./TestResults/**/coverage.cobertura.xml" -targetdir:"./TestResults/CoverageReport" -reporttypes:Html && start ./TestResults/CoverageReport/index.html
```

### Testes com cobertura (resumo no terminal)

```
dotnet test Tests.Unit/Tests.Unit.csproj --collect:"XPlat Code Coverage" --results-directory ./TestResults -- DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=cobertura && reportgenerator -reports:"./TestResults/**/coverage.cobertura.xml" -targetdir:"./TestResults/CoverageReport" -reporttypes:TextSummary && cat ./TestResults/CoverageReport/Summary.txt
```

## Endpoints

| Método | Rota | Descrição |
|--------|------|-----------|
| GET | /api/pedidos | Listar pedidos |
| GET | /api/pedidos/{id} | Obter pedido |
| POST | /api/pedidos | Criar pedido |
| PUT | /api/pedidos/{id}/status | Atualizar status |
| GET | /health | Health check |

## Eventos

**Publica:**
- `PedidoCriadoEvent` - Quando um pedido é criado
- `StatusPedidoAlteradoEvent` - Quando o status muda

## Variáveis de Ambiente

| Variável | Descrição |
|----------|-----------|
| MongoDb__ConnectionString | String de conexão MongoDB |
| MongoDb__DatabaseName | Nome do banco (default: PedidosDb) |
| RabbitMQ__Host | Host do RabbitMQ |
| RabbitMQ__Username | Usuário RabbitMQ |
| RabbitMQ__Password | Senha RabbitMQ |
