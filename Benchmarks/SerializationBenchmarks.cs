using System.Buffers;
using System.Text;
using System.Text.Json;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using JsonDeserializationBenchmark.Models;
using JsonDeserializationBenchmark.Serialization;
using MessagePack;
using MemoryPack;
using Newtonsoft.Json;

namespace JsonDeserializationBenchmark.Benchmarks;

/// <summary>
/// Serialization benchmarks to compare writing performance
/// </summary>
[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[RankColumn]
public class SerializationBenchmarks
{
    private Person _person = null!;
    private Order _order = null!;
    private List<Person> _personsList = null!;
    
    // Reusable buffer for Utf8JsonWriter
    private ArrayBufferWriter<byte> _bufferWriter = null!;
    
    private static readonly JsonSerializerOptions CachedOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };
    
    private static readonly JsonSerializerSettings NewtonsoftSettings = new()
    {
        NullValueHandling = NullValueHandling.Ignore
    };

    [GlobalSetup]
    public void Setup()
    {
        _person = new Person
        {
            Id = 1,
            FirstName = "John",
            LastName = "Doe",
            Age = 30,
            Email = "john.doe@example.com",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _order = CreateSampleOrder();
        
        _personsList = Enumerable.Range(1, 100).Select(i => new Person
        {
            Id = i,
            FirstName = $"User{i}",
            LastName = $"LastName{i}",
            Age = 20 + (i % 50),
            Email = $"user{i}@example.com",
            IsActive = i % 2 == 0,
            CreatedAt = DateTime.UtcNow.AddDays(-i)
        }).ToList();
        
        _bufferWriter = new ArrayBufferWriter<byte>(1024);
    }

    private static Order CreateSampleOrder()
    {
        return new Order
        {
            OrderId = Guid.NewGuid(),
            CustomerName = "Jane Smith",
            OrderDate = DateTime.UtcNow,
            Items = new List<OrderItem>
            {
                new() { ProductId = 1, ProductName = "Widget A", Quantity = 2, UnitPrice = 29.99m, Discount = 0.1m },
                new() { ProductId = 2, ProductName = "Widget B", Quantity = 1, UnitPrice = 49.99m, Discount = 0 },
                new() { ProductId = 3, ProductName = "Widget C", Quantity = 5, UnitPrice = 9.99m, Discount = 0.05m },
            },
            ShippingAddress = new Address
            {
                Street = "123 Main St",
                City = "Springfield",
                State = "IL",
                ZipCode = "62701",
                Country = "USA"
            },
            BillingAddress = new Address
            {
                Street = "456 Oak Ave",
                City = "Chicago",
                State = "IL",
                ZipCode = "60601",
                Country = "USA"
            },
            TotalAmount = 159.89m,
            Status = "Pending",
            Metadata = new Dictionary<string, string>
            {
                ["source"] = "web",
                ["campaign"] = "summer_sale",
                ["referrer"] = "google"
            }
        };
    }

    #region Simple Object Serialization

    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Serialize")]
    public string STJ_Serialize_Reflection()
    {
        return System.Text.Json.JsonSerializer.Serialize(_person);
    }
    
    [Benchmark]
    [BenchmarkCategory("Serialize")]
    public string STJ_Serialize_CachedOptions()
    {
        return System.Text.Json.JsonSerializer.Serialize(_person, CachedOptions);
    }
    
    [Benchmark]
    [BenchmarkCategory("Serialize")]
    public string STJ_Serialize_SourceGen()
    {
        return System.Text.Json.JsonSerializer.Serialize(_person, AppJsonSerializerContext.Default.Person);
    }
    
    [Benchmark]
    [BenchmarkCategory("Serialize")]
    public byte[] STJ_Serialize_SourceGen_ToBytes()
    {
        return System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(_person, AppJsonSerializerContext.Default.Person);
    }
    
    /// <summary>
    /// Using Utf8JsonWriter with a reusable buffer - minimal allocations
    /// </summary>
    [Benchmark]
    [BenchmarkCategory("Serialize")]
    public ReadOnlyMemory<byte> STJ_Serialize_Utf8JsonWriter()
    {
        _bufferWriter.Clear();
        using var writer = new Utf8JsonWriter(_bufferWriter);
        System.Text.Json.JsonSerializer.Serialize(writer, _person, AppJsonSerializerContext.Default.Person);
        return _bufferWriter.WrittenMemory;
    }
    
    [Benchmark]
    [BenchmarkCategory("Serialize")]
    public string Newtonsoft_Serialize()
    {
        return JsonConvert.SerializeObject(_person);
    }
    
    [Benchmark]
    [BenchmarkCategory("Serialize")]
    public string Newtonsoft_Serialize_CachedSettings()
    {
        return JsonConvert.SerializeObject(_person, NewtonsoftSettings);
    }
    
    [Benchmark]
    [BenchmarkCategory("Serialize")]
    public byte[] Utf8Json_Serialize()
    {
        return Utf8Json.JsonSerializer.Serialize(_person);
    }
    
    [Benchmark]
    [BenchmarkCategory("Serialize")]
    public byte[] MessagePack_Serialize()
    {
        return MessagePackSerializer.Serialize(_person);
    }
    
    [Benchmark]
    [BenchmarkCategory("Serialize")]
    public byte[] MemoryPack_Serialize()
    {
        return MemoryPackSerializer.Serialize(_person);
    }

    #endregion

    #region Complex Object Serialization

    [Benchmark]
    [BenchmarkCategory("SerializeComplex")]
    public string STJ_SerializeComplex_Reflection()
    {
        return System.Text.Json.JsonSerializer.Serialize(_order);
    }
    
    [Benchmark]
    [BenchmarkCategory("SerializeComplex")]
    public string STJ_SerializeComplex_SourceGen()
    {
        return System.Text.Json.JsonSerializer.Serialize(_order, AppJsonSerializerContext.Default.Order);
    }
    
    [Benchmark]
    [BenchmarkCategory("SerializeComplex")]
    public string Newtonsoft_SerializeComplex()
    {
        return JsonConvert.SerializeObject(_order);
    }
    
    [Benchmark]
    [BenchmarkCategory("SerializeComplex")]
    public byte[] Utf8Json_SerializeComplex()
    {
        return Utf8Json.JsonSerializer.Serialize(_order);
    }
    
    [Benchmark]
    [BenchmarkCategory("SerializeComplex")]
    public byte[] MessagePack_SerializeComplex()
    {
        return MessagePackSerializer.Serialize(_order);
    }
    
    [Benchmark]
    [BenchmarkCategory("SerializeComplex")]
    public byte[] MemoryPack_SerializeComplex()
    {
        return MemoryPackSerializer.Serialize(_order);
    }

    #endregion

    #region Collection Serialization

    [Benchmark]
    [BenchmarkCategory("SerializeList")]
    public string STJ_SerializeList_Reflection()
    {
        return System.Text.Json.JsonSerializer.Serialize(_personsList);
    }
    
    [Benchmark]
    [BenchmarkCategory("SerializeList")]
    public string STJ_SerializeList_SourceGen()
    {
        return System.Text.Json.JsonSerializer.Serialize(_personsList, AppJsonSerializerContext.Default.ListPerson);
    }
    
    [Benchmark]
    [BenchmarkCategory("SerializeList")]
    public string Newtonsoft_SerializeList()
    {
        return JsonConvert.SerializeObject(_personsList);
    }
    
    [Benchmark]
    [BenchmarkCategory("SerializeList")]
    public byte[] Utf8Json_SerializeList()
    {
        return Utf8Json.JsonSerializer.Serialize(_personsList);
    }
    
    [Benchmark]
    [BenchmarkCategory("SerializeList")]
    public byte[] MessagePack_SerializeList()
    {
        return MessagePackSerializer.Serialize(_personsList);
    }
    
    [Benchmark]
    [BenchmarkCategory("SerializeList")]
    public byte[] MemoryPack_SerializeList()
    {
        return MemoryPackSerializer.Serialize(_personsList);
    }

    #endregion
}

