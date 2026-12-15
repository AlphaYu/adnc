using Adnc.Modulith.Catalog.Application.Contracts.Events;
using Adnc.Modulith.Customer.Application.Contracts.Events;
using Adnc.Modulith.Ordering.Application.Contracts.Events;

namespace Adnc.Modulith.AcceptanceTests.TestCases;

public sealed class ModulithAcceptanceTests(ModulithHostFixture fixture) : IClassFixture<ModulithHostFixture>
{
    private readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);
    private static long _eventIdSeed = DateTime.UtcNow.Ticks;

    [ModulithMySqlFact]
    public async Task Home_page_serves_the_interactive_modulith_demo()
    {
        using var response = await fixture.Client.GetAsync("/");
        Assert.True(response.IsSuccessStatusCode);
        var page = await response.Content.ReadAsStringAsync();
        Assert.Contains("ADNC Modulith Demo", page);
        Assert.Contains("href=\"/host/modulith/cap\"", page);
        Assert.Contains("Not started", page);
        Assert.Contains("Waiting for debit result", page);
        Assert.Contains("Waiting for stock result", page);
        Assert.Contains("Ready — balance:", page);
        Assert.Contains("Ready — stock:", page);
        Assert.Contains("Insufficient stock:", page);
        Assert.Contains("If the customer balance is sufficient, the order will still be submitted to demonstrate Saga compensation", page);
        Assert.False(string.IsNullOrWhiteSpace(response.Headers.GetValues("X-Correlation-Id").Single()));

        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Add("X-Correlation-Id", "modulith-ui-test");
        using var correlatedResponse = await fixture.Client.SendAsync(request);
        Assert.Equal("modulith-ui-test", correlatedResponse.Headers.GetValues("X-Correlation-Id").Single());
    }

    [ModulithMySqlFact]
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

    [ModulithMySqlFact]
    public async Task Order_creation_failure_rolls_back_order_and_cap_event_and_logs_failure()
    {
        var customerId = await CreateCustomerAsync("rollback");
        await RechargeCustomerAsync(customerId, 100m);
        var productId = await CreateProductAsync("rollback-product", 20m, 5);

        await fixture.ExecuteAsync("""
            CREATE TRIGGER `test_fail_order_update`
            BEFORE UPDATE ON `mod_ordering_order`
            FOR EACH ROW
            SIGNAL SQLSTATE '45000' SET MESSAGE_TEXT = 'Simulated order update failure'
            """);

        try
        {
            using var response = await fixture.Client.PostAsJsonAsync("/api/ordering/orders", new
            {
                customerId,
                productId,
                quantity = 1
            });

            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal(0, await fixture.ExecuteScalarAsync(
                "SELECT COUNT(*) FROM `mod_ordering_order` WHERE `customerid` = @customerId",
                ("@customerId", customerId)));
            Assert.Equal(0, await fixture.ExecuteScalarAsync(
                "SELECT COUNT(*) FROM `cap.published` WHERE `Name` = @eventName AND `Content` LIKE @contentPattern",
                ("@eventName", nameof(OrderSubmittedEvent)),
                ("@contentPattern", $"%{customerId}%")));
            await fixture.WaitForOperationLogAsync("Create order", customerId, succeed: false, TimeSpan.FromSeconds(15));
        }
        finally
        {
            await fixture.ExecuteAsync("DROP TRIGGER IF EXISTS `test_fail_order_update`");
        }
    }

    [ModulithMySqlFact]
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

    [ModulithMySqlFact]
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

    [ModulithMySqlFact]
    public async Task Host_restart_during_catalog_transaction_redelivers_event_and_order_converges_once()
    {
        var customerId = await CreateCustomerAsync("restart");
        await RechargeCustomerAsync(customerId, 100m);
        var productId = await CreateProductAsync("restart-product", 20m, 5);
        long orderId;

        await using (var productLock = await fixture.LockProductRowAsync(productId))
        {
            orderId = await CreateOrderAsync(customerId, productId, 1);
            await fixture.WaitForDatabaseLockWaitAsync(TimeSpan.FromSeconds(45));
            await fixture.StopHostAsync();
            await productLock.ReleaseAsync();
        }

        await fixture.StartHostAsync();
        var order = await WaitForOrderStatusAsync(orderId, OrderStatuses.Completed, attempts: 120);
        var customer = await GetAsync<CustomerDto>($"/api/customer/customers/{customerId}");
        var product = await GetAsync<ProductDto>($"/api/catalog/products/{productId}");

        Assert.Equal(80m, customer.Balance);
        Assert.Equal(4, product.Stock);
        Assert.Equal(OrderStatuses.Completed, order.Status);
    }

    [ModulithMySqlFact]
    public async Task Duplicate_refund_event_changes_customer_balance_and_transaction_log_once()
    {
        var customerId = await CreateCustomerAsync("refund-duplicate");
        await RechargeCustomerAsync(customerId, 100m);
        var productId = await CreateProductAsync("refund-duplicate-product", 20m, 5);
        var orderId = await CreateOrderAsync(customerId, productId, 1);
        await WaitForOrderStatusAsync(orderId, OrderStatuses.Completed);

        var eventId = NextEventId();
        var refundEvent = new CustomerBalanceRefundRequestedEvent
        {
            Id = eventId,
            EventSource = nameof(Duplicate_refund_event_changes_customer_balance_and_transaction_log_once),
            OrderId = orderId,
            CustomerId = customerId,
            Amount = 20m
        };
        await fixture.PublishTwiceAsync(refundEvent);
        await fixture.WaitForSuccessfulDeliveriesAsync<CustomerBalanceRefundRequestedEvent>(eventId, 2, TimeSpan.FromSeconds(45));

        var customer = await GetAsync<CustomerDto>($"/api/customer/customers/{customerId}");
        Assert.Equal(100m, customer.Balance);
        Assert.Equal(1, await fixture.ExecuteScalarAsync(
            "SELECT COUNT(*) FROM `mod_customer_refund_operation` WHERE `orderid` = @orderId",
            ("@orderId", orderId)));
        Assert.Equal(1, await fixture.ExecuteScalarAsync(
            "SELECT COUNT(*) FROM `mod_customer_transaction_log` WHERE `remark` = @remark",
            ("@remark", $"refund:{orderId}")));
        Assert.Equal(1, await CountTrackerEntriesAsync("mod_customer_eventtracker", "modulith.customer.balance-refund-requested.v1", eventId));
    }

    [ModulithMySqlFact]
    public async Task Duplicate_stock_restore_event_changes_product_stock_once()
    {
        var customerId = await CreateCustomerAsync("stock-duplicate");
        await RechargeCustomerAsync(customerId, 100m);
        var productId = await CreateProductAsync("stock-duplicate-product", 20m, 5);
        var orderId = await CreateOrderAsync(customerId, productId, 1);
        await WaitForOrderStatusAsync(orderId, OrderStatuses.Completed);

        var eventId = NextEventId();
        var restoreEvent = new ProductStockRestoreRequestedEvent
        {
            Id = eventId,
            EventSource = nameof(Duplicate_stock_restore_event_changes_product_stock_once),
            OrderId = orderId,
            ProductId = productId,
            Quantity = 1
        };
        await fixture.PublishTwiceAsync(restoreEvent);
        await fixture.WaitForSuccessfulDeliveriesAsync<ProductStockRestoreRequestedEvent>(eventId, 2, TimeSpan.FromSeconds(45));

        var product = await GetAsync<ProductDto>($"/api/catalog/products/{productId}");
        var order = await GetAsync<OrderDto>($"/api/ordering/orders/{orderId}");
        Assert.Equal(5, product.Stock);
        Assert.Equal(OrderStatuses.Completed, order.Status);
        Assert.Equal(1, await fixture.ExecuteScalarAsync(
            "SELECT COUNT(*) FROM `mod_catalog_stock_restore_operation` WHERE `orderid` = @orderId",
            ("@orderId", orderId)));
        Assert.Equal(1, await CountTrackerEntriesAsync("mod_catalog_eventtracker", "modulith.catalog.stock-restore-requested.v1", eventId));
    }

    [ModulithMySqlFact]
    public async Task Duplicate_refund_confirmation_preserves_compensation_status_and_last_event()
    {
        var customerId = await CreateCustomerAsync("refund-confirmation");
        await RechargeCustomerAsync(customerId, 100m);
        var productId = await CreateProductAsync("refund-confirmation-product", 20m, 0);
        var orderId = await CreateOrderAsync(customerId, productId, 1);
        await WaitForOrderStatusAsync(orderId, OrderStatuses.Compensated);

        var eventId = NextEventId();
        var refundedEvent = new CustomerBalanceRefundedEvent
        {
            Id = eventId,
            EventSource = nameof(Duplicate_refund_confirmation_preserves_compensation_status_and_last_event),
            OrderId = orderId,
            CustomerId = customerId,
            Amount = 20m
        };
        await fixture.PublishTwiceAsync(refundedEvent);
        await fixture.WaitForSuccessfulDeliveriesAsync<CustomerBalanceRefundedEvent>(eventId, 2, TimeSpan.FromSeconds(45));

        var order = await GetAsync<OrderDto>($"/api/ordering/orders/{orderId}");
        Assert.Equal(OrderStatuses.Compensated, order.Status);
        Assert.True(order.CustomerCompensated);
        Assert.Equal(eventId, order.LastEventId);
        Assert.Equal(nameof(CustomerBalanceRefundedEvent), order.LastEventName);
        Assert.Equal(1, await CountTrackerEntriesAsync("mod_ordering_eventtracker", "modulith.ordering.customer-balance-refunded.v1", eventId));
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

    private async Task<OrderDto> WaitForOrderStatusAsync(long orderId, string expectedStatus, int attempts = 40)
    {
        for (var i = 0; i < attempts; i++)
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

    private async Task<long> CountTrackerEntriesAsync(string table, string trackerName, long eventId)
        => await fixture.ExecuteScalarAsync(
            $"SELECT COUNT(*) FROM `{table}` WHERE `eventid` = @eventId AND `trackername` = @trackerName",
            ("@eventId", eventId),
            ("@trackerName", trackerName));

    private static long NextEventId() => Interlocked.Increment(ref _eventIdSeed);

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
