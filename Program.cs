using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Running;
using JsonDeserializationBenchmark.Benchmarks;

/*
 * ╔═══════════════════════════════════════════════════════════════════════════════════════╗
 * ║     C# JSON DESERIALIZATION PERFORMANCE BENCHMARK                                      ║
 * ╠═══════════════════════════════════════════════════════════════════════════════════════╣
 * ║                                                                                        ║
 * ║  This benchmark compares different JSON/Binary deserialization approaches:             ║
 * ║                                                                                        ║
 * ║  JSON APPROACHES (ordered by typical performance):                                     ║
 * ║  ─────────────────────────────────────────────────────────────────────────────────────║
 * ║  1. System.Text.Json + Source Generator  → FASTEST JSON (no reflection!)              ║
 * ║  2. System.Text.Json + Utf8JsonReader    → Manual parsing, maximum control            ║
 * ║  3. System.Text.Json + Cached Options    → Good performance with options reuse        ║
 * ║  4. Utf8Json Library                     → High-performance UTF8 library              ║
 * ║  5. System.Text.Json (Reflection)        → Default, uses runtime reflection           ║
 * ║  6. Newtonsoft.Json                      → Feature-rich but slower                    ║
 * ║                                                                                        ║
 * ║  BINARY APPROACHES (even faster, but not human-readable):                             ║
 * ║  ─────────────────────────────────────────────────────────────────────────────────────║
 * ║  7. MemoryPack                           → Source-generated binary (FASTEST!)         ║
 * ║  8. MessagePack                          → Compact binary format                      ║
 * ║                                                                                        ║
 * ╚═══════════════════════════════════════════════════════════════════════════════════════╝
 */

Console.WriteLine(@"
╔══════════════════════════════════════════════════════════════════════════════╗
║              C# DESERIALIZATION PERFORMANCE BENCHMARK                        ║
║                                                                              ║
║  Comparing:                                                                  ║
║  • System.Text.Json (Reflection vs Source Generator)                         ║
║  • Newtonsoft.Json (JSON.NET)                                                ║
║  • Utf8Json                                                                  ║
║  • MessagePack (Binary)                                                      ║
║  • MemoryPack (Binary)                                                       ║
║                                                                              ║
║  Run in RELEASE mode for accurate results!                                   ║
╚══════════════════════════════════════════════════════════════════════════════╝
");

// Run benchmarks
var summary = BenchmarkRunner.Run<DeserializationBenchmarks>(
    ManualConfig.Create(DefaultConfig.Instance)
        .WithOptions(ConfigOptions.JoinSummary)
);

Console.WriteLine("\n\n");
Console.WriteLine("═══════════════════════════════════════════════════════════════════════════════");
Console.WriteLine("                         KEY TAKEAWAYS                                         ");
Console.WriteLine("═══════════════════════════════════════════════════════════════════════════════");
Console.WriteLine(@"
1. SOURCE GENERATORS are the key optimization for System.Text.Json!
   - Add [JsonSerializable(typeof(YourClass))] attribute
   - Pre-compiles serialization code at build time
   - No runtime reflection = faster + AOT friendly

2. ALWAYS cache JsonSerializerOptions!
   - Creating new options is expensive
   - Use static readonly instance

3. Deserialize from BYTES when possible!
   - Avoid string → UTF8 conversion overhead
   - Use ReadOnlySpan<byte> or byte[]

4. Consider BINARY formats for internal APIs:
   - MemoryPack: Fastest overall (source generated)
   - MessagePack: Good balance of speed and features

5. Newtonsoft.Json is slower but has more features:
   - Better polymorphism support
   - More configuration options
   - Use when features are needed, not performance
");

