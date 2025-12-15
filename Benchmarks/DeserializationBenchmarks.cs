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
/// Comprehensive benchmark comparing different deserialization approaches in C#
/// 
/// APPROACHES TESTED:
/// 
/// 1. System.Text.Json (Reflection) - Default behavior, uses reflection
/// 2. System.Text.Json (Source Generator) - Pre-compiled, fastest JSON option
/// 3. System.Text.Json (Metadata Only) - Source gen with metadata only mode
/// 4. System.Text.Json (Utf8JsonReader) - Manual low-level parsing
/// 5. System.Text.Json (Cached Options) - Reused JsonSerializerOptions
/// 6. Newtonsoft.Json - Classic JSON.NET
/// 7. Utf8Json - High-performance UTF8 JSON library
/// 8. MessagePack - Binary serialization (fastest, but not JSON)
/// 9. MemoryPack - Source-generated binary serialization
/// </summary>
[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[RankColumn]
public class DeserializationBenchmarks
{
    // Test data
    private string _personJson = null!;
    private string _orderJson = null!;
    private string _personsListJson = null!;
    
    // UTF8 bytes (avoid string allocation during benchmark)
    private byte[] _personJsonBytes = null!;
    private byte[] _orderJsonBytes = null!;
    private byte[] _personsListJsonBytes = null!;
    
    // Binary formats
    private byte[] _personMessagePack = null!;
    private byte[] _orderMessagePack = null!;
    private byte[] _personsListMessagePack = null!;
    
    private byte[] _personMemoryPack = null!;
    private byte[] _orderMemoryPack = null!;
    private byte[] _personsListMemoryPack = null!;
    
    // Cached options - IMPORTANT: Always reuse JsonSerializerOptions!
    private static readonly JsonSerializerOptions CachedOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };
    
    // Newtonsoft settings
    private static readonly JsonSerializerSettings NewtonsoftSettings = new()
    {
        NullValueHandling = NullValueHandling.Ignore
    };

    [GlobalSetup]
    public void Setup()
    {
        // Create test data
        var person = new Person
        {
            Id = 1,
            FirstName = "John",
            LastName = "Doe",
            Age = 30,
            Email = "john.doe@example.com",
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var order = CreateSampleOrder();
        var personsList = Enumerable.Range(1, 100).Select(i => new Person
        {
            Id = i,
            FirstName = $"User{i}",
            LastName = $"LastName{i}",
            Age = 20 + (i % 50),
            Email = $"user{i}@example.com",
            IsActive = i % 2 == 0,
            CreatedAt = DateTime.UtcNow.AddDays(-i)
        }).ToList();

        // Serialize to JSON strings
        _personJson = System.Text.Json.JsonSerializer.Serialize(person, CachedOptions);
        _orderJson = System.Text.Json.JsonSerializer.Serialize(order, CachedOptions);
        _personsListJson = System.Text.Json.JsonSerializer.Serialize(personsList, CachedOptions);
        
        // Convert to UTF8 bytes
        _personJsonBytes = Encoding.UTF8.GetBytes(_personJson);
        _orderJsonBytes = Encoding.UTF8.GetBytes(_orderJson);
        _personsListJsonBytes = Encoding.UTF8.GetBytes(_personsListJson);
        
        // Serialize to MessagePack
        _personMessagePack = MessagePackSerializer.Serialize(person);
        _orderMessagePack = MessagePackSerializer.Serialize(order);
        _personsListMessagePack = MessagePackSerializer.Serialize(personsList);
        
        // Serialize to MemoryPack
        _personMemoryPack = MemoryPackSerializer.Serialize(person);
        _orderMemoryPack = MemoryPackSerializer.Serialize(order);
        _personsListMemoryPack = MemoryPackSerializer.Serialize(personsList);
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

    #region Simple Object Deserialization

    // ═══════════════════════════════════════════════════════════════════════════
    // APPROACH 1: System.Text.Json with Reflection (Default)
    // ═══════════════════════════════════════════════════════════════════════════
    [Benchmark(Baseline = true)]
    [BenchmarkCategory("Simple")]
    public Person? STJ_Reflection()
    {
        return System.Text.Json.JsonSerializer.Deserialize<Person>(_personJson);
    }
    
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person? STJ_Reflection_FromBytes()
    {
        return System.Text.Json.JsonSerializer.Deserialize<Person>(_personJsonBytes);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // APPROACH 2: System.Text.Json with Cached Options
    // IMPORTANT: Creating new JsonSerializerOptions is expensive!
    // ═══════════════════════════════════════════════════════════════════════════
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person? STJ_CachedOptions()
    {
        return System.Text.Json.JsonSerializer.Deserialize<Person>(_personJson, CachedOptions);
    }
    
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person? STJ_CachedOptions_FromBytes()
    {
        return System.Text.Json.JsonSerializer.Deserialize<Person>(_personJsonBytes, CachedOptions);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // APPROACH 3: System.Text.Json with Source Generator (FASTEST JSON!)
    // Pre-compiles serialization code at build time - no runtime reflection
    // ═══════════════════════════════════════════════════════════════════════════
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person? STJ_SourceGen()
    {
        return System.Text.Json.JsonSerializer.Deserialize(_personJson, AppJsonSerializerContext.Default.Person);
    }
    
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person? STJ_SourceGen_FromBytes()
    {
        return System.Text.Json.JsonSerializer.Deserialize(_personJsonBytes, AppJsonSerializerContext.Default.Person);
    }
    
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person? STJ_SourceGen_MetadataOnly()
    {
        return System.Text.Json.JsonSerializer.Deserialize(_personJsonBytes, MetadataOnlyJsonContext.Default.Person);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // APPROACH 4: System.Text.Json with Utf8JsonReader (Manual Low-Level)
    // Maximum control, but more code to write
    // ═══════════════════════════════════════════════════════════════════════════
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person STJ_Utf8JsonReader()
    {
        var reader = new Utf8JsonReader(_personJsonBytes);
        return DeserializePersonManual(ref reader);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // APPROACH 5: Newtonsoft.Json (JSON.NET)
    // Classic library, feature-rich but slower
    // ═══════════════════════════════════════════════════════════════════════════
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person? Newtonsoft()
    {
        return JsonConvert.DeserializeObject<Person>(_personJson);
    }
    
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person? Newtonsoft_CachedSettings()
    {
        return JsonConvert.DeserializeObject<Person>(_personJson, NewtonsoftSettings);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // APPROACH 6: Utf8Json (High-performance library)
    // Optimized for UTF8, minimal allocations
    // ═══════════════════════════════════════════════════════════════════════════
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person? Utf8Json_Deserialize()
    {
        return Utf8Json.JsonSerializer.Deserialize<Person>(_personJsonBytes);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // APPROACH 7: MessagePack (Binary - Not JSON!)
    // Fastest binary serialization, compact format
    // ═══════════════════════════════════════════════════════════════════════════
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person? MessagePack_Deserialize()
    {
        return MessagePackSerializer.Deserialize<Person>(_personMessagePack);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // APPROACH 8: MemoryPack (Binary - Source Generated!)
    // Fastest overall, uses source generation for binary format
    // ═══════════════════════════════════════════════════════════════════════════
    [Benchmark]
    [BenchmarkCategory("Simple")]
    public Person? MemoryPack_Deserialize()
    {
        return MemoryPackSerializer.Deserialize<Person>(_personMemoryPack);
    }

    #endregion

    #region Complex Object Deserialization

    [Benchmark]
    [BenchmarkCategory("Complex")]
    public Order? STJ_Complex_Reflection()
    {
        return System.Text.Json.JsonSerializer.Deserialize<Order>(_orderJsonBytes);
    }
    
    [Benchmark]
    [BenchmarkCategory("Complex")]
    public Order? STJ_Complex_SourceGen()
    {
        return System.Text.Json.JsonSerializer.Deserialize(_orderJsonBytes, AppJsonSerializerContext.Default.Order);
    }
    
    [Benchmark]
    [BenchmarkCategory("Complex")]
    public Order? Newtonsoft_Complex()
    {
        return JsonConvert.DeserializeObject<Order>(_orderJson);
    }
    
    [Benchmark]
    [BenchmarkCategory("Complex")]
    public Order? Utf8Json_Complex()
    {
        return Utf8Json.JsonSerializer.Deserialize<Order>(_orderJsonBytes);
    }
    
    [Benchmark]
    [BenchmarkCategory("Complex")]
    public Order? MessagePack_Complex()
    {
        return MessagePackSerializer.Deserialize<Order>(_orderMessagePack);
    }
    
    [Benchmark]
    [BenchmarkCategory("Complex")]
    public Order? MemoryPack_Complex()
    {
        return MemoryPackSerializer.Deserialize<Order>(_orderMemoryPack);
    }

    #endregion

    #region Collection Deserialization (100 items)

    [Benchmark]
    [BenchmarkCategory("Collection")]
    public List<Person>? STJ_List_Reflection()
    {
        return System.Text.Json.JsonSerializer.Deserialize<List<Person>>(_personsListJsonBytes);
    }
    
    [Benchmark]
    [BenchmarkCategory("Collection")]
    public List<Person>? STJ_List_SourceGen()
    {
        return System.Text.Json.JsonSerializer.Deserialize(_personsListJsonBytes, AppJsonSerializerContext.Default.ListPerson);
    }
    
    [Benchmark]
    [BenchmarkCategory("Collection")]
    public List<Person>? Newtonsoft_List()
    {
        return JsonConvert.DeserializeObject<List<Person>>(_personsListJson);
    }
    
    [Benchmark]
    [BenchmarkCategory("Collection")]
    public List<Person>? Utf8Json_List()
    {
        return Utf8Json.JsonSerializer.Deserialize<List<Person>>(_personsListJsonBytes);
    }
    
    [Benchmark]
    [BenchmarkCategory("Collection")]
    public List<Person>? MessagePack_List()
    {
        return MessagePackSerializer.Deserialize<List<Person>>(_personsListMessagePack);
    }
    
    [Benchmark]
    [BenchmarkCategory("Collection")]
    public List<Person>? MemoryPack_List()
    {
        return MemoryPackSerializer.Deserialize<List<Person>>(_personsListMemoryPack);
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Manual deserialization using Utf8JsonReader for maximum performance
    /// This approach gives you the most control but requires more code
    /// </summary>
    private static Person DeserializePersonManual(ref Utf8JsonReader reader)
    {
        var person = new Person();
        
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.EndObject)
                break;

            if (reader.TokenType != JsonTokenType.PropertyName)
                continue;

            var propertyName = reader.GetString();
            reader.Read();

            switch (propertyName)
            {
                case "id":
                    person.Id = reader.GetInt32();
                    break;
                case "firstName":
                    person.FirstName = reader.GetString() ?? string.Empty;
                    break;
                case "lastName":
                    person.LastName = reader.GetString() ?? string.Empty;
                    break;
                case "age":
                    person.Age = reader.GetInt32();
                    break;
                case "email":
                    person.Email = reader.GetString() ?? string.Empty;
                    break;
                case "isActive":
                    person.IsActive = reader.GetBoolean();
                    break;
                case "createdAt":
                    person.CreatedAt = reader.GetDateTime();
                    break;
            }
        }

        return person;
    }

    #endregion
}

