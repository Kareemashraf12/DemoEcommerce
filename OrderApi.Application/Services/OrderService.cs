using OrderApi.Application.DTOs;
using OrderApi.Application.DTOs.Conversions;
using OrderApi.Application.Interfaces;
using Polly;
using Polly.Registry;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Tasks;

namespace OrderApi.Application.Services
{
    public class OrderService(IOrder orderInterface,HttpClient httpClient , ResiliencePipelineProvider<string> resiliencePipeline) : IOrderService
    {
        // Get Product
        public async Task<ProductDTO> GetProduct (int productId)
        {
            // call product Api Using httpClient
            // Redirect this call to the API Getway since product Api is not response to outsiders.
            var getProduct = await httpClient.GetAsync($"/api/products/{productId}");
            if (!getProduct.IsSuccessStatusCode)
            {
                return null!;
            }

            var product = await getProduct.Content.ReadFromJsonAsync<ProductDTO>();
            return product!;
        }

        // Get User
        public async Task<AppUserDTO> GetUser (int userId)
        {
            // call product Api Using httpClient
            // Redirect this call to the API Getway since product Api is not response to outsiders.
            var getUser = await httpClient.GetAsync($"api/autentication/{userId}");
            if (!getUser.IsSuccessStatusCode)
            {
                return null!;
            }

            var product = await getUser.Content.ReadFromJsonAsync<AppUserDTO>();
            return product!;

        }

        // Get Order Details By Id
        public async Task<OrderDetailsDTO> GetOrderDetails(int orderId)
        {
            // Prepare Order
            var order = await orderInterface.FindByIdAsync(orderId);
            if (order is null || order.Id <= 0)
            {
                return null!;
            }
            // Get Retry Pipline
            var retryPipline = resiliencePipeline.GetPipeline("my-retry-pipline");

            // Prepare product
            var productDTO =await retryPipline.ExecuteAsync(async token => await GetProduct(order.ProductId));

            // Prepare Client
            var appUserDTO = await retryPipline.ExecuteAsync(async token => await GetUser(order.ClientId));

            // Populate Order Details

            return new OrderDetailsDTO(
                order.Id,
                productDTO.Id,
                appUserDTO.Id,
                appUserDTO.Name,
                appUserDTO.Email,
                appUserDTO.Address,
                appUserDTO.PhoneNumber,
                productDTO.Name,
                order.PurchaseQuantity,
                productDTO.Price,
                productDTO.Quantity * order.PurchaseQuantity,
                order.OrderDate
                );
        }

        // Get Orders By Client ID
        public async Task<IEnumerable<OrderDTO>> GetOrdersByClientId(int clientId)
        {
            // Cet all client's Orders
            var orders = await orderInterface.GetOrdersAsync(o => o.ClientId == clientId);

            if (!orders.Any())
                return null!;

            // Convert From Entity to DTO
            var (_ , _orders) = OrderConversion.FromEntity(null , orders);
            return _orders!;
        }
    }
}
