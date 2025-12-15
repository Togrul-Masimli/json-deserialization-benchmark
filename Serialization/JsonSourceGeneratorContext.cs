using System.Text.Json;
using System.Text.Json.Serialization;
using JsonDeserializationBenchmark.Models;

namespace JsonDeserializationBenchmark.Serialization;

/// <summary>
/// Source Generator Context for System.Text.Json
/// 
/// KEY CONCEPT: Source Generators pre-compile serialization code at build time.
/// This eliminates runtime reflection overhead, providing significant performance gains.
/// 
/// Benefits:
/// - No reflection at runtime (faster startup and execution)
/// - AOT (Ahead-of-Time) compilation friendly
/// - Reduced memory allocations
/// - Better trimming support for smaller deployment sizes
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = false,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    GenerationMode = JsonSourceGenerationMode.Default)] // Default = Metadata + Serialization
[JsonSerializable(typeof(Person))]
[JsonSerializable(typeof(Person[]))]
[JsonSerializable(typeof(List<Person>))]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(Order[]))]
[JsonSerializable(typeof(List<Order>))]
[JsonSerializable(typeof(OrderItem))]
[JsonSerializable(typeof(Address))]
public partial class AppJsonSerializerContext : JsonSerializerContext
{
}

/// <summary>
/// Metadata-only mode context - even faster for some scenarios
/// Only generates type metadata, uses default converters
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = false,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    GenerationMode = JsonSourceGenerationMode.Metadata)]
[JsonSerializable(typeof(Person))]
[JsonSerializable(typeof(Person[]))]
[JsonSerializable(typeof(List<Person>))]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(Order[]))]
[JsonSerializable(typeof(List<Order>))]
public partial class MetadataOnlyJsonContext : JsonSerializerContext
{
}

/// <summary>
/// Serialization-only mode context
/// Only generates serialization logic, no metadata
/// Best for write-heavy scenarios
/// </summary>
[JsonSourceGenerationOptions(
    WriteIndented = false,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    GenerationMode = JsonSourceGenerationMode.Serialization)]
[JsonSerializable(typeof(Person))]
[JsonSerializable(typeof(Person[]))]
[JsonSerializable(typeof(List<Person>))]
[JsonSerializable(typeof(Order))]
[JsonSerializable(typeof(Order[]))]
[JsonSerializable(typeof(List<Order>))]
public partial class SerializationOnlyJsonContext : JsonSerializerContext
{
}

