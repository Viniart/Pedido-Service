using Compartilhado.Enums;
using FluentAssertions;
using PedidoService.Core.Entity;

namespace PedidoService.Tests.Unit.EntityTests;

public class PedidoTests
{
    [Fact]
    public void Construtor_DeveCriarPedidoValido_QuandoDadosValidos()
    {
        // Arrange
        var id = Guid.NewGuid();
        var cliente = new ClienteSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "João Silva",
            CPF = "12345678901"
        };
        var numeroPedido = 100;

        // Act
        var pedido = new Pedido(id, cliente, numeroPedido);

        // Assert
        pedido.Should().NotBeNull();
        pedido.Id.Should().Be(id);
        pedido.Cliente.Should().Be(cliente);
        pedido.ClienteId.Should().Be(cliente.Id);
        pedido.NumeroPedido.Should().Be(numeroPedido);
        pedido.Status.Should().Be(EStatusPedido.AguardandoPagamento);
        pedido.Itens.Should().BeEmpty();
        pedido.ValorTotal.Should().Be(0);
        pedido.HistoricoStatus.Should().HaveCount(1);
        pedido.HistoricoStatus[0].Status.Should().Be(EStatusPedido.AguardandoPagamento);
    }

    [Fact]
    public void Construtor_DeveCriarPedidoSemCliente_QuandoClienteNulo()
    {
        // Arrange
        var id = Guid.NewGuid();
        var numeroPedido = 100;

        // Act
        var pedido = new Pedido(id, null, numeroPedido);

        // Assert
        pedido.Cliente.Should().BeNull();
        pedido.ClienteId.Should().BeNull();
    }

    [Fact]
    public void AdicionarItem_DeveAdicionarItem_QuandoProdutoValido()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 25.50m,
            Categoria = "Lanche"
        };

        // Act
        pedido.AdicionarItem(produto, 2, "Sem cebola");

        // Assert
        pedido.Itens.Should().HaveCount(1);
        pedido.Itens[0].ProdutoId.Should().Be(produto.Id);
        pedido.Itens[0].Quantidade.Should().Be(2);
        pedido.Itens[0].Observacao.Should().Be("Sem cebola");
        pedido.Itens[0].Subtotal.Should().Be(51.00m);
        pedido.ValorTotal.Should().Be(51.00m);
    }

    [Fact]
    public void AdicionarItem_DeveIncrementarQuantidade_QuandoItemJaExiste()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 25.50m,
            Categoria = "Lanche"
        };

        pedido.AdicionarItem(produto, 2, "Sem cebola");

        // Act
        pedido.AdicionarItem(produto, 1, "Sem cebola");

        // Assert
        pedido.Itens.Should().HaveCount(1);
        pedido.Itens[0].Quantidade.Should().Be(3);
        pedido.Itens[0].Subtotal.Should().Be(76.50m);
        pedido.ValorTotal.Should().Be(76.50m);
    }

    [Fact]
    public void AdicionarItem_DeveCriarNovoItem_QuandoObservacaoDiferente()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 25.50m,
            Categoria = "Lanche"
        };

        pedido.AdicionarItem(produto, 1, "Sem cebola");

        // Act
        pedido.AdicionarItem(produto, 1, "Com cebola");

        // Assert
        pedido.Itens.Should().HaveCount(2);
        pedido.ValorTotal.Should().Be(51.00m);
    }

    [Fact]
    public void AdicionarItem_DeveLancarExcecao_QuandoProdutoNulo()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);

        // Act
        Action act = () => pedido.AdicionarItem(null!, 1, "");

        // Assert
        act.Should().Throw<ArgumentNullException>()
            .WithMessage("*Produto enviado não encontrado*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void AdicionarItem_DeveLancarExcecao_QuandoQuantidadeInvalida(int quantidadeInvalida)
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 25.50m,
            Categoria = "Lanche"
        };

        // Act
        Action act = () => pedido.AdicionarItem(produto, quantidadeInvalida, "");

        // Assert
        act.Should().Throw<ArgumentException>()
            .WithMessage("Quantidade deve ser maior que zero.");
    }

    [Fact]
    public void CalcularTotal_DeveCalcularTotalCorretamente()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var produto1 = new ProdutoSnapshot { Id = Guid.NewGuid(), Nome = "X-Burger", Preco = 25.50m, Categoria = "Lanche" };
        var produto2 = new ProdutoSnapshot { Id = Guid.NewGuid(), Nome = "Coca-Cola", Preco = 5.00m, Categoria = "Bebida" };

        pedido.AdicionarItem(produto1, 2, "");
        pedido.AdicionarItem(produto2, 1, "");

        // Act
        pedido.CalcularTotal();

        // Assert
        pedido.ValorTotal.Should().Be(56.00m); // (25.50 * 2) + (5.00 * 1)
    }

    [Fact]
    public void AlterarStatus_DeveAlterarStatus_QuandoNovoStatus()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);

        // Act
        pedido.AlterarStatus(EStatusPedido.Recebido);

        // Assert
        pedido.Status.Should().Be(EStatusPedido.Recebido);
        pedido.HistoricoStatus.Should().HaveCount(2);
        pedido.HistoricoStatus[1].Status.Should().Be(EStatusPedido.Recebido);
    }

    [Fact]
    public void AlterarStatus_NaoDeveAdicionarHistorico_QuandoMesmoStatus()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var statusAtual = pedido.Status;

        // Act
        pedido.AlterarStatus(statusAtual);

        // Assert
        pedido.Status.Should().Be(statusAtual);
        pedido.HistoricoStatus.Should().HaveCount(1);
    }

    [Fact]
    public void IniciarPreparo_DeveAlterarParaEmPreparacao_QuandoStatusRecebido()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        pedido.AlterarStatus(EStatusPedido.Recebido);

        // Act
        pedido.IniciarPreparo();

        // Assert
        pedido.Status.Should().Be(EStatusPedido.EmPreparacao);
    }

    [Fact]
    public void IniciarPreparo_DeveLancarExcecao_QuandoStatusDiferenteDeRecebido()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        pedido.AlterarStatus(EStatusPedido.EmPreparacao);

        // Act
        Action act = () => pedido.IniciarPreparo();

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("O pedido não está aguardando preparo.");
    }

    [Fact]
    public void FinalizarPreparo_DeveAlterarParaPronto_QuandoStatusEmPreparacao()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        pedido.AlterarStatus(EStatusPedido.Recebido);
        pedido.IniciarPreparo();

        // Act
        pedido.FinalizarPreparo();

        // Assert
        pedido.Status.Should().Be(EStatusPedido.Pronto);
    }

    [Fact]
    public void FinalizarPreparo_DeveLancarExcecao_QuandoStatusDiferenteDeEmPreparacao()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);

        // Act
        Action act = () => pedido.FinalizarPreparo();

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("O pedido não está em preparação.");
    }

    [Fact]
    public void Entregar_DeveAlterarParaFinalizado_QuandoStatusPronto()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        pedido.AlterarStatus(EStatusPedido.Recebido);
        pedido.IniciarPreparo();
        pedido.FinalizarPreparo();

        // Act
        pedido.Entregar();

        // Assert
        pedido.Status.Should().Be(EStatusPedido.Finalizado);
    }

    [Fact]
    public void Entregar_DeveLancarExcecao_QuandoStatusDiferenteDePronto()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);

        // Act
        Action act = () => pedido.Entregar();

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("O pedido não está pronto para entrega.");
    }

    [Fact]
    public void IsValido_DeveRetornarTrue_QuandoPedidoComItens()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var produto = new ProdutoSnapshot { Id = Guid.NewGuid(), Nome = "X-Burger", Preco = 25.50m, Categoria = "Lanche" };
        pedido.AdicionarItem(produto, 1, "");

        // Act
        var resultado = pedido.IsValido();

        // Assert
        resultado.Should().BeTrue();
    }

    [Fact]
    public void IsValido_DeveRetornarFalse_QuandoPedidoSemItens()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);

        // Act
        var resultado = pedido.IsValido();

        // Assert
        resultado.Should().BeFalse();
    }

    [Fact]
    public void AdicionarItem_DeveIncrementarQuantidade_QuandoItemExisteComObservacaoNula()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 25.50m,
            Categoria = "Lanche"
        };

        pedido.AdicionarItem(produto, 2, null!);

        // Act
        pedido.AdicionarItem(produto, 1, null!);

        // Assert
        pedido.Itens.Should().HaveCount(1);
        pedido.Itens[0].Quantidade.Should().Be(3);
        pedido.ValorTotal.Should().Be(76.50m);
    }

    [Fact]
    public void AdicionarItem_DeveCriarNovoItem_QuandoObservacaoNulaVsVazia()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 25.50m,
            Categoria = "Lanche"
        };

        pedido.AdicionarItem(produto, 1, null!);

        // Act
        pedido.AdicionarItem(produto, 1, "");

        // Assert
        pedido.Itens.Should().HaveCount(2);
    }

    [Fact]
    public void AdicionarItem_DeveIncrementarQuantidade_QuandoObservacaoIgualComEspacos()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 25.50m,
            Categoria = "Lanche"
        };

        pedido.AdicionarItem(produto, 1, "Sem cebola");

        // Act
        pedido.AdicionarItem(produto, 1, "  Sem cebola  ");

        // Assert
        pedido.Itens.Should().HaveCount(1);
        pedido.Itens[0].Quantidade.Should().Be(2);
    }

    [Fact]
    public void AdicionarItem_DeveIncrementarQuantidade_QuandoObservacaoCaseDiferente()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 25.50m,
            Categoria = "Lanche"
        };

        pedido.AdicionarItem(produto, 1, "sem cebola");

        // Act
        pedido.AdicionarItem(produto, 1, "SEM CEBOLA");

        // Assert
        pedido.Itens.Should().HaveCount(1);
        pedido.Itens[0].Quantidade.Should().Be(2);
    }

    [Fact]
    public void Construtor_Padrao_DeveCriarPedidoVazio()
    {
        // Act
        var pedido = new Pedido();

        // Assert
        pedido.Should().NotBeNull();
        pedido.Itens.Should().BeEmpty();
        pedido.HistoricoStatus.Should().BeEmpty();
    }

    [Fact]
    public void ItemPedido_Construtor_Padrao_DeveCriarItemVazio()
    {
        // Act
        var item = new ItemPedido();

        // Assert
        item.Should().NotBeNull();
        item.ProdutoId.Should().Be(Guid.Empty);
        item.Quantidade.Should().Be(0);
    }

    [Fact]
    public void ItemPedido_AdicionarQuantidade_DeveCalcularSubtotalCorretamente()
    {
        // Arrange
        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 10.00m,
            Categoria = "Lanche"
        };
        var item = new ItemPedido(produto, 2, "Teste");

        // Act
        item.AdicionarQuantidade(3);

        // Assert
        item.Quantidade.Should().Be(5);
        item.Subtotal.Should().Be(50.00m);
    }

    [Fact]
    public void ItemPedido_CalcularSubtotal_DeveCalcularCorretamente()
    {
        // Arrange
        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 15.50m,
            Categoria = "Lanche"
        };
        var item = new ItemPedido(produto, 3, null);

        // Act
        item.CalcularSubtotal();

        // Assert
        item.Subtotal.Should().Be(46.50m);
    }

    [Fact]
    public void IniciarPreparo_DeveFuncionar_QuandoStatusRecebido()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        pedido.AlterarStatus(EStatusPedido.Recebido);

        // Act
        pedido.IniciarPreparo();

        // Assert
        pedido.Status.Should().Be(EStatusPedido.EmPreparacao);
        pedido.HistoricoStatus.Should().HaveCount(3);
    }

    [Fact]
    public void IniciarPreparo_DeveLancarExcecao_QuandoStatusAguardandoPagamento()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);

        // Act
        Action act = () => pedido.IniciarPreparo();

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("O pedido não está aguardando preparo.");
    }

    [Fact]
    public void FinalizarPreparo_DeveLancarExcecao_QuandoStatusRecebido()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        pedido.AlterarStatus(EStatusPedido.Recebido);

        // Act
        Action act = () => pedido.FinalizarPreparo();

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("O pedido não está em preparação.");
    }

    [Fact]
    public void Entregar_DeveLancarExcecao_QuandoStatusEmPreparacao()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        pedido.AlterarStatus(EStatusPedido.Recebido);
        pedido.IniciarPreparo();

        // Act
        Action act = () => pedido.Entregar();

        // Assert
        act.Should().Throw<InvalidOperationException>()
            .WithMessage("O pedido não está pronto para entrega.");
    }

    [Fact]
    public void AdicionarItem_DeveCriarNovoItem_QuandoProdutoDiferente()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var produto1 = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 25.50m,
            Categoria = "Lanche"
        };
        var produto2 = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "Coca-Cola",
            Preco = 5.00m,
            Categoria = "Bebida"
        };

        pedido.AdicionarItem(produto1, 1, "Sem cebola");

        // Act
        pedido.AdicionarItem(produto2, 2, "Sem cebola");

        // Assert
        pedido.Itens.Should().HaveCount(2);
        pedido.ValorTotal.Should().Be(35.50m);
    }

    [Fact]
    public void ClienteSnapshot_DeveArmazenarDadosCorretamente()
    {
        // Arrange & Act
        var cliente = new ClienteSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "João Silva",
            CPF = "12345678901"
        };

        // Assert
        cliente.Id.Should().NotBeEmpty();
        cliente.Nome.Should().Be("João Silva");
        cliente.CPF.Should().Be("12345678901");
    }

    [Fact]
    public void ClienteSnapshot_DevePermitirCPFNulo()
    {
        // Arrange & Act
        var cliente = new ClienteSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "Maria Santos",
            CPF = null
        };

        // Assert
        cliente.CPF.Should().BeNull();
    }

    [Fact]
    public void ProdutoSnapshot_DeveArmazenarDadosCorretamente()
    {
        // Arrange & Act
        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Bacon",
            Preco = 30.00m,
            Categoria = "Lanche"
        };

        // Assert
        produto.Id.Should().NotBeEmpty();
        produto.Nome.Should().Be("X-Bacon");
        produto.Preco.Should().Be(30.00m);
        produto.Categoria.Should().Be("Lanche");
    }

    [Fact]
    public void StatusHistorico_DeveArmazenarDadosCorretamente()
    {
        // Arrange & Act
        var historico = new StatusHistorico
        {
            Status = EStatusPedido.Recebido,
            DataHora = DateTime.UtcNow
        };

        // Assert
        historico.Status.Should().Be(EStatusPedido.Recebido);
        historico.DataHora.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void AlterarStatus_DeveAtualizarDataUltimaAtualizacao()
    {
        // Arrange
        var pedido = new Pedido(Guid.NewGuid(), null, 100);
        var dataInicial = pedido.DataUltimaAtualizacao;

        // Act
        pedido.AlterarStatus(EStatusPedido.Recebido);

        // Assert
        pedido.DataUltimaAtualizacao.Should().BeOnOrAfter(dataInicial);
    }
}
