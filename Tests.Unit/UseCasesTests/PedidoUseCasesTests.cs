using Compartilhado.Enums;
using FluentAssertions;
using Moq;
using PedidoService.Core.Entity;
using PedidoService.Core.Interfaces;
using PedidoService.Core.UseCases;

namespace PedidoService.Tests.Unit.UseCasesTests;

public class PedidoUseCasesTests
{
    private readonly Mock<IPedidoRepository> _repositoryMock;
    private readonly PedidoUseCases _pedidoUseCases;

    public PedidoUseCasesTests()
    {
        _repositoryMock = new Mock<IPedidoRepository>();
        _pedidoUseCases = new PedidoUseCases(_repositoryMock.Object);
    }

    [Fact]
    public async Task CriarPedidoAsync_DeveCriarPedido_QuandoDadosValidos()
    {
        // Arrange
        var cliente = new ClienteSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "João Silva",
            CPF = "12345678901"
        };

        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "X-Burger",
            Preco = 25.50m,
            Categoria = "Lanche"
        };

        var itens = new List<(ProdutoSnapshot produto, int quantidade, string? observacao)>
        {
            (produto, 2, "Sem cebola")
        };

        _repositoryMock
            .Setup(r => r.ObterProximoNumeroPedidoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(100);

        _repositoryMock
            .Setup(r => r.CriarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido p, CancellationToken ct) => p);

        // Act
        var resultado = await _pedidoUseCases.CriarPedidoAsync(cliente, itens);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Cliente.Should().Be(cliente);
        resultado.NumeroPedido.Should().Be(100);
        resultado.Itens.Should().HaveCount(1);
        resultado.ValorTotal.Should().Be(51.00m);

        _repositoryMock.Verify(r => r.ObterProximoNumeroPedidoAsync(It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.CriarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CriarPedidoAsync_DeveLancarExcecao_QuandoPedidoSemItens()
    {
        // Arrange
        var cliente = new ClienteSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "João Silva",
            CPF = "12345678901"
        };

        var itens = new List<(ProdutoSnapshot produto, int quantidade, string? observacao)>();

        _repositoryMock
            .Setup(r => r.ObterProximoNumeroPedidoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(100);

        // Act
        Func<Task> act = async () => await _pedidoUseCases.CriarPedidoAsync(cliente, itens);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Pedido deve conter ao menos um item.");

        _repositoryMock.Verify(r => r.CriarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ObterTodosPedidosAsync_DeveRetornarListaDePedidos()
    {
        // Arrange
        var pedidos = new List<Pedido>
        {
            new Pedido(Guid.NewGuid(), null, 100),
            new Pedido(Guid.NewGuid(), null, 101)
        };

        _repositoryMock
            .Setup(r => r.ObterTodosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedidos);

        // Act
        var resultado = await _pedidoUseCases.ObterTodosPedidosAsync();

        // Assert
        resultado.Should().NotBeNull();
        resultado.Should().HaveCount(2);
        resultado.Should().BeEquivalentTo(pedidos);

        _repositoryMock.Verify(r => r.ObterTodosAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ObterPedidoPorIdAsync_DeveRetornarPedido_QuandoEncontrado()
    {
        // Arrange
        var id = Guid.NewGuid();
        var pedido = new Pedido(id, null, 100);

        _repositoryMock
            .Setup(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);

        // Act
        var resultado = await _pedidoUseCases.ObterPedidoPorIdAsync(id);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Should().Be(pedido);

        _repositoryMock.Verify(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ObterPedidoPorIdAsync_DeveRetornarNull_QuandoNaoEncontrado()
    {
        // Arrange
        var id = Guid.NewGuid();

        _repositoryMock
            .Setup(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido?)null);

        // Act
        var resultado = await _pedidoUseCases.ObterPedidoPorIdAsync(id);

        // Assert
        resultado.Should().BeNull();
    }

    [Fact]
    public async Task ObterPedidosPorStatusAsync_DeveRetornarPedidosComStatus()
    {
        // Arrange
        var status = EStatusPedido.EmPreparacao;
        var pedidos = new List<Pedido>
        {
            new Pedido(Guid.NewGuid(), null, 100),
            new Pedido(Guid.NewGuid(), null, 101)
        };

        _repositoryMock
            .Setup(r => r.ObterPorStatusAsync(status, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedidos);

        // Act
        var resultado = await _pedidoUseCases.ObterPedidosPorStatusAsync(status);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Should().HaveCount(2);

        _repositoryMock.Verify(r => r.ObterPorStatusAsync(status, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AtualizarStatusPedidoAsync_DeveAtualizarStatus_QuandoPedidoEncontrado()
    {
        // Arrange
        var id = Guid.NewGuid();
        var pedido = new Pedido(id, null, 100);
        var novoStatus = EStatusPedido.EmPreparacao;

        _repositoryMock
            .Setup(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);

        _repositoryMock
            .Setup(r => r.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido p, CancellationToken ct) => p);

        // Act
        var resultado = await _pedidoUseCases.AtualizarStatusPedidoAsync(id, novoStatus);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Status.Should().Be(novoStatus);

        _repositoryMock.Verify(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AtualizarStatusPedidoAsync_DeveLancarExcecao_QuandoPedidoNaoEncontrado()
    {
        // Arrange
        var id = Guid.NewGuid();
        var novoStatus = EStatusPedido.EmPreparacao;

        _repositoryMock
            .Setup(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido?)null);

        // Act
        Func<Task> act = async () => await _pedidoUseCases.AtualizarStatusPedidoAsync(id, novoStatus);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Pedido não encontrado.");

        _repositoryMock.Verify(r => r.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task IniciarPreparoAsync_DeveIniciarPreparo_QuandoPedidoEncontrado()
    {
        // Arrange
        var id = Guid.NewGuid();
        var pedido = new Pedido(id, null, 100);
        pedido.AlterarStatus(EStatusPedido.Recebido);

        _repositoryMock
            .Setup(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);

        _repositoryMock
            .Setup(r => r.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido p, CancellationToken ct) => p);

        // Act
        var resultado = await _pedidoUseCases.IniciarPreparoAsync(id);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Status.Should().Be(EStatusPedido.EmPreparacao);

        _repositoryMock.Verify(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task IniciarPreparoAsync_DeveLancarExcecao_QuandoPedidoNaoEncontrado()
    {
        // Arrange
        var id = Guid.NewGuid();

        _repositoryMock
            .Setup(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido?)null);

        // Act
        Func<Task> act = async () => await _pedidoUseCases.IniciarPreparoAsync(id);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Pedido não encontrado.");
    }

    [Fact]
    public async Task FinalizarPreparoAsync_DeveFinalizarPreparo_QuandoPedidoEncontrado()
    {
        // Arrange
        var id = Guid.NewGuid();
        var pedido = new Pedido(id, null, 100);
        pedido.AlterarStatus(EStatusPedido.Recebido);
        pedido.IniciarPreparo();

        _repositoryMock
            .Setup(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);

        _repositoryMock
            .Setup(r => r.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido p, CancellationToken ct) => p);

        // Act
        var resultado = await _pedidoUseCases.FinalizarPreparoAsync(id);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Status.Should().Be(EStatusPedido.Pronto);

        _repositoryMock.Verify(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task FinalizarPreparoAsync_DeveLancarExcecao_QuandoPedidoNaoEncontrado()
    {
        // Arrange
        var id = Guid.NewGuid();

        _repositoryMock
            .Setup(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido?)null);

        // Act
        Func<Task> act = async () => await _pedidoUseCases.FinalizarPreparoAsync(id);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Pedido não encontrado.");
    }

    [Fact]
    public async Task EntregarPedidoAsync_DeveEntregarPedido_QuandoPedidoEncontrado()
    {
        // Arrange
        var id = Guid.NewGuid();
        var pedido = new Pedido(id, null, 100);
        pedido.AlterarStatus(EStatusPedido.Recebido);
        pedido.IniciarPreparo();
        pedido.FinalizarPreparo();

        _repositoryMock
            .Setup(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);

        _repositoryMock
            .Setup(r => r.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido p, CancellationToken ct) => p);

        // Act
        var resultado = await _pedidoUseCases.EntregarPedidoAsync(id);

        // Assert
        resultado.Should().NotBeNull();
        resultado.Status.Should().Be(EStatusPedido.Finalizado);

        _repositoryMock.Verify(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()), Times.Once);
        _repositoryMock.Verify(r => r.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EntregarPedidoAsync_DeveLancarExcecao_QuandoPedidoNaoEncontrado()
    {
        // Arrange
        var id = Guid.NewGuid();

        _repositoryMock
            .Setup(r => r.ObterPorIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido?)null);

        // Act
        Func<Task> act = async () => await _pedidoUseCases.EntregarPedidoAsync(id);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("Pedido não encontrado.");
    }
}
