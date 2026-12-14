using OrderProcessing.Models;
using OrderProcessing.Services.Implementations;

namespace OrderProcessing.Tests.Services;

/// <summary>
/// Unit tests for InMemoryOrderRepository.
/// Tests repository functionality and Singleton behavior.
/// </summary>
public class InMemoryOrderRepositoryTests
{
    private readonly InMemoryOrderRepository repository = new();

    [Fact]
    public async Task SaveAsync_SavesOrder()
    {
        // Arrange
        var order = new OrderResult("PROD-001", 5, 50m);

        // Act
        var saved = await this.repository.SaveAsync(order);

        // Assert
        var allOrders = this.repository.GetAll();
        Assert.Single(allOrders);
        Assert.Equal(1, saved.Id);
        Assert.Equal(saved, allOrders[0]);
    }

    [Fact]
    public async Task SaveAsync_MultipleOrders_SavesAll()
    {
        // Arrange
        var order1 = new OrderResult("PROD-001", 5, 50m);
        var order2 = new OrderResult("PROD-002", 3, 30m);
        var order3 = new OrderResult("PROD-003", 10, 100m);

        // Act
        var saved1 = await this.repository.SaveAsync(order1);
        var saved2 = await this.repository.SaveAsync(order2);
        var saved3 = await this.repository.SaveAsync(order3);

        // Assert
        var allOrders = this.repository.GetAll();
        Assert.Equal(3, allOrders.Count);
        Assert.Equal(1, saved1.Id);
        Assert.Equal(2, saved2.Id);
        Assert.Equal(3, saved3.Id);
        Assert.Contains(saved1, allOrders);
        Assert.Contains(saved2, allOrders);
        Assert.Contains(saved3, allOrders);
    }

    [Fact]
    public async Task SaveAsync_AssignsCreatedAtFromConstructor()
    {
        var before = DateTime.UtcNow;
        var saved = await this.repository.SaveAsync(new OrderResult("PROD-001", 1, 10m));
        var after = DateTime.UtcNow;

        Assert.InRange(saved.CreatedAt, before, after);
    }

    [Fact]
    public void GetAll_EmptyRepository_ReturnsEmptyList()
    {
        // Act
        var result = this.repository.GetAll();

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetAll_ReturnsReadOnlyList()
    {
        // Arrange
        var order = new OrderResult("PROD-001", 5, 50m);
        await this.repository.SaveAsync(order);

        // Act
        var result = this.repository.GetAll();

        // Assert
        Assert.IsAssignableFrom<IReadOnlyList<OrderResult>>(result);
    }

}

