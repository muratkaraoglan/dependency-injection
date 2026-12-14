using OrderProcessing.Models;

namespace OrderProcessing.Services.Interfaces;

/// <summary>
/// Repository interface for order data access.
/// Demonstrates Singleton lifetime pattern.
/// </summary>
public interface IOrderRepository
{
    /// <summary>
    /// Saves an order result asynchronously and assigns a persistent order identifier.
    /// </summary>
    /// <param name="order">The order result to save (typically with <see cref="OrderResult.Id"/> unset).</param>
    /// <returns>The saved order with <see cref="OrderResult.Id"/> assigned.</returns>
    Task<OrderResult> SaveAsync(OrderResult order);

    /// <summary>
    /// Gets all saved order results.
    /// </summary>
    /// <returns>A read-only list of all order results.</returns>
    IReadOnlyList<OrderResult> GetAll();
}
