using System;
using System.IO;
using System.Runtime.Serialization;
using System.Text;
using System.Text.Json;
using Xunit;

namespace Unified.Tests
{
    [Serializable]
    public class TestContract
    {
        public UnifiedId Id { set; get; }
    }

    public class SerializeTests
    {
        [Fact]
        public void DataContractTest()
        {
            var contract = new TestContract { Id = new UnifiedId(8U) };
            var dcs = new DataContractSerializer(typeof(TestContract));
            using (var ms = new MemoryStream())
            {
                dcs.WriteObject(ms, contract);
                var arr = ms.ToArray();
                var txt = Encoding.UTF8.GetString(arr);
                Assert.Equal(358, arr.Length);

                ms.Position = 0;
                var deserialized = (TestContract)dcs.ReadObject(ms);
                Assert.Equal(contract.Id, deserialized.Id);
            }
        }

        [Fact]
        public void SerializationInfoTest()
        {
            var contract = new TestContract { Id = new UnifiedId(8U) };
            var info = new SerializationInfo(typeof(UnifiedId), new FormatterConverter());
            contract.Id.GetObjectData(info, default);
            var hash = info.GetUInt64("hash");
            Assert.Equal(contract.Id.ToUInt64(), hash);
        }

        [Fact]
        public void SystemTextTest()
        {
            var contract = new TestContract { Id = new UnifiedId(8U) };

            var options = new JsonSerializerOptions();
            options.Converters.Add(new UnifiedIdSystemJsonConverter());

            var json = System.Text.Json.JsonSerializer.Serialize(contract, options);
            Assert.Equal("{\"Id\":\"0000000000008\"}", json);
            
            var deserialized = System.Text.Json.JsonSerializer.Deserialize<TestContract>(json, options);
            Assert.Equal(contract.Id, deserialized.Id);
        }
    }

    public class UnifiedIdSystemJsonConverter : System.Text.Json.Serialization.JsonConverter<UnifiedId>
    {
        public override UnifiedId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return UnifiedId.Parse(reader.GetString());
        }

        public override void Write(Utf8JsonWriter writer, UnifiedId value, JsonSerializerOptions options)
        {
            writer?.WriteStringValue(value.ToString());
        }
    }
}
