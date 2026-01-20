using Compartilhado.Enums;

namespace PedidoService.Api.DTOs;

public record PedidoResponse(
    Guid Id,
    int NumeroPedido,
    ClienteDto? Cliente,
    List<ItemPedidoResponse> Itens,
    EStatusPedido Status,
    decimal ValorTotal,
    DateTime DataCriacao,
    DateTime DataUltimaAtualizacao
);

public record ItemPedidoResponse(
    Guid ProdutoId,
    string ProdutoNome,
    decimal PrecoUnitario,
    int Quantidade,
    string? Observacao,
    decimal Subtotal
);
