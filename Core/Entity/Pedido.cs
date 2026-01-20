using Compartilhado.Enums;

namespace PedidoService.Core.Entity;

public class Pedido
{
    public Guid Id { get; set; }
    public int NumeroPedido { get; set; }
    public Guid? ClienteId { get; set; }

    public ClienteSnapshot? Cliente { get; set; }

    public List<ItemPedido> Itens { get; set; } = new();
    public EStatusPedido Status { get; set; } = EStatusPedido.Recebido;
    public decimal ValorTotal { get; set; }
    public DateTime DataCriacao { get; set; } = DateTime.UtcNow;
    public DateTime DataUltimaAtualizacao { get; set; }

    public List<StatusHistorico> HistoricoStatus { get; set; } = new();

    public Pedido()
    {
    }

    public Pedido(Guid id, ClienteSnapshot? cliente, int numeroPedido)
    {
        Id = id;
        Cliente = cliente;
        ClienteId = cliente?.Id;
        Status = EStatusPedido.AguardandoPagamento;
        NumeroPedido = numeroPedido;
        DataCriacao = DateTime.UtcNow;
        DataUltimaAtualizacao = DateTime.UtcNow;

        AdicionarHistoricoStatus(Status);
    }

    public void AdicionarItem(ProdutoSnapshot produto, int quantidade, string observacao)
    {
        if (produto == null)
            throw new ArgumentNullException(nameof(produto), "Produto enviado não encontrado.");

        if (quantidade <= 0)
            throw new ArgumentException("Quantidade deve ser maior que zero.");

        var existente = Itens.FirstOrDefault(i =>
            i.ProdutoId == produto.Id &&
            i.Observacao?.Trim().ToLower() == observacao?.Trim().ToLower());

        if (existente != null)
        {
            existente.AdicionarQuantidade(quantidade);
        }
        else
        {
            Itens.Add(new ItemPedido(produto, quantidade, observacao));
        }

        CalcularTotal();
    }

    public void CalcularTotal()
    {
        ValorTotal = Itens.Sum(i => i.Subtotal);
        DataUltimaAtualizacao = DateTime.UtcNow;
    }

    public void AlterarStatus(EStatusPedido novoStatus)
    {
        if (Status != novoStatus)
        {
            Status = novoStatus;
            DataUltimaAtualizacao = DateTime.UtcNow;
            AdicionarHistoricoStatus(novoStatus);
        }
    }

    public void IniciarPreparo()
    {
        if (Status != EStatusPedido.Recebido)
            throw new InvalidOperationException("O pedido não está aguardando preparo.");

        AlterarStatus(EStatusPedido.EmPreparacao);
    }

    public void FinalizarPreparo()
    {
        if (Status != EStatusPedido.EmPreparacao)
            throw new InvalidOperationException("O pedido não está em preparação.");

        AlterarStatus(EStatusPedido.Pronto);
    }

    public void Entregar()
    {
        if (Status != EStatusPedido.Pronto)
            throw new InvalidOperationException("O pedido não está pronto para entrega.");

        AlterarStatus(EStatusPedido.Finalizado);
    }

    public bool IsValido()
    {
        return Itens.Count > 0;
    }

    private void AdicionarHistoricoStatus(EStatusPedido status)
    {
        HistoricoStatus.Add(new StatusHistorico
        {
            Status = status,
            DataHora = DateTime.UtcNow
        });
    }
}

public class ClienteSnapshot
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? CPF { get; set; }
}

public class ItemPedido
{
    public Guid ProdutoId { get; set; }
    public ProdutoSnapshot Produto { get; set; } = null!;
    public int Quantidade { get; set; }
    public string? Observacao { get; set; }
    public decimal Subtotal { get; set; }

    public ItemPedido()
    {
    }

    public ItemPedido(ProdutoSnapshot produto, int quantidade, string? observacao)
    {
        ProdutoId = produto.Id;
        Produto = produto;
        Quantidade = quantidade;
        Observacao = observacao;
        CalcularSubtotal();
    }

    public void AdicionarQuantidade(int quantidade)
    {
        Quantidade += quantidade;
        CalcularSubtotal();
    }

    public void CalcularSubtotal()
    {
        Subtotal = Produto.Preco * Quantidade;
    }
}

public class ProdutoSnapshot
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public decimal Preco { get; set; }
    public string Categoria { get; set; } = string.Empty;
}

public class StatusHistorico
{
    public EStatusPedido Status { get; set; }
    public DateTime DataHora { get; set; }
}
