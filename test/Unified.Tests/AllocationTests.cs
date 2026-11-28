using System;
using System.Buffers;
using System.Text;
using System.Text.Json;
using Unified.Json;
using Xunit;

namespace Unified.Tests
{
    /// <summary>
    /// Guards the hot paths against managed allocations. These tests are intentionally
    /// written without LINQ/assertions inside the measured loop.
    /// </summary>
    public class AllocationTests
    {
        private static readonly Guid SampleGuid = Guid.Parse("8dd02ad1-62cc-4015-9502-49658ba240ae");
        private static readonly byte[] SampleBytes = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16 };
        private static readonly byte[] JsonBytes = Encoding.UTF8.GetBytes("\"DNFPVU1LD2DA4\"");
        private static readonly JsonSerializerOptions JsonOptions = new();
        private static readonly UnifiedIdJsonConverter JsonConverter = new();

        private readonly UnifiedId _id = UnifiedId.FromString("allocation-test");
        private readonly string _hex = UnifiedId.FromString("allocation-test").ToString();
        private readonly char[] _chars = new char[13];
        private readonly Utf8JsonWriter _writer;
        private readonly ArrayBufferWriter<byte> _buffer = new(1024);

        public AllocationTests()
        {
            _writer = new Utf8JsonWriter(_buffer);
        }

        private static long Measure(Action action)
        {
            action();

            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var i = 0; i < 1000; i++)
            {
                action();
            }

            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        [Fact]
        public void ParseAndTryParseDoNotAllocate()
        {
            Assert.Equal(0, Measure(() =>
            {
                if (!UnifiedId.TryParse(_hex, out _))
                {
                    throw new InvalidOperationException();
                }
            }));

            Assert.Equal(0, Measure(() => _ = UnifiedId.Parse(_hex)));
        }

        [Fact]
        public void FormatAndEqualityDoNotAllocate()
        {
            Assert.Equal(0, Measure(() => _ = _id.TryFormat(_chars, out _, default, null)));
            Assert.Equal(0, Measure(() => _ = _id.Equals(_hex)));
            Assert.Equal(0, Measure(() => _ = _id.GetHashCode()));
        }

        [Fact]
        public void FactoriesDoNotAllocate()
        {
            Assert.Equal(0, Measure(() => _ = UnifiedId.FromUInt64(123456789UL)));
            Assert.Equal(0, Measure(() => _ = UnifiedId.FromInt64(-123456789L)));
            Assert.Equal(0, Measure(() => _ = UnifiedId.FromGuid(SampleGuid)));
            Assert.Equal(0, Measure(() => _ = UnifiedId.FromString("allocation-test")));
            Assert.Equal(0, Measure(() => _ = UnifiedId.FromBytes(SampleBytes)));
            Assert.Equal(0, Measure(() => _ = UnifiedId.NewId()));
        }

        [Fact]
        public void PartitionNumberDoesNotAllocate()
        {
            Assert.Equal(0, Measure(() => _ = _id.PartitionNumber()));
        }

        [Fact]
        public void SystemTextJsonConverterDoesNotAllocate()
        {
            Assert.Equal(0, Measure(() =>
            {
                _buffer.Clear();
                _writer.Reset(_buffer);
                JsonConverter.Write(_writer, _id, JsonOptions);
                _writer.Flush();
            }));

            Assert.Equal(0, Measure(() =>
            {
                var reader = new Utf8JsonReader(JsonBytes);
                if (!reader.Read())
                {
                    throw new InvalidOperationException();
                }

                _ = JsonConverter.Read(ref reader, typeof(UnifiedId), JsonOptions);
            }));
        }
    }
}
