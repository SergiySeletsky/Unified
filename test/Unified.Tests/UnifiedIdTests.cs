using System;
using Xunit;

namespace Unified.Tests
{
    public class UnifiedIdTests
    {
        [Fact]
        public void UnifiedIdTest()
        {
            var id = new UnifiedId();
            Assert.Equal(UnifiedId.Empty, id);

            id = new UnifiedId(long.MinValue);
            Assert.Equal("8000000000000", id.ToString());

            id = new UnifiedId(ulong.MaxValue - 1);
            Assert.Equal("FVVVVVVVVVVVU", id.ToString());

            id = new UnifiedId("FVVVVVVVVVVVU");
            Assert.Equal(ulong.MaxValue - 1, id.ToUInt64());

            Assert.Throws<FormatException>(() => new UnifiedId("FVVVVVVVVVVVUN"));
            Assert.Throws<FormatException>(() => new UnifiedId("FVVVVVVVVVVVW"));
        }

        [Fact]
        public void PartitionKeyTest()
        {
            var id = new UnifiedId("FVSRVVVVVVVVU");
            Assert.Equal("FVS", id.PartitionKey());
            Assert.Equal("FVSR", id.PartitionKey(4));
            Assert.Equal("000", UnifiedId.Empty.PartitionKey());
            Assert.Equal("0000", UnifiedId.Empty.PartitionKey(4));
            Assert.Throws<ArgumentOutOfRangeException>(() => id.PartitionKey(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => id.PartitionKey(20));
        }

        [Fact]
        public void PartitionNumberAsStringTest()
        {
            var id = new UnifiedId("FVSRVVVVVVVVU");
            Assert.Equal("9997", id.PartitionNumberAsString());
            Assert.Equal("099", id.PartitionNumberAsString(100));
            Assert.Equal("98", id.PartitionNumberAsString(99));
            Assert.Equal("2", id.PartitionNumberAsString(3));
            Assert.Throws<ArgumentOutOfRangeException>(() => id.PartitionNumberAsString(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => id.PartitionNumberAsString(uint.MaxValue));
        }

        [Fact]
        public void PartitionNumberTest()
        {
            var id = new UnifiedId("FVSRVVVVVVVVU");
            Assert.Equal(32761U, id.PartitionNumber());
            Assert.Equal(99U, id.PartitionNumber(100));
            Assert.Equal(98U, id.PartitionNumber(99));
            Assert.Equal(2U, id.PartitionNumber(3));
            Assert.Equal(32767U, new UnifiedId(ulong.MaxValue).PartitionNumber());
            Assert.Equal(0U, new UnifiedId(ulong.MaxValue).PartitionNumber(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => id.PartitionNumber(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => id.PartitionNumber(uint.MaxValue));
        }

        [Fact]
        public void ParseTest()
        {
            var id = new UnifiedId("FVVVVVVVVVVVU");
            var parsedId = UnifiedId.Parse(id.ToString());
            Assert.Equal(id, parsedId);

            Assert.Throws<FormatException>(() => UnifiedId.Parse(string.Empty));
            Assert.Throws<ArgumentNullException>(() => UnifiedId.Parse(null!));
            Assert.Equal(UnifiedId.Empty, UnifiedId.Parse("0000000000000"));
            Assert.Throws<FormatException>(() => UnifiedId.Parse("VVVVVVVVVVVVV"));
            Assert.Throws<FormatException>(() => UnifiedId.Parse("FVVVVVVVVVVVUN"));
            Assert.Throws<FormatException>(() => UnifiedId.Parse("FVVVVVVVVVVVW"));
            Assert.Throws<FormatException>(() => UnifiedId.Parse("GVVVVVVVVVVVU"));
            Assert.Throws<FormatException>(() => UnifiedId.Parse("WVVVVVVVVVVVU"));
        }

        [Fact]
        public void TryParseTest()
        {
            var id = new UnifiedId("FVVVVVVVVVVVU");
            var success = UnifiedId.TryParse(id.ToString(), out var parsedId);
            Assert.True(success);
            Assert.Equal(id, parsedId);

            Assert.True(UnifiedId.TryParse("0000000000000", out parsedId));
            Assert.Equal(UnifiedId.Empty, parsedId);
            Assert.False(UnifiedId.TryParse(string.Empty, out parsedId));
            Assert.Equal(UnifiedId.Empty, parsedId);
            Assert.False(UnifiedId.TryParse("VVVVVVVVVVVVV", out parsedId));
            Assert.Equal(UnifiedId.Empty, parsedId);
            Assert.False(UnifiedId.TryParse("FVVVVVVVVVVVUN", out parsedId));
            Assert.Equal(UnifiedId.Empty, parsedId);
            Assert.False(UnifiedId.TryParse("FVVVVVVVVVVVW", out parsedId));
            Assert.Equal(UnifiedId.Empty, parsedId);
            Assert.False(UnifiedId.TryParse("GVVVVVVVVVVVU", out parsedId));
            Assert.Equal(UnifiedId.Empty, parsedId);
            Assert.False(UnifiedId.TryParse("WVVVVVVVVVVVU", out parsedId));
            Assert.Equal(UnifiedId.Empty, parsedId);
        }

        [Fact]
        public void NewIdTest()
        {
            var id = UnifiedId.NewId();
            Assert.NotEqual(UnifiedId.Empty, id);
        }

        [Fact]
        public void FromBytesTest()
        {
            var id = UnifiedId.FromBytes(new byte[] { 10 });
            Assert.NotEqual(UnifiedId.Empty, id);
            var array = Array.Empty<byte>();
            Assert.Throws<ArgumentOutOfRangeException>(() => UnifiedId.FromBytes(array));
#pragma warning disable CS8604 // Possible null reference argument.
            array = null;
            Assert.Throws<ArgumentNullException>(() => UnifiedId.FromBytes(array));
#pragma warning restore CS8604 // Possible null reference argument.
        }

        [Fact]
        public void FromGuidTest()
        {
            var id = UnifiedId.FromGuid(Guid.NewGuid());
            Assert.NotEqual(UnifiedId.Empty, id);
            Assert.Throws<ArgumentOutOfRangeException>(() => UnifiedId.FromGuid(Guid.Empty));
        }

        [Fact]
        public void FromUInt64Test()
        {
            var id = UnifiedId.FromUInt64(ulong.MaxValue);
            Assert.NotEqual(ulong.MaxValue, id.ToUInt64());
            Assert.Throws<ArgumentOutOfRangeException>(() => UnifiedId.FromUInt64(0));
        }

        [Fact]
        public void FromInt64Test()
        {
            var id = UnifiedId.FromInt64(long.MinValue);
            Assert.NotEqual(long.MinValue, id.ToInt64());
            Assert.Throws<ArgumentOutOfRangeException>(() => UnifiedId.FromInt64(0));
        }

        [Fact]
        public void FromStringTest()
        {
            var id = UnifiedId.FromString(nameof(UnifiedId));
            Assert.NotEqual(nameof(UnifiedId), id.ToString());
            Assert.Throws<ArgumentException>(() => UnifiedId.FromString(string.Empty));
        }

        [Fact]
        public void GetObjectDataTest()
        {
            var id = UnifiedId.NewId();

            var info = new System.Runtime.Serialization.SerializationInfo(typeof(UnifiedId), new System.Runtime.Serialization.FormatterConverter());
            id.GetObjectData(info, default);
            var hash = info.GetUInt64("hash");
            Assert.Equal(id.ToUInt64(), hash);
        }

        [Fact]
        public void ToStringTest()
        {
            var testId = "FVVVVVVVVVVVU";
            var id = new UnifiedId(testId);
            Assert.Equal(testId, id.ToString());
        }

        [Fact]
        public void ToUInt64Test()
        {
            var id = new UnifiedId(ulong.MaxValue);
            Assert.Equal(ulong.MaxValue, id.ToUInt64());
        }

        [Fact]
        public void ToInt64Test()
        {
            var id = new UnifiedId(long.MinValue);
            Assert.Equal(long.MinValue, id.ToInt64());
        }

        [Fact]
        public void EqualsTest()
        {
            var id = UnifiedId.Parse("FVVVVVVVVVVVV");

            Assert.True(id.Equals("FVVVVVVVVVVVV"));
            Assert.True(id.Equals("fvvvvvvvvvvvv"));
            Assert.False(id.Equals("FVVVVVVVVVVVV\u00AD"));
            Assert.False(id.Equals("FVVVVVVVVVVV\u017F"));
            Assert.True(id.Equals(ulong.MaxValue));
            Assert.True(id.Equals(id.ToInt64()));
            Assert.True(id.Equals(id));

            Assert.True(id.Equals((object)"FVVVVVVVVVVVV"));
            Assert.True(id.Equals((object)ulong.MaxValue));
            Assert.True(id.Equals((object)id.ToInt64()));
            Assert.True(id.Equals((object)id));
            Assert.False(id.Equals(new object()));

            Assert.True(id == ulong.MaxValue);
            Assert.True(id == id.ToInt64());
            Assert.True(id == new UnifiedId(id.ToUInt64()));
            Assert.True(id == "FVVVVVVVVVVVV");
            Assert.True("FVVVVVVVVVVVV" == id);
            Assert.True(id == "fvvvvvvvvvvvv");
            Assert.False(id == "0000000000000");
            Assert.True(id != "0000000000000");
            Assert.True("0000000000000" != id);
        }

        [Fact]
        public void CastTest()
        {
            var id = UnifiedId.Parse("FVVVVVVVVVVVV");
            Assert.True(id == UnifiedId.Parse("FVVVVVVVVVVVV"));

            id = ulong.MaxValue;
            Assert.True(id == ulong.MaxValue);

            id = id.ToInt64();
            Assert.True(id == id.ToInt64());

            var str = id.ToString();
            Assert.Equal("FVVVVVVVVVVVV", str);

            string implicitString = id;
            Assert.Equal("FVVVVVVVVVVVV", implicitString);

            UnifiedId implicitId = implicitString;
            Assert.Equal(id, implicitId);

            UnifiedId fromNull = (string?)null;
            Assert.Equal(UnifiedId.Empty, fromNull);

            UnifiedId fromBlank = "   ";
            Assert.Equal(UnifiedId.Empty, fromBlank);

            Assert.Throws<FormatException>(() =>
            {
                UnifiedId invalid = "VVVVVVVVVVVVV";
                _ = invalid;
            });

            ulong num = id;
            Assert.True(num == ulong.MaxValue);

            long num2 = id;
            Assert.Equal(num2, id.ToInt64());
        }

        [Fact]
        public void GetHashCodeTest()
        {
            var id = UnifiedId.Parse("FVVVVVVVVVVVV");
            var id2 = new UnifiedId(ulong.MaxValue);
            Assert.Equal(id.GetHashCode(), id2.GetHashCode());
        }

        [Fact]
        public void CompareToTest()
        {
            var id = UnifiedId.Parse("FVVVVVVVVVVVU");
            var id2 = new UnifiedId(ulong.MaxValue - 1);
            Assert.Equal(0, id.CompareTo(id2));
            Assert.Equal(0, id.CompareTo(id2.ToString()));
            Assert.Equal(1, id.CompareTo(string.Empty));
            Assert.Equal(0, id.CompareTo(id2.ToInt64()));
            Assert.Equal(1, id.CompareTo(new object()));
            Assert.Equal(-1, id.CompareTo(ulong.MaxValue));
            Assert.Equal(-1, id.CompareTo(new UnifiedId(ulong.MaxValue)));
            Assert.Equal(1, id.CompareTo(UnifiedId.Empty));
        }

        [Fact]
        public void CloneTest()
        {
            var id = UnifiedId.NewId();
            Assert.Equal(id, id.Clone());
        }

        [Fact]
        public void ComparatorsTest()
        {
            var id1 = new UnifiedId(1);
            var id2 = new UnifiedId(2);
            Assert.True(id1 < id2);
            Assert.True(id1 <= id2);
            Assert.True(id2 > id1);
            Assert.True(id2 >= id1);

            Assert.False(id1 > id2);
            Assert.False(id1 >= id2);
            Assert.False(id2 < id1);
            Assert.False(id2 <= id1);
        }
    }
}
