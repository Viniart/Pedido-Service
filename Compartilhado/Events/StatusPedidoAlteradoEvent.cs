namespace Compartilhado.Events;

public record StatusPedidoAlteradoEvent(
    Guid PedidoId,
    string StatusAnterior,
    string NovoStatus,
    DateTime DataAlteracao
);
