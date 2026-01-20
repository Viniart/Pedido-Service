using PedidoService.Core.Entity;
using PedidoService.Core.Interfaces;
using Compartilhado.Enums;

namespace PedidoService.Core.UseCases;

public class PedidoUseCases
{
    private readonly IPedidoRepository _repository;

    public PedidoUseCases(IPedidoRepository repository)
    {
        _repository = repository;
    }

    public async Task<Pedido> CriarPedidoAsync(
        ClienteSnapshot? cliente,
        List<(ProdutoSnapshot produto, int quantidade, string? observacao)> itens,
        CancellationToken cancellationToken = default)
    {
        var numeroPedido = await _repository.ObterProximoNumeroPedidoAsync(cancellationToken);
        var pedido = new Pedido(Guid.NewGuid(), cliente, numeroPedido);

        foreach (var (produto, quantidade, observacao) in itens)
        {
            pedido.AdicionarItem(produto, quantidade, observacao ?? string.Empty);
        }

        if (!pedido.IsValido())
            throw new InvalidOperationException("Pedido deve conter ao menos um item.");

        return await _repository.CriarAsync(pedido, cancellationToken);
    }

    public async Task<List<Pedido>> ObterTodosPedidosAsync(CancellationToken cancellationToken = default)
    {
        return await _repository.ObterTodosAsync(cancellationToken);
    }

    public async Task<Pedido?> ObterPedidoPorIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _repository.ObterPorIdAsync(id, cancellationToken);
    }

    public async Task<List<Pedido>> ObterPedidosPorStatusAsync(EStatusPedido status, CancellationToken cancellationToken = default)
    {
        return await _repository.ObterPorStatusAsync(status, cancellationToken);
    }

    public async Task<Pedido> AtualizarStatusPedidoAsync(Guid id, EStatusPedido novoStatus, CancellationToken cancellationToken = default)
    {
        var pedido = await _repository.ObterPorIdAsync(id, cancellationToken);
        if (pedido == null)
            throw new InvalidOperationException("Pedido não encontrado.");

        pedido.AlterarStatus(novoStatus);
        await _repository.AtualizarAsync(pedido, cancellationToken);

        return pedido;
    }

    public async Task<Pedido> IniciarPreparoAsync(Guid pedidoId, CancellationToken cancellationToken = default)
    {
        var pedido = await _repository.ObterPorIdAsync(pedidoId, cancellationToken);
        if (pedido == null)
            throw new InvalidOperationException("Pedido não encontrado.");

        pedido.IniciarPreparo();
        await _repository.AtualizarAsync(pedido, cancellationToken);

        return pedido;
    }

    public async Task<Pedido> FinalizarPreparoAsync(Guid pedidoId, CancellationToken cancellationToken = default)
    {
        var pedido = await _repository.ObterPorIdAsync(pedidoId, cancellationToken);
        if (pedido == null)
            throw new InvalidOperationException("Pedido não encontrado.");

        pedido.FinalizarPreparo();
        await _repository.AtualizarAsync(pedido, cancellationToken);

        return pedido;
    }

    public async Task<Pedido> EntregarPedidoAsync(Guid pedidoId, CancellationToken cancellationToken = default)
    {
        var pedido = await _repository.ObterPorIdAsync(pedidoId, cancellationToken);
        if (pedido == null)
            throw new InvalidOperationException("Pedido não encontrado.");

        pedido.Entregar();
        await _repository.AtualizarAsync(pedido, cancellationToken);

        return pedido;
    }
}
