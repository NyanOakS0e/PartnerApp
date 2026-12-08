using Eagle.Api.Messaging.Interfaces;
using Eagle.Contracts.Events;
using Microsoft.AspNetCore.Mvc;

namespace Eagle.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
public sealed class OrderController(IOrderEventPublisher publisher) : ControllerBase
{
    #region TestPublish
    [HttpPost("test-publish-sync")]
    public async Task<IActionResult> TestPublish(CancellationToken cancellationToken)
    {
        var message = new OrderCreatedEvent
        {
            EventId = Guid.NewGuid(),
            OrderId = Guid.NewGuid(),
            CustomerName = "Test Customer",
            Amount = 50000,
            CreatedAt = DateTime.UtcNow
        };

        await publisher.PublishAsync(message, cancellationToken);

        return Ok(new
        {
            Message = "OrderCreated event published successfully",
            Event = message
        });
    }
    #endregion
}
