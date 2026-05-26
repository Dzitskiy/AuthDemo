using Microsoft.AspNetCore.Authorization;

namespace AuthDemo.Api.Features.Orders;

public sealed class CanReadOrderRequirement : IAuthorizationRequirement;
