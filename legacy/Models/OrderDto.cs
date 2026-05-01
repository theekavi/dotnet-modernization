// LEGACY: Anemic DTOs with public setters and no validation.
// These shapes match the controllers' expectations directly.

using System;
using System.Collections.Generic;

namespace LegacyOrderApi.Models
{
    public class OrderDto
    {
        public int Id { get; set; }
        public string CustomerEmail { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<OrderItemDto> Items { get; set; }
    }

    public class OrderItemDto
    {
        public string Sku { get; set; }
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
    }
}
