using AuthDemo.Api.Auth;
using AuthDemo.Api.Stores;
using Microsoft.AspNetCore.Authorization;

namespace AuthDemo.Api.Features.Orders;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/orders/{orderId}", async (
            string orderId,
            HttpContext context,
            InMemoryOrderStore orders,
            IAuthorizationService authorization) =>
        {
            var order = orders.FindById(orderId);
            if (order is null)
            {
                return Results.NotFound(new { Message = $"Order {orderId} was not found." });
            }

            var result = await authorization.AuthorizeAsync(
                context.User,
                order,
                new CanReadOrderRequirement());

            return result.Succeeded
                ? Results.Ok(order)
                : Results.Forbid();
        })
        .RequireAuthorization()
        .WithTags("09. Resource-based authorization")
        .WithSummary("Owner can read own order. Admin can read any order.");

        return app;
    }
}
