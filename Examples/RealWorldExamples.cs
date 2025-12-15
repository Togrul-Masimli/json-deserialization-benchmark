using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JsonDeserializationBenchmark.Models;

namespace JsonDeserializationBenchmark.Examples;

/// <summary>
/// Real-world examples showing how to implement high-performance JSON serialization
/// Copy these patterns into your production code!
/// </summary>
public static partial class RealWorldExamples
{
    // ═══════════════════════════════════════════════════════════════════════════════
    // PATTERN 1: Global JsonSerializerOptions (ALWAYS DO THIS!)
    // ═══════════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// CRITICAL: Always reuse JsonSerializerOptions!
    /// Creating new options is expensive because it caches reflection data.
    /// </summary>
    public static class JsonOptions
    {
        // Use these throughout your application
        public static readonly JsonSerializerOptions Default = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
        
        public static readonly JsonSerializerOptions Indented = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };
    }
    
    // ═══════════════════════════════════════════════════════════════════════════════
    // PATTERN 2: Source Generator Context (FASTEST!)
    // ═══════════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// Define all your serializable types in one context.
    /// This generates optimized code at compile time.
    /// </summary>
    [JsonSourceGenerationOptions(
        WriteIndented = false,
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
    [JsonSerializable(typeof(ApiResponse<Person>))]
    [JsonSerializable(typeof(ApiResponse<List<Person>>))]
    [JsonSerializable(typeof(Person))]
    [JsonSerializable(typeof(List<Person>))]
    public partial class ApiJsonContext : JsonSerializerContext
    {
    }
    
    // Generic wrapper for API responses
    public class ApiResponse<T>
    {
        public bool Success { get; set; }
        public T? Data { get; set; }
        public string? Error { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
    
    // ═══════════════════════════════════════════════════════════════════════════════
    // PATTERN 3: High-Performance API Client
    // ═══════════════════════════════════════════════════════════════════════════════
    
    public class FastApiClient
    {
        private readonly HttpClient _httpClient;
        
        public FastApiClient(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }
        
        /// <summary>
        /// Fast GET using source-generated serializer
        /// </summary>
        public async Task<Person?> GetPersonAsync(int id)
        {
            var response = await _httpClient.GetAsync($"/api/persons/{id}");
            response.EnsureSuccessStatusCode();
            
            // Read as stream and deserialize with source gen context
            await using var stream = await response.Content.ReadAsStreamAsync();
            return await JsonSerializer.DeserializeAsync(
                stream, 
                ApiJsonContext.Default.Person);
        }
        
        /// <summary>
        /// Fast POST using source-generated serializer
        /// </summary>
        public async Task<ApiResponse<Person>?> CreatePersonAsync(Person person)
        {
            // Serialize to UTF8 bytes directly (avoids string allocation)
            var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(
                person, 
                ApiJsonContext.Default.Person);
            
            using var content = new ByteArrayContent(jsonBytes);
            content.Headers.ContentType = new("application/json");
            
            var response = await _httpClient.PostAsync("/api/persons", content);
            
            await using var stream = await response.Content.ReadAsStreamAsync();
            return await JsonSerializer.DeserializeAsync(
                stream, 
                ApiJsonContext.Default.ApiResponsePerson);
        }
    }
    
    // ═══════════════════════════════════════════════════════════════════════════════
    // PATTERN 4: Minimal API Endpoint Configuration (.NET 6+)
    // ═══════════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// Configure source generators in your Program.cs for ASP.NET Core
    /// </summary>
    public static class MinimalApiConfiguration
    {
        public static void ConfigureJsonOptions(/*IServiceCollection services*/)
        {
            // Example for Minimal APIs in Program.cs:
            /*
            builder.Services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.TypeInfoResolverChain.Insert(0, ApiJsonContext.Default);
            });
            */
        }
    }
    
    // ═══════════════════════════════════════════════════════════════════════════════
    // PATTERN 5: Streaming Large Collections
    // ═══════════════════════════════════════════════════════════════════════════════
    
    public static class StreamingSerializer
    {
        /// <summary>
        /// For very large collections, stream items one at a time to reduce memory
        /// </summary>
        public static async IAsyncEnumerable<Person> DeserializeStreamAsync(Stream jsonStream)
        {
            // This is an example pattern - actual implementation depends on JSON structure
            var persons = JsonSerializer.DeserializeAsyncEnumerable<Person>(
                jsonStream,
                JsonOptions.Default);
            
            await foreach (var person in persons)
            {
                if (person != null)
                    yield return person;
            }
        }
    }
    
    // ═══════════════════════════════════════════════════════════════════════════════
    // PATTERN 6: Caching Serialized Data
    // ═══════════════════════════════════════════════════════════════════════════════
    
    public class CachingRepository
    {
        // Simulated cache - use IDistributedCache or Redis in production
        private readonly Dictionary<string, byte[]> _cache = new();
        
        /// <summary>
        /// Cache serialized bytes directly to avoid re-serialization
        /// </summary>
        public void CachePerson(string key, Person person)
        {
            // Serialize once and cache the bytes
            var bytes = JsonSerializer.SerializeToUtf8Bytes(
                person, 
                ApiJsonContext.Default.Person);
            
            _cache[key] = bytes;
        }
        
        public Person? GetCachedPerson(string key)
        {
            if (_cache.TryGetValue(key, out var bytes))
            {
                // Deserialize from cached bytes
                return JsonSerializer.Deserialize(
                    bytes, 
                    ApiJsonContext.Default.Person);
            }
            return null;
        }
    }
    
    // ═══════════════════════════════════════════════════════════════════════════════
    // PATTERN 7: Custom Converters with Source Generators
    // ═══════════════════════════════════════════════════════════════════════════════
    
    /// <summary>
    /// You can still use custom converters with source generators
    /// </summary>
    public class DateOnlyConverter : JsonConverter<DateOnly>
    {
        public override DateOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return DateOnly.Parse(reader.GetString()!);
        }

        public override void Write(Utf8JsonWriter writer, DateOnly value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString("yyyy-MM-dd"));
        }
    }
    
    // Use with source generator:
    [JsonSourceGenerationOptions(
        Converters = new[] { typeof(DateOnlyConverter) })]
    [JsonSerializable(typeof(EventWithDate))]
    public partial class EventJsonContext : JsonSerializerContext
    {
    }
    
    public class EventWithDate
    {
        public string Name { get; set; } = string.Empty;
        public DateOnly EventDate { get; set; }
    }
}

