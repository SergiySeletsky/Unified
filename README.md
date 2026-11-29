# **Unified Id** - the identity of your data.

[![Pull Requests Welcome](https://img.shields.io/badge/PRs-welcome-brightgreen.svg?style=flat)](https://github.com/SergiySeletsky/Unified/compare)
[![Build](https://github.com/SergiySeletsky/Unified/workflows/Build/badge.svg)](https://github.com/SergiySeletsky/Unified/actions?query=workflow:Build)
[![Quality Gate Status](https://sonarcloud.io/api/project_badges/measure?project=unified&metric=alert_status)](https://sonarcloud.io/summary/overall?id=unified)
[![NuGet](https://img.shields.io/nuget/v/Unified)](https://www.nuget.org/packages/Unified)
[![Downloads](https://img.shields.io/nuget/dt/Unified.svg)](https://www.nuget.org/packages/Unified)

## Why

What is Unified Id?
If GUID is too heavy for your application but you need a random global Id that can be used as a string or long basic type, you are in right place.

What are the main advantages?

| Feature | Unified | GUID |
| ------ | ------ | ------ |
| Size | 8 byte (13 as string) | 16 byte (36 as string)
| Partitioning | Build-in | No, external can be added
| Collisions | ~2.7% chance at 1B IDs (50% at ~5.06B) | 50% at 2.7e18 IDs
| Cast | implicit(ulong, long, string); explicit Parse/ToString | explicit(byte[], Parse/ToString)
| Generate | Build-in(byte[], string, GUID) | No, only random NewGuid
| Null/Empty-handling | Empty is a value; Parse rejects null/blank | Exception

UnifiedId is a 64-bit FNV-1a value. At 1 billion IDs the chance of at least one collision is ~2.7%; at 10 billion it is ~93% (50% at ~5.06 billion). FNV-1a is not a cryptographic hash — do not use it for passwords, secrets or unguessable tokens. Use a 128-bit identifier when you need a larger collision budget or adversarial resistance.

## Getting started

Install the [NuGet package](https://www.nuget.org/packages/Unified) and write the following code:

```c#
using Unified;

class Program
{
    static void Main()
    {
        var id = UnifiedId.NewId(); // AFHUTVDSGUGVQ
    }
}
```

You have created your first Unified Id!

Want to use it as a string? `var id = UnifiedId.NewId().ToString();` or long? `long id = UnifiedId.NewId();`

Implicit conversions between `UnifiedId` and `string` are retained for backwards compatibility, so `string id = UnifiedId.NewId();` and `UnifiedId parsed = id;` still compile. New code should prefer `ToString()` and `Parse`/`TryParse` explicitly: the implicit string conversion maps null/blank to `Empty`, while `Parse` rejects them.

UnifiedId could be used as DDD ValueObject in your entities.

```c#
using System.Text.Json;
using Unified;
using Unified.Json;

class User
{
    public UnifiedId UserId { set; get; }
}

class Program
{
    static void Main()
    {
        var user = new User
        {
            UserId = UnifiedId.NewId()
        };

        var options = new JsonSerializerOptions();
        options.Converters.Add(new UnifiedIdJsonConverter());

        var json = JsonSerializer.Serialize(user, options); // { "UserId": "AFHUTVDSGUGVQ" }
    }
}
```

### JSON

The `Unified.Json` package contains the System.Text.Json converter (`UnifiedIdJsonConverter`). The old `Unified.Text.Json` package has been merged into `Unified.Json`.

```c#
using System.Text.Json;
using Unified.Json;

var options = new JsonSerializerOptions();
options.Converters.Add(new UnifiedIdJsonConverter());

var json = JsonSerializer.Serialize(user, options); // { "UserId": "AFHUTVDSGUGVQ" }
```

The converter also supports `UnifiedId` as a dictionary key. It writes the canonical 13-character HEX32 string and rejects JSON `null` and blank values.

`Unified.Json` 3.0.0 is System.Text.Json-only. The obsolete Newtonsoft.Json `UnifiedIdConverter` was removed; users who still need it can pin `Unified.Json` 2.0.1 or migrate to `UnifiedIdJsonConverter`.

### Modern .NET

On modern targets (`net10.0`) `UnifiedId` implements `IParsable<UnifiedId>`, `ISpanParsable<UnifiedId>`, `IFormattable` and `ISpanFormattable`, so it participates in generic parsing, ASP.NET Core model binding and allocation-free (`Span`-based) formatting — and can serve as the backing value for strongly-typed id libraries. The package multi-targets `netstandard2.0;net10.0`.

### Native AOT

The `Unified` and `Unified.Json` packages are built with `IsAotCompatible=true` on modern targets and `Directory.Build.props` promotes trim/AOT analyzer warnings to errors, so `UnifiedId` and the System.Text.Json converter stay reflection-free and work with `PublishAot`.

When using System.Text.Json in Native AOT, register `UnifiedIdJsonConverter` and supply source-generated metadata (`JsonSerializerContext`) for your containing types; reflection-based serialization is disabled by default in AOT. The converter itself is allocation-free on `net10.0`. `Unified.Json` 3.0.0 no longer depends on Newtonsoft.Json.

### Benchmarks

The `benchmarks/Unified.Benchmarks` project uses BenchmarkDotNet with `MemoryDiagnoser`:

```bash
dotnet run -c Release --project benchmarks/Unified.Benchmarks -- --filter "*" -j short
```

The core hot paths (`Parse`, `TryParse`, `TryFormat`, `Equals`, the factories, `PartitionNumber`, and the System.Text.Json converter) allocate **0 B**. APIs that return a new string (`ToString`, `PartitionKey`, `PartitionNumberAsString`) allocate only the resulting string. `test/Unified.Tests/AllocationTests.cs` enforces the 0-allocation paths in the test suite.

## How it works

```c#
using Unified;

class Program
{
    static void Main()
    {
        var guid = Guid.NewGuid();
        var id = UnifiedId.FromGuid(guid);
        var fnv = id.ToUInt64();
        Console.WriteLine($"{guid} => {fnv} => {id}");
        // 8dd02ad1-62cc-4015-9502-49658ba240ae => 15834445116674749764 => DNFPVU1LD2DA4
    }
}
```

Unified Id generates 64bit FNV-1a Id's based on GUID and converts it to HEX32 to use as string. FNV-1a is fast and non-cryptographic; do not use it for passwords, secrets or unguessable tokens.

![Algorithm](https://raw.githubusercontent.com/SergiySeletsky/Unified/master/docs/algorithm.png)

HEX32 is reversible, so you can convert it back from string to UInt64.
`ulong number = UnifiedId.Parse("DNFPVU1LD2DA4");`

Why FNV-1a 64bit? because it has the best space randomization in the case of GUID conversion, below is space representation.

![FNV-1a](https://raw.githubusercontent.com/SergiySeletsky/Unified/master/docs/fnv-1a-space.png)

Default method of generation is GUID based using method `var id = UnifiedId.NewId();`.

This value could be used as string converted in HEX32 consisting of two parts.

[KEY][UNIFIED_ID] KEY - Partition/Shard Key and UNIFIED_ID as Row Unified Key together used as the global identity.

You can also generate this Id as a 64-bit FNV-1a fingerprint (not cryptographic) using the following sources:

* `UnifiedId FromGuid(Guid id)`
* `UnifiedId FromBytes(byte[] bytes)`
* `UnifiedId FromString(string text)`
* `UnifiedId FromInt64(long number)`
* `UnifiedId FromUInt64(ulong number)`

Do you need sequential Id? `var id = new UnifiedId(DateTime.UtcNow.Ticks)`

Want to save partitioned data? It's easy...

```c#
using Unified;
using System;

class Program
{
    static void Main()
    {
        // Let's emulate the partitioned database.
        var db = new Dictionary<string, List<UnifiedId>>();

        // We will use 10M records, just to execute it fast.
        var all = 10000000; 
        for (var i = 0; i <= all; i++)
        {
            // Generate random Id.
            var id = UnifiedId.NewId();

            // Get it's partition key. Number of partitions could be customized, default 16K.
            var partition = id.PartitionKey();

            // Initialize partitions in your DB.
            if (!db.ContainsKey(partition))
            {
                db.Add(partition, new List<UnifiedId>());
            }

            // Add values to partitions.
            db[partition].Add(id);
        }
    }
}
```

Result:
```
DB Count             : 16384
Each item contain    : 610 elements +/-5%
```
64-bit FNV-1a has a birthday bound: ~2.7% chance of at least one collision at 1 billion IDs and ~93% at 10 billion. Treat 64-bit IDs as unsuitable when you need guaranteed uniqueness at that scale; handle collisions or use a 128-bit identifier.



© 2021 Serhii Seletskyi. All rights reserved.
