using System;

namespace AdminFelulet
{
    public class Order
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; }
        public string ProductName { get; set; }
        public int ProductPrice { get; set; }
        public string Status { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}