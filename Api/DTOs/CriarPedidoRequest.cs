namespace PedidoService.Api.DTOs;

public record CriarPedidoRequest(
    ClienteDto? Cliente,
    List<ItemPedidoDto> Itens
);

public record ClienteDto(
    Guid Id,
    string Nome,
    string? CPF
);

public record ItemPedidoDto(
    ProdutoDto Produto,
    int Quantidade,
    string? Observacao
);

public record ProdutoDto(
    Guid Id,
    string Nome,
    decimal Preco,
    string Categoria
);
