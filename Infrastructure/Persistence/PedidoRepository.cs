using MongoDB.Driver;
using PedidoService.Core.Entity;
using PedidoService.Core.Interfaces;
using Compartilhado.Enums;
using Microsoft.Extensions.Options;
using System.Diagnostics.CodeAnalysis;

namespace PedidoService.Infrastructure.Persistence;

[ExcludeFromCodeCoverage]
public class PedidoRepository : IPedidoRepository
{
    private readonly IMongoCollection<Pedido> _pedidos;

    public PedidoRepository(IOptions<MongoDbSettings> settings)
    {
        var client = new MongoClient(settings.Value.ConnectionString);
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _pedidos = database.GetCollection<Pedido>(settings.Value.PedidosCollectionName);

        // Criar índices para otimizar consultas
        CriarIndices();
    }

    private void CriarIndices()
    {
        var indexKeysDefinition = Builders<Pedido>.IndexKeys
            .Ascending(p => p.Status)
            .Descending(p => p.DataCriacao);

        var indexModel = new CreateIndexModel<Pedido>(indexKeysDefinition);
        _pedidos.Indexes.CreateOneAsync(indexModel);

        // Índice para número do pedido (único)
        var numeroPedidoIndex = Builders<Pedido>.IndexKeys.Ascending(p => p.NumeroPedido);
        var numeroPedidoModel = new CreateIndexModel<Pedido>(
            numeroPedidoIndex,
            new CreateIndexOptions { Unique = true }
        );
        _pedidos.Indexes.CreateOneAsync(numeroPedidoModel);
    }

    public async Task<Pedido> CriarAsync(Pedido pedido, CancellationToken cancellationToken = default)
    {
        await _pedidos.InsertOneAsync(pedido, cancellationToken: cancellationToken);
        return pedido;
    }

    public async Task<Pedido?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _pedidos
            .Find(p => p.Id == id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<Pedido>> ObterTodosAsync(CancellationToken cancellationToken = default)
    {
        return await _pedidos
            .Find(_ => true)
            .SortByDescending(p => p.DataCriacao)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Pedido>> ObterPorStatusAsync(EStatusPedido status, CancellationToken cancellationToken = default)
    {
        return await _pedidos
            .Find(p => p.Status == status)
            .SortBy(p => p.DataCriacao)
            .ToListAsync(cancellationToken);
    }

    public async Task<Pedido?> AtualizarAsync(Pedido pedido, CancellationToken cancellationToken = default)
    {
        var result = await _pedidos.ReplaceOneAsync(
            p => p.Id == pedido.Id,
            pedido,
            cancellationToken: cancellationToken);

        return result.ModifiedCount > 0 ? pedido : null;
    }

    public async Task<int> ObterProximoNumeroPedidoAsync(CancellationToken cancellationToken = default)
    {
        var ultimoPedido = await _pedidos
            .Find(_ => true)
            .SortByDescending(p => p.NumeroPedido)
            .Limit(1)
            .FirstOrDefaultAsync(cancellationToken);

        return ultimoPedido?.NumeroPedido + 1 ?? 1;
    }
}
