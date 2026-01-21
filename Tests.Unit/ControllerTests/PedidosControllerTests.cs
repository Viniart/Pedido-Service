using Compartilhado.Enums;
using Compartilhado.Events;
using FluentAssertions;
using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using PedidoService.Api.Controllers;
using PedidoService.Api.DTOs;
using PedidoService.Core.Entity;
using PedidoService.Core.Interfaces;
using PedidoService.Core.UseCases;

namespace PedidoService.Tests.Unit.ControllerTests;

public class PedidosControllerTests
{
    private readonly Mock<IPedidoRepository> _pedidoRepositoryMock;
    private readonly Mock<IPublishEndpoint> _publishEndpointMock;
    private readonly Mock<ILogger<PedidosController>> _loggerMock;
    private readonly PedidoUseCases _pedidoUseCases;
    private readonly PedidosController _controller;

    public PedidosControllerTests()
    {
        _pedidoRepositoryMock = new Mock<IPedidoRepository>();
        _publishEndpointMock = new Mock<IPublishEndpoint>();
        _loggerMock = new Mock<ILogger<PedidosController>>();
        _pedidoUseCases = new PedidoUseCases(_pedidoRepositoryMock.Object);
        _controller = new PedidosController(
            _pedidoUseCases,
            _publishEndpointMock.Object,
            _loggerMock.Object);
    }

    #region CriarPedido

