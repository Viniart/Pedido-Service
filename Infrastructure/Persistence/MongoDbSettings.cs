namespace PedidoService.Infrastructure.Persistence;
using System.Diagnostics.CodeAnalysis;

[ExcludeFromCodeCoverage]
public class MongoDbSettings
{
    public string ConnectionString { get; set; } = "mongodb://localhost:27017";
    public string DatabaseName { get; set; } = "PedidosDb";
    public string PedidosCollectionName { get; set; } = "Pedidos";
}
