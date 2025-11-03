using FakeItEasy;
using FluentAssertions;
using OrderApi.Application.DTOs;
using OrderApi.Application.Interfaces;
using OrderApi.Application.Services;
using OrderApi.Domain.Entities;
using System.Linq.Expressions;
using System.Net.Http.Json;

namespace UnitTest.OrderApi.Services
{
    public class OrderServiceTest
    {
        private readonly IOrderService orderServiceInterface;
        private readonly IOrder orderInterface;

        public OrderServiceTest()
        {
            orderInterface = A.Fake<IOrder>();
            orderServiceInterface = A.Fake<IOrderService>();
        }

        // Create fake Http Message Handler
        public class FakeHttpMessageHandler(HttpResponseMessage response) : HttpMessageHandler
        {
            private readonly HttpResponseMessage _response = response;

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(_response);
        }

        // Create Fake Http Client using fake http message Handler

        private static HttpClient CreateFakeHttpClient (object o)
        {
            var httpResponseMessage = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = JsonContent.Create(o)
            };
            var fakeHttpMessageHandler = new FakeHttpMessageHandler (httpResponseMessage);
            var _httpClient = new HttpClient(fakeHttpMessageHandler)
            {
                BaseAddress = new Uri("http://localhost")
            };
            return _httpClient;
        }

        // Get Product
        [Fact]
        public async Task GetProduct_validProductId_ReturnProduct ()
        {
            // Arrange
            int productId = 1;
            var productDTO = new ProductDTO(1, "Product 1", 13, 56.78m);
            var _httpClient = CreateFakeHttpClient (productDTO);

            // System Under Test 
            // we only the httpClient to make calls
            // specify only httoclient and Null to the rest
            var _orderService = new OrderService(null!, _httpClient, null!);

            // Act 
            var result = await _orderService.GetProduct(productId);

            // Assert
            result.Should().NotBeNull();
            result.Id.Should().Be(productId);
            result.Name.Should().Be("Product 1");
        }

        [Fact]
        public async Task GetProdct_InvalidProductId_ReturnNull()
        {
            int productId = 1;
            var _httpClient = CreateFakeHttpClient(null!);
            var _orderService = new OrderService(null!, _httpClient, null!);

            // Act 
            var result = await _orderService.GetProduct(productId);

            // Assert
            result.Should().BeNull();
        }

        // Get Client Orders By Id
        [Fact]
        public async Task GetOrdersByClientId_OrderExist_returnOrderDetails()
        {
            // Arrange
            int clientId = 1;
            var orders = new List<Order>
            {
                new(){Id = 1 , ClientId = clientId , PurchaseQuantity = 2 ,OrderDate = DateTime.UtcNow},
                new(){Id = 2 , ClientId = clientId , PurchaseQuantity = 1 ,OrderDate = DateTime.UtcNow},
            };

            // Mock the GetOrderBy Method
            A.CallTo(() => orderInterface.GetOrdersAsync(A<Expression<Func<Order,bool>>>.Ignored)).Returns(orders);
            var _orderService = new OrderService(orderInterface, null!, null!);

            // Act
            var result = await _orderService.GetOrdersByClientId(clientId);

            // Assert
            result.Should().NotBeNull();
            result.Should().HaveCount(orders.Count);
            result.Should().HaveCountGreaterThanOrEqualTo(2);

        }

    }
}
