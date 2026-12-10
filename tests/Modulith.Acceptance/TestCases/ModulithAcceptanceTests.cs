namespace Adnc.Modulith.AcceptanceTests.TestCases;

public sealed class ModulithAcceptanceTests(ModulithHostFixture fixture) : IClassFixture<ModulithHostFixture>
{
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Place_order_happy_path_completes_and_updates_customer_and_product()
    {
        var customerId = await CreateCustomerAsync("happy");
        await RechargeCustomerAsync(customerId, 100m);

        var productId = await CreateProductAsync("happy-product", 12.5m, 10);

        var orderId = await CreateOrderAsync(customerId, productId, 2);
        var order = await WaitForOrderStatusAsync(orderId, OrderStatuses.Completed);
        var customer = await GetAsync<CustomerDto>($"/api/customer/customers/{customerId}");
        var product = await GetAsync<ProductDto>($"/api/catalog/products/{productId}");

        Assert.Equal(OrderStatuses.Completed, order.Status);
        Assert.Equal(75m, customer.Balance);
        Assert.Equal(8, product.Stock);
        Assert.False(order.CustomerCompensationRequested);
        Assert.False(order.CatalogCompensationRequested);
    }

    [Fact]
    public async Task Place_order_when_stock_is_insufficient_compensates_and_restores_customer_balance()
    {
        var customerId = await CreateCustomerAsync("comp");
        await RechargeCustomerAsync(customerId, 100m);

        var productId = await CreateProductAsync("comp-product", 20m, 0);

        var orderId = await CreateOrderAsync(customerId, productId, 1);
        var order = await WaitForOrderStatusAsync(orderId, OrderStatuses.Compensated);
        var customer = await GetAsync<CustomerDto>($"/api/customer/customers/{customerId}");
        var product = await GetAsync<ProductDto>($"/api/catalog/products/{productId}");

        Assert.Equal(OrderStatuses.Compensated, order.Status);
        Assert.Equal(100m, customer.Balance);
        Assert.Equal(0, product.Stock);
        Assert.True(order.CustomerCompensationRequested);
        Assert.True(order.CustomerCompensated);
        Assert.Equal("InsufficientStock", order.CatalogFailureReason);
    }

    [Fact]
    public async Task Place_order_when_balance_is_insufficient_returns_conflict_and_keeps_state_unchanged()
    {
        var customerId = await CreateCustomerAsync("balance");
        await RechargeCustomerAsync(customerId, 10m);

        var productId = await CreateProductAsync("balance-product", 20m, 5);

        using var response = await fixture.Client.PostAsJsonAsync("/api/ordering/orders", new
        {
            customerId,
            productId,
            quantity = 1
        });

        var customer = await GetAsync<CustomerDto>($"/api/customer/customers/{customerId}");
        var product = await GetAsync<ProductDto>($"/api/catalog/products/{productId}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(10m, customer.Balance);
        Assert.Equal(5, product.Stock);
    }

    private async Task<long> CreateCustomerAsync(string prefix)
    {
        var account = $"{prefix}-{Guid.NewGuid():N}"[..14];
        var response = await PostAsync<IdDto>("/api/customer/customers", new
        {
            account,
            nickname = prefix
        });

        return response.Id;
    }

    private async Task RechargeCustomerAsync(long customerId, decimal amount)
        => await PutAsync($"/api/customer/customers/{customerId}/recharge", new { amount });

    private async Task<long> CreateProductAsync(string name, decimal price, int stock)
    {
        var response = await PostAsync<IdDto>("/api/catalog/products", new
        {
            name = $"{name}-{Guid.NewGuid():N}"[..20],
            price,
            stock
        });

        return response.Id;
    }

    private async Task<long> CreateOrderAsync(long customerId, long productId, int quantity)
    {
        var response = await PostAsync<IdDto>("/api/ordering/orders", new
        {
            customerId,
            productId,
            quantity
        });

        return response.Id;
    }

    private async Task<OrderDto> WaitForOrderStatusAsync(long orderId, string expectedStatus)
    {
        for (var i = 0; i < 40; i++)
        {
            var order = await GetAsync<OrderDto>($"/api/ordering/orders/{orderId}");
            if (string.Equals(order.Status, expectedStatus, StringComparison.Ordinal))
            {
                return order;
            }

            await Task.Delay(500);
        }

        throw new TimeoutException($"Order {orderId} did not reach status '{expectedStatus}'.{Environment.NewLine}{fixture.GetOutput()}");
    }

    private async Task<TResponse> PostAsync<TResponse>(string uri, object payload)
    {
        using var response = await fixture.Client.PostAsJsonAsync(uri, payload);
        return await ReadAsAsync<TResponse>(response);
    }

    private async Task PutAsync(string uri, object payload)
    {
        using var response = await fixture.Client.PutAsJsonAsync(uri, payload);
        if (!response.IsSuccessStatusCode)
        {
            var content = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"PUT {uri} failed with {(int)response.StatusCode}.{Environment.NewLine}{content}");
        }
    }

    private async Task<TResponse> GetAsync<TResponse>(string uri)
    {
        using var response = await fixture.Client.GetAsync(uri);
        return await ReadAsAsync<TResponse>(response);
    }

    private async Task<TResponse> ReadAsAsync<TResponse>(HttpResponseMessage response)
    {
        var content = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Request failed with {(int)response.StatusCode}.{Environment.NewLine}{content}");
        }

        var result = JsonSerializer.Deserialize<TResponse>(content, _jsonOptions);
        return result ?? throw new InvalidOperationException($"Failed to deserialize response: {content}");
    }

    private sealed class IdDto
    {
        public long Id { get; set; }
    }

    private sealed class CustomerDto
    {
        public long Id { get; set; }
        public decimal Balance { get; set; }
    }

    private sealed class ProductDto
    {
        public long Id { get; set; }
        public int Stock { get; set; }
    }

    private sealed class OrderDto
    {
        public long Id { get; set; }
        public string Status { get; set; } = string.Empty;
        public bool CustomerCompensated { get; set; }
        public bool CatalogCompensated { get; set; }
        public bool CustomerCompensationRequested { get; set; }
        public bool CatalogCompensationRequested { get; set; }
        public string? CustomerFailureReason { get; set; }
        public string? CatalogFailureReason { get; set; }
        public long LastEventId { get; set; }
        public string? LastEventName { get; set; }
    }
}
