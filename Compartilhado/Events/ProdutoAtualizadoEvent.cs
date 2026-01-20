namespace Compartilhado.Events;

public record ProdutoAtualizadoEvent(
    Guid ProdutoId,
    string Nome,
    decimal PrecoAntigo,
    decimal PrecoNovo,
    DateTime DataAtualizacao
);
