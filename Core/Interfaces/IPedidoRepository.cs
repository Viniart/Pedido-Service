using PedidoService.Core.Entity;
using Compartilhado.Enums;

namespace PedidoService.Core.Interfaces;

public interface IPedidoRepository
{
    Task<Pedido> CriarAsync(Pedido pedido, CancellationToken cancellationToken = default);
    Task<Pedido?> ObterPorIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Pedido>> ObterTodosAsync(CancellationToken cancellationToken = default);
    Task<List<Pedido>> ObterPorStatusAsync(EStatusPedido status, CancellationToken cancellationToken = default);
    Task<Pedido?> AtualizarAsync(Pedido pedido, CancellationToken cancellationToken = default);
    Task<int> ObterProximoNumeroPedidoAsync(CancellationToken cancellationToken = default);
}