    [Fact]
    public async Task CriarPedido_DeveRetornarCreated_QuandoDadosValidos()
    {
        // Arrange
        var request = CriarPedidoRequestValido();
        var pedido = CriarPedidoValido();

        _pedidoRepositoryMock
            .Setup(x => x.ObterProximoNumeroPedidoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _pedidoRepositoryMock
            .Setup(x => x.CriarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido p, CancellationToken _) => p);
        _publishEndpointMock
            .Setup(x => x.Publish(It.IsAny<PedidoCriadoEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.CriarPedido(request, CancellationToken.None);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        var response = createdResult.Value.Should().BeOfType<PedidoResponse>().Subject;
        response.Itens.Should().NotBeEmpty();

        _publishEndpointMock.Verify(
            x => x.Publish(It.IsAny<PedidoCriadoEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CriarPedido_DeveRetornarCreated_QuandoPedidoSemCliente()
    {
        // Arrange
        var request = new CriarPedidoRequest(
            null,
            new List<ItemPedidoDto>
            {
                new ItemPedidoDto(
                    new ProdutoDto(Guid.NewGuid(), "Hambúrguer", 25.90m, "Lanche"),
                    2,
                    "Sem cebola"
                )
            }
        );

        _pedidoRepositoryMock
            .Setup(x => x.ObterProximoNumeroPedidoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _pedidoRepositoryMock
            .Setup(x => x.CriarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido p, CancellationToken _) => p);
        _publishEndpointMock
            .Setup(x => x.Publish(It.IsAny<PedidoCriadoEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.CriarPedido(request, CancellationToken.None);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);
        var response = createdResult.Value.Should().BeOfType<PedidoResponse>().Subject;
        response.Cliente.Should().BeNull();
    }

    [Fact]
    public async Task CriarPedido_DeveRetornarBadRequest_QuandoItensVazios()
    {
        // Arrange
        var request = new CriarPedidoRequest(
            new ClienteDto(Guid.NewGuid(), "João", "12345678901"),
            new List<ItemPedidoDto>()
        );

        _pedidoRepositoryMock
            .Setup(x => x.ObterProximoNumeroPedidoAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        // Act
        var result = await _controller.CriarPedido(request, CancellationToken.None);

        // Assert
        var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task CriarPedido_DeveRetornarBadRequest_QuandoErroInesperado()
    {
        // Arrange
        var request = CriarPedidoRequestValido();

        _pedidoRepositoryMock
            .Setup(x => x.ObterProximoNumeroPedidoAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Erro de banco"));

        // Act
        var result = await _controller.CriarPedido(request, CancellationToken.None);

        // Assert
        var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    #endregion

    #region ObterTodos

    [Fact]
    public async Task ObterTodos_DeveRetornarOk_QuandoPedidosExistem()
    {
        // Arrange
        var pedidos = new List<Pedido>
        {
            CriarPedidoValido(),
            CriarPedidoValido()
        };

        _pedidoRepositoryMock
            .Setup(x => x.ObterTodosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedidos);

        // Act
        var result = await _controller.ObterTodos(CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task ObterTodos_DeveRetornarOkComListaVazia_QuandoNaoHaPedidos()
    {
        // Arrange
        _pedidoRepositoryMock
            .Setup(x => x.ObterTodosAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Pedido>());

        // Act
        var result = await _controller.ObterTodos(CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
    }

    #endregion

    #region ObterPorId

    [Fact]
    public async Task ObterPorId_DeveRetornarOk_QuandoPedidoEncontrado()
    {
        // Arrange
        var pedido = CriarPedidoValido();
        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedido.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);

        // Act
        var result = await _controller.ObterPorId(pedido.Id, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
        var response = okResult.Value.Should().BeOfType<PedidoResponse>().Subject;
        response.Id.Should().Be(pedido.Id);
    }

    [Fact]
    public async Task ObterPorId_DeveRetornarNotFound_QuandoPedidoNaoEncontrado()
    {
        // Arrange
        var pedidoId = Guid.NewGuid();
        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedidoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido?)null);

        // Act
        var result = await _controller.ObterPorId(pedidoId, CancellationToken.None);

        // Assert
        var notFoundResult = result.Result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFoundResult.StatusCode.Should().Be(404);
    }

    #endregion

    #region ObterPorStatus

    [Fact]
    public async Task ObterPorStatus_DeveRetornarOk_QuandoPedidosExistem()
    {
        // Arrange
        var status = EStatusPedido.Recebido;
        var pedidos = new List<Pedido> { CriarPedidoValido() };

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorStatusAsync(status, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedidos);

        // Act
        var result = await _controller.ObterPorStatus(status, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task ObterPorStatus_DeveRetornarOkComListaVazia_QuandoNaoHaPedidosComStatus()
    {
        // Arrange
        var status = EStatusPedido.Finalizado;

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorStatusAsync(status, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Pedido>());

        // Act
        var result = await _controller.ObterPorStatus(status, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
    }

    #endregion

    #region AtualizarStatus

    [Fact]
    public async Task AtualizarStatus_DeveRetornarOk_QuandoAtualizadoComSucesso()
    {
        // Arrange
        var pedido = CriarPedidoValido();
        var request = new AtualizarStatusRequest(EStatusPedido.Recebido);

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedido.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);
        _pedidoRepositoryMock
            .Setup(x => x.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido p, CancellationToken _) => p);
        _publishEndpointMock
            .Setup(x => x.Publish(It.IsAny<StatusPedidoAlteradoEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.AtualizarStatus(pedido.Id, request, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);

        _publishEndpointMock.Verify(
            x => x.Publish(It.IsAny<StatusPedidoAlteradoEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AtualizarStatus_DeveRetornarNotFound_QuandoPedidoNaoEncontrado()
    {
        // Arrange
        var pedidoId = Guid.NewGuid();
        var request = new AtualizarStatusRequest(EStatusPedido.EmPreparacao);

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedidoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido?)null);

        // Act
        var result = await _controller.AtualizarStatus(pedidoId, request, CancellationToken.None);

        // Assert
        var notFoundResult = result.Result.Should().BeOfType<NotFoundObjectResult>().Subject;
        notFoundResult.StatusCode.Should().Be(404);
    }

    #endregion

    #region IniciarPreparo

    [Fact]
    public async Task IniciarPreparo_DeveRetornarOk_QuandoIniciadoComSucesso()
    {
        // Arrange
        var pedido = CriarPedidoValido();
        pedido.AlterarStatus(EStatusPedido.Recebido);

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedido.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);
        _pedidoRepositoryMock
            .Setup(x => x.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido p, CancellationToken _) => p);
        _publishEndpointMock
            .Setup(x => x.Publish(It.IsAny<StatusPedidoAlteradoEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.IniciarPreparo(pedido.Id, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
        var response = okResult.Value.Should().BeOfType<PedidoResponse>().Subject;
        response.Status.Should().Be(EStatusPedido.EmPreparacao);

        _publishEndpointMock.Verify(
            x => x.Publish(It.IsAny<StatusPedidoAlteradoEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task IniciarPreparo_DeveRetornarBadRequest_QuandoPedidoNaoEstaAguardandoPreparo()
    {
        // Arrange
        var pedido = CriarPedidoValido();
        pedido.AlterarStatus(EStatusPedido.EmPreparacao);

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedido.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);

        // Act
        var result = await _controller.IniciarPreparo(pedido.Id, CancellationToken.None);

        // Assert
        var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task IniciarPreparo_DeveRetornarBadRequest_QuandoPedidoNaoEncontrado()
    {
        // Arrange
        var pedidoId = Guid.NewGuid();

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedidoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido?)null);

        // Act
        var result = await _controller.IniciarPreparo(pedidoId, CancellationToken.None);

        // Assert
        var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    #endregion

    #region FinalizarPreparo

    [Fact]
    public async Task FinalizarPreparo_DeveRetornarOk_QuandoFinalizadoComSucesso()
    {
        // Arrange
        var pedido = CriarPedidoValido();
        pedido.AlterarStatus(EStatusPedido.EmPreparacao);

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedido.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);
        _pedidoRepositoryMock
            .Setup(x => x.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido p, CancellationToken _) => p);
        _publishEndpointMock
            .Setup(x => x.Publish(It.IsAny<StatusPedidoAlteradoEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.FinalizarPreparo(pedido.Id, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
        var response = okResult.Value.Should().BeOfType<PedidoResponse>().Subject;
        response.Status.Should().Be(EStatusPedido.Pronto);

        _publishEndpointMock.Verify(
            x => x.Publish(It.IsAny<StatusPedidoAlteradoEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task FinalizarPreparo_DeveRetornarBadRequest_QuandoPedidoNaoEstaEmPreparacao()
    {
        // Arrange
        var pedido = CriarPedidoValido();
        pedido.AlterarStatus(EStatusPedido.Recebido);

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedido.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);

        // Act
        var result = await _controller.FinalizarPreparo(pedido.Id, CancellationToken.None);

        // Assert
        var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task FinalizarPreparo_DeveRetornarBadRequest_QuandoPedidoNaoEncontrado()
    {
        // Arrange
        var pedidoId = Guid.NewGuid();

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedidoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido?)null);

        // Act
        var result = await _controller.FinalizarPreparo(pedidoId, CancellationToken.None);

        // Assert
        var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    #endregion

    #region Entregar

    [Fact]
    public async Task Entregar_DeveRetornarOk_QuandoEntregueComSucesso()
    {
        // Arrange
        var pedido = CriarPedidoValido();
        pedido.AlterarStatus(EStatusPedido.Pronto);

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedido.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);
        _pedidoRepositoryMock
            .Setup(x => x.AtualizarAsync(It.IsAny<Pedido>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido p, CancellationToken _) => p);
        _publishEndpointMock
            .Setup(x => x.Publish(It.IsAny<StatusPedidoAlteradoEvent>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.Entregar(pedido.Id, CancellationToken.None);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        okResult.StatusCode.Should().Be(200);
        var response = okResult.Value.Should().BeOfType<PedidoResponse>().Subject;
        response.Status.Should().Be(EStatusPedido.Finalizado);

        _publishEndpointMock.Verify(
            x => x.Publish(It.IsAny<StatusPedidoAlteradoEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Entregar_DeveRetornarBadRequest_QuandoPedidoNaoEstaPronto()
    {
        // Arrange
        var pedido = CriarPedidoValido();
        pedido.AlterarStatus(EStatusPedido.EmPreparacao);

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedido.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(pedido);

        // Act
        var result = await _controller.Entregar(pedido.Id, CancellationToken.None);

        // Assert
        var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    [Fact]
    public async Task Entregar_DeveRetornarBadRequest_QuandoPedidoNaoEncontrado()
    {
        // Arrange
        var pedidoId = Guid.NewGuid();

        _pedidoRepositoryMock
            .Setup(x => x.ObterPorIdAsync(pedidoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Pedido?)null);

        // Act
        var result = await _controller.Entregar(pedidoId, CancellationToken.None);

        // Assert
        var badRequestResult = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        badRequestResult.StatusCode.Should().Be(400);
    }

    #endregion

    #region Helpers

    private static CriarPedidoRequest CriarPedidoRequestValido()
    {
        return new CriarPedidoRequest(
            new ClienteDto(Guid.NewGuid(), "João Silva", "12345678901"),
            new List<ItemPedidoDto>
            {
                new ItemPedidoDto(
                    new ProdutoDto(Guid.NewGuid(), "Hambúrguer", 25.90m, "Lanche"),
                    2,
                    "Sem cebola"
                ),
                new ItemPedidoDto(
                    new ProdutoDto(Guid.NewGuid(), "Refrigerante", 8.00m, "Bebida"),
                    1,
                    null
                )
            }
        );
    }

    private static Pedido CriarPedidoValido()
    {
        var cliente = new ClienteSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "João Silva",
            CPF = "12345678901"
        };

        var pedido = new Pedido(Guid.NewGuid(), cliente, 1);

        var produto = new ProdutoSnapshot
        {
            Id = Guid.NewGuid(),
            Nome = "Hambúrguer",
            Preco = 25.90m,
            Categoria = "Lanche"
        };

        pedido.AdicionarItem(produto, 2, "Sem cebola");

        return pedido;
    }

    #endregion
}
