namespace AuthDemo.Api.Stores;

public sealed class InMemoryOrderStore
{
    private readonly IReadOnlyDictionary<string, DemoOrder> _orders =
        new Dictionary<string, DemoOrder>(StringComparer.OrdinalIgnoreCase)
        {
            ["order-1"] = new("order-1", "user", "Order owned by user"),
            ["order-2"] = new("order-2", "manager", "Order owned by manager"),
            ["order-3"] = new("order-3", "admin", "Order owned by admin")
        };

    public DemoOrder? FindById(string orderId)
    {
        return _orders.GetValueOrDefault(orderId);
    }
}
