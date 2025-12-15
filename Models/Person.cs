using System.Text.Json.Serialization;
using MessagePack;
using MemoryPack;

namespace JsonDeserializationBenchmark.Models;

/// <summary>
/// Simple model for benchmarking
/// </summary>
[MessagePackObject]
[MemoryPackable]
public partial class Person
{
    [Key(0)]
    public int Id { get; set; }
    
    [Key(1)]
    public string FirstName { get; set; } = string.Empty;
    
    [Key(2)]
    public string LastName { get; set; } = string.Empty;
    
    [Key(3)]
    public int Age { get; set; }
    
    [Key(4)]
    public string Email { get; set; } = string.Empty;
    
    [Key(5)]
    public bool IsActive { get; set; }
    
    [Key(6)]
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// Complex nested model for more realistic benchmarking
/// </summary>
[MessagePackObject]
[MemoryPackable]
public partial class Order
{
    [Key(0)]
    public Guid OrderId { get; set; }
    
    [Key(1)]
    public string CustomerName { get; set; } = string.Empty;
    
    [Key(2)]
    public DateTime OrderDate { get; set; }
    
    [Key(3)]
    public List<OrderItem> Items { get; set; } = new();
    
    [Key(4)]
    public Address ShippingAddress { get; set; } = new();
    
    [Key(5)]
    public Address BillingAddress { get; set; } = new();
    
    [Key(6)]
    public decimal TotalAmount { get; set; }
    
    [Key(7)]
    public string Status { get; set; } = string.Empty;
    
    [Key(8)]
    public Dictionary<string, string> Metadata { get; set; } = new();
}

[MessagePackObject]
[MemoryPackable]
public partial class OrderItem
{
    [Key(0)]
    public int ProductId { get; set; }
    
    [Key(1)]
    public string ProductName { get; set; } = string.Empty;
    
    [Key(2)]
    public int Quantity { get; set; }
    
    [Key(3)]
    public decimal UnitPrice { get; set; }
    
    [Key(4)]
    public decimal Discount { get; set; }
}

[MessagePackObject]
[MemoryPackable]
public partial class Address
{
    [Key(0)]
    public string Street { get; set; } = string.Empty;
    
    [Key(1)]
    public string City { get; set; } = string.Empty;
    
    [Key(2)]
    public string State { get; set; } = string.Empty;
    
    [Key(3)]
    public string ZipCode { get; set; } = string.Empty;
    
    [Key(4)]
    public string Country { get; set; } = string.Empty;
}

