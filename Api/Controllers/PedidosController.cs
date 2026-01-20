using Microsoft.AspNetCore.Mvc;
using PedidoService.Core.UseCases;
using PedidoService.Core.Entity;
using PedidoService.Api.DTOs;
using Compartilhado.Enums;
using Compartilhado.Events;
using MassTransit;

namespace PedidoService.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PedidosController : ControllerBase
{
    private readonly PedidoUseCases _pedidoUseCases;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<PedidosController> _logger;

    public PedidosController(
        PedidoUseCases pedidoUseCases,
        IPublishEndpoint publishEndpoint,
        ILogger<PedidosController> logger)
    {
        _pedidoUseCases = pedidoUseCases;
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult<PedidoResponse>> CriarPedido(
        [FromBody] CriarPedidoRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var clienteSnapshot = request.Cliente != null
                ? new ClienteSnapshot
                {
                    Id = request.Cliente.Id,
                    Nome = request.Cliente.Nome,
                    CPF = request.Cliente.CPF
                }
                : null;

            var itens = request.Itens.Select(i => (
                produto: new ProdutoSnapshot
                {
                    Id = i.Produto.Id,
                    Nome = i.Produto.Nome,
                    Preco = i.Produto.Preco,
                    Categoria = i.Produto.Categoria
                },
                quantidade: i.Quantidade,
                observacao: i.Observacao
            )).ToList();

            var pedido = await _pedidoUseCases.CriarPedidoAsync(clienteSnapshot, itens, cancellationToken);

            // Publicar evento
            await _publishEndpoint.Publish(new PedidoCriadoEvent(
                pedido.Id,
                pedido.ClienteId ?? Guid.Empty,
                pedido.ValorTotal,
                pedido.DataCriacao
            ), cancellationToken);

            _logger.LogInformation("Pedido {PedidoId} criado com sucesso", pedido.Id);

            return CreatedAtAction(nameof(ObterPorId), new { id = pedido.Id }, MapearParaResponse(pedido));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro ao criar pedido");
            return BadRequest(new { erro = ex.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<List<PedidoResponse>>> ObterTodos(CancellationToken cancellationToken)
    {
        var pedidos = await _pedidoUseCases.ObterTodosPedidosAsync(cancellationToken);
        return Ok(pedidos.Select(MapearParaResponse));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PedidoResponse>> ObterPorId(Guid id, CancellationToken cancellationToken)
    {
        var pedido = await _pedidoUseCases.ObterPedidoPorIdAsync(id, cancellationToken);
        if (pedido == null)
            return NotFound(new { erro = "Pedido não encontrado" });

        return Ok(MapearParaResponse(pedido));
    }

    [HttpGet("status/{status}")]
    public async Task<ActionResult<List<PedidoResponse>>> ObterPorStatus(EStatusPedido status, CancellationToken cancellationToken)
    {
        var pedidos = await _pedidoUseCases.ObterPedidosPorStatusAsync(status, cancellationToken);
        return Ok(pedidos.Select(MapearParaResponse));
    }

    [HttpPut("{id:guid}/status")]
    public async Task<ActionResult<PedidoResponse>> AtualizarStatus(
        Guid id,
        [FromBody] AtualizarStatusRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var pedido = await _pedidoUseCases.AtualizarStatusPedidoAsync(id, request.NovoStatus, cancellationToken);

            // Publicar evento de mudança de status
            await _publishEndpoint.Publish(new StatusPedidoAlteradoEvent(
                pedido.Id,
                request.NovoStatus.ToString(),
                pedido.Status.ToString(),
                DateTime.UtcNow
            ), cancellationToken);

            return Ok(MapearParaResponse(pedido));
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new { erro = ex.Message });
        }
    }

    [HttpPost("{id:guid}/iniciar-preparo")]
    public async Task<ActionResult<PedidoResponse>> IniciarPreparo(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var pedido = await _pedidoUseCases.IniciarPreparoAsync(id, cancellationToken);

            await _publishEndpoint.Publish(new StatusPedidoAlteradoEvent(
                pedido.Id,
                EStatusPedido.Recebido.ToString(),
                EStatusPedido.EmPreparacao.ToString(),
                DateTime.UtcNow
            ), cancellationToken);

            return Ok(MapearParaResponse(pedido));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { erro = ex.Message });
        }
    }

    [HttpPost("{id:guid}/finalizar-preparo")]
    public async Task<ActionResult<PedidoResponse>> FinalizarPreparo(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var pedido = await _pedidoUseCases.FinalizarPreparoAsync(id, cancellationToken);

            await _publishEndpoint.Publish(new StatusPedidoAlteradoEvent(
                pedido.Id,
                EStatusPedido.EmPreparacao.ToString(),
                EStatusPedido.Pronto.ToString(),
                DateTime.UtcNow
            ), cancellationToken);

            return Ok(MapearParaResponse(pedido));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { erro = ex.Message });
        }
    }

    [HttpPost("{id:guid}/entregar")]
    public async Task<ActionResult<PedidoResponse>> Entregar(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var pedido = await _pedidoUseCases.EntregarPedidoAsync(id, cancellationToken);

            await _publishEndpoint.Publish(new StatusPedidoAlteradoEvent(
                pedido.Id,
                EStatusPedido.Pronto.ToString(),
                EStatusPedido.Finalizado.ToString(),
                DateTime.UtcNow
            ), cancellationToken);

            return Ok(MapearParaResponse(pedido));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { erro = ex.Message });
        }
    }

    private static PedidoResponse MapearParaResponse(Pedido pedido)
    {
        return new PedidoResponse(
            pedido.Id,
            pedido.NumeroPedido,
            pedido.Cliente != null
                ? new ClienteDto(pedido.Cliente.Id, pedido.Cliente.Nome, pedido.Cliente.CPF)
                : null,
            pedido.Itens.Select(i => new ItemPedidoResponse(
                i.ProdutoId,
                i.Produto.Nome,
                i.Produto.Preco,
                i.Quantidade,
                i.Observacao,
                i.Subtotal
            )).ToList(),
            pedido.Status,
            pedido.ValorTotal,
            pedido.DataCriacao,
            pedido.DataUltimaAtualizacao
        );
    }
}

public record AtualizarStatusRequest(EStatusPedido NovoStatus);
