# C# Deserialization Performance Benchmark

A comprehensive benchmark comparing different JSON and binary deserialization approaches in C#/.NET 8.

## 🚀 Quick Start

```bash
cd JsonDeserializationBenchmark
dotnet restore
dotnet run -c Release
```

> ⚠️ Always run benchmarks in **Release** mode for accurate results!

## 📊 Approaches Compared

### JSON Serializers

| Approach | Reflection | Pre-compiled | Performance | Memory |
|----------|------------|--------------|-------------|--------|
| System.Text.Json (Reflection) | ✅ | ❌ | Medium | Medium |
| System.Text.Json (Source Gen) | ❌ | ✅ | **Fastest JSON** | Low |
| System.Text.Json (Utf8JsonReader) | ❌ | ✅ | Fast | Lowest |
| Newtonsoft.Json | ✅ | ❌ | Slow | High |
| Utf8Json | ❌ | ✅ | Fast | Low |

### Binary Serializers (Non-JSON)

| Approach | Format | Performance | Use Case |
|----------|--------|-------------|----------|
| MemoryPack | Binary | **Fastest Overall** | Internal APIs, Caching |
| MessagePack | Binary | Very Fast | Cross-language, Caching |

---

## 🎯 The Key Insight: Source Generators

The performance improvement you heard about is likely **Source Generators** in System.Text.Json. This feature pre-compiles serialization code at build time, eliminating runtime reflection.

### How to Enable Source Generators

**Step 1: Create a JsonSerializerContext**

```csharp
using System.Text.Json.Serialization;

[JsonSourceGenerationOptions(WriteIndented = false)]
[JsonSerializable(typeof(Person))]
[JsonSerializable(typeof(List<Person>))]
public partial class AppJsonSerializerContext : JsonSerializerContext
{
}
```

**Step 2: Use the Context**

```csharp
// Instead of this (uses reflection):
var person = JsonSerializer.Deserialize<Person>(json);

// Use this (source generated, no reflection):
var person = JsonSerializer.Deserialize(json, AppJsonSerializerContext.Default.Person);
```

### Benefits of Source Generators

1. **No Runtime Reflection** - Serialization code is generated at compile time
2. **AOT Friendly** - Works with NativeAOT compilation
3. **Faster Startup** - No JIT compilation of serialization code
4. **Lower Memory** - Reduced allocations
5. **Trimming Support** - Better tree-shaking for smaller deployments

---

## 🔥 Performance Tips

### 1. Always Cache JsonSerializerOptions

```csharp
// ❌ BAD - Creates new options every time (expensive!)
var result = JsonSerializer.Deserialize<Person>(json, new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
});

// ✅ GOOD - Reuse cached options
private static readonly JsonSerializerOptions Options = new()
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
};

var result = JsonSerializer.Deserialize<Person>(json, Options);
```

### 2. Deserialize from Bytes, Not Strings

```csharp
// ❌ Slower - Requires UTF8 encoding
string json = GetJsonString();
var result = JsonSerializer.Deserialize<Person>(json);

// ✅ Faster - Direct byte processing
byte[] jsonBytes = GetJsonBytes();
var result = JsonSerializer.Deserialize<Person>(jsonBytes);

// ✅ Even better - Use ReadOnlySpan<byte>
ReadOnlySpan<byte> jsonSpan = jsonBytes;
var result = JsonSerializer.Deserialize<Person>(jsonSpan);
```

### 3. Use Utf8JsonReader for Maximum Control

```csharp
var reader = new Utf8JsonReader(jsonBytes);
while (reader.Read())
{
    if (reader.TokenType == JsonTokenType.PropertyName)
    {
        var name = reader.GetString();
        reader.Read();
        // Handle each property manually
    }
}
```

### 4. Consider Binary Formats for Internal APIs

```csharp
// MemoryPack - Source generated, fastest overall
[MemoryPackable]
public partial class Person
{
    public string Name { get; set; }
    public int Age { get; set; }
}

byte[] bytes = MemoryPackSerializer.Serialize(person);
var result = MemoryPackSerializer.Deserialize<Person>(bytes);
```

---

## 📈 Expected Results

Typical benchmark results (your mileage may vary):

```
|                      Method |         Mean | Allocated |
|---------------------------- |-------------:|----------:|
| MemoryPack_Deserialize      |      45.2 ns |      64 B |
| MessagePack_Deserialize     |     112.3 ns |      64 B |
| STJ_SourceGen_FromBytes     |     198.5 ns |      64 B |
| STJ_Utf8JsonReader          |     215.7 ns |      64 B |
| Utf8Json_Deserialize        |     234.1 ns |      64 B |
| STJ_CachedOptions_FromBytes |     312.8 ns |      64 B |
| STJ_Reflection_FromBytes    |     356.2 ns |      64 B |
| Newtonsoft_CachedSettings   |     589.4 ns |     392 B |
| Newtonsoft                  |     612.8 ns |     424 B |
```

**Key observations:**
- Source Generators can be **40-70% faster** than reflection
- Binary formats (MemoryPack) can be **3-5x faster** than JSON
- Newtonsoft.Json allocates **6x more memory** than System.Text.Json

---

## 🏗️ Generation Modes

System.Text.Json Source Generators support different modes:

```csharp
// Default - Both metadata and serialization logic
[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Default)]

// Metadata only - Uses default converters
[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Metadata)]

// Serialization only - Best for write-heavy scenarios
[JsonSourceGenerationOptions(GenerationMode = JsonSourceGenerationMode.Serialization)]
```

---

## 🎭 When to Use Each Approach

| Scenario | Recommended Approach |
|----------|---------------------|
| Public REST API | System.Text.Json + Source Gen |
| Internal microservices | MemoryPack or MessagePack |
| Legacy code with JSON.NET | Keep Newtonsoft (migration cost) |
| Maximum flexibility | Newtonsoft.Json |
| AOT/Trimmed apps | System.Text.Json + Source Gen |
| Real-time/Gaming | MemoryPack |

---

## 📚 References

- [System.Text.Json Source Generation](https://learn.microsoft.com/en-us/dotnet/standard/serialization/system-text-json/source-generation)
- [MemoryPack GitHub](https://github.com/Cysharp/MemoryPack)
- [MessagePack-CSharp](https://github.com/MessagePack-CSharp/MessagePack-CSharp)
- [BenchmarkDotNet](https://benchmarkdotnet.org/)

## License

MIT

