using System;
using System.Buffers;
using System.Text;
using System.Text.Json;
using BenchmarkDotNet.Attributes;
using Unified;
using Unified.Json;

namespace Unified.Benchmarks
{
    /// <summary>
    /// Coverage benchmarks for the public UnifiedId hot paths. The Allocated column
    /// should stay at 0 B for everything except APIs that return a new string.
    /// </summary>
    [MemoryDiagnoser]
    public class UnifiedIdBenchmarks
    {
        private static readonly Guid SampleGuid = Guid.Parse("8dd02ad1-62cc-4015-9502-49658ba240ae");
        private static readonly byte[] SampleBytes =
        {
            0x8d, 0xd0, 0x2a, 0xd1, 0x62, 0xcc, 0x40, 0x15,
            0x95, 0x02, 0x49, 0x65, 0x8b, 0xa2, 0x40, 0xae,
        };

        private const string SampleText = "benchmark";
        private const ulong SampleUInt64 = 123456789UL;
        private const long SampleInt64 = -123456789L;

        private UnifiedId _id;
        private string _hex = string.Empty;
        private char[] _chars = Array.Empty<char>();
        private Utf8JsonWriter _writer = null!;
        private ArrayBufferWriter<byte> _buffer = null!;
        private byte[] _json = Array.Empty<byte>();
        private JsonSerializerOptions _options = null!;
        private UnifiedIdJsonConverter _converter = null!;

        [GlobalSetup]
        public void Setup()
        {
            _id = UnifiedId.FromGuid(SampleGuid);
            _hex = _id.ToString();
            _chars = new char[13];
            _buffer = new ArrayBufferWriter<byte>(1024);
            _writer = new Utf8JsonWriter(_buffer);
            _json = Encoding.UTF8.GetBytes($"\"{_hex}\"");
            _options = new JsonSerializerOptions();
            _converter = new UnifiedIdJsonConverter();
        }

        [Benchmark]
        public UnifiedId NewId() => UnifiedId.NewId();

        [Benchmark]
        public UnifiedId FromGuid() => UnifiedId.FromGuid(SampleGuid);

        [Benchmark]
        public UnifiedId FromBytes() => UnifiedId.FromBytes(SampleBytes);

        [Benchmark]
        public UnifiedId FromString() => UnifiedId.FromString(SampleText);

        [Benchmark]
        public UnifiedId FromUInt64() => UnifiedId.FromUInt64(SampleUInt64);

        [Benchmark]
        public UnifiedId FromInt64() => UnifiedId.FromInt64(SampleInt64);

        [Benchmark]
        public UnifiedId Parse() => UnifiedId.Parse(_hex);

        [Benchmark]
        public bool TryParse() => UnifiedId.TryParse(_hex, out _);

        [Benchmark]
        public bool TryParseSpan() => UnifiedId.TryParse(_hex.AsSpan(), null, out _);

        [Benchmark]
        public bool EqualsString() => _id.Equals(_hex);

        [Benchmark]
        public int GetHashCodeBenchmark() => _id.GetHashCode();

        [Benchmark]
        public bool TryFormat() => _id.TryFormat(_chars, out _, default, null);

        [Benchmark]
        public string ToStringBenchmark() => _id.ToString();

        [Benchmark]
        public string PartitionKey() => _id.PartitionKey();

        [Benchmark]
        public ulong PartitionNumber() => _id.PartitionNumber();

        [Benchmark]
        public string PartitionNumberAsString() => _id.PartitionNumberAsString();

        [Benchmark]
        public long ConverterWrite()
        {
            _buffer.Clear();
            _writer.Reset(_buffer);
            _converter.Write(_writer, _id, _options);
            _writer.Flush();
            return _buffer.WrittenCount;
        }

        [Benchmark]
        public UnifiedId ConverterRead()
        {
            var reader = new Utf8JsonReader(_json);
            if (!reader.Read())
            {
                throw new InvalidOperationException("Invalid JSON.");
            }

            return _converter.Read(ref reader, typeof(UnifiedId), _options);
        }
    }
}
