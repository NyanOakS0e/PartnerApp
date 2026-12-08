using System;
using System.Collections.Generic;
using System.Text;

namespace Eagle.Contracts.Events
{
    public class OrderCreatedEvent
    {
        public Guid EventId { get; set; }
        public Guid OrderId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime CreatedAt { get; set; }


    }
}
