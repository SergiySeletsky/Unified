using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Text;
#if NET8_0_OR_GREATER
using System.Buffers;
#endif

namespace Unified
{
    /// <summary>
    /// Represents Immutable Unified Identifier.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    [Serializable]
    public readonly struct UnifiedId : IComparable, ICloneable, ISerializable,
    IComparable<UnifiedId>, IEquatable<UnifiedId>,
    IComparable<string>, IEquatable<string>,
    IComparable<ulong>, IEquatable<ulong>,
    IComparable<long>, IEquatable<long>
#if NET8_0_OR_GREATER
    , ISpanParsable<UnifiedId>, ISpanFormattable
#endif
    {
        /// <summary>
        /// Empty UnifiedId.
        /// </summary>
        public static readonly UnifiedId Empty;

        /// <summary>
        /// HEX32 Length should be 13 symbols.
        /// </summary>
        private const byte Length = 13;

        /// <summary>
        /// Shift for (x32 >> 5 == 1) dimensions.
        /// </summary>
        private const byte X32Shift = 5;

        /// <summary>
        /// FNV x64 Prime https://en.wikipedia.org/wiki/Prime_number.
        /// </summary>
        private const ulong Prime = 1099511628211U;

        /// <summary>
        /// FNV x64 Offset basis.
        /// </summary>
        private const ulong Offset = 14695981039346656037U;

        // Set of symbols used for numeric dimensions encoding.
        private static readonly char[] Symbols = new char[32]
        {
            '0', '1', '2', '3', '4', '5', '6', '7', '8', '9', 'A', 'B', 'C', 'D', 'E', 'F',
            'G', 'H', 'I', 'J', 'K', 'L', 'M', 'N', 'O', 'P', 'Q', 'R', 'S', 'T', 'U', 'V'
        };

        // Immutable member variable.
        private readonly ulong hash;

        /// <summary>
        /// Initializes a new instance of the <see cref="UnifiedId"/> struct.
        /// </summary>
        /// <param name="hash">Hash.</param>
        public UnifiedId(ulong hash)
        {
            this.hash = hash;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="UnifiedId"/> struct.
        /// </summary>
        /// <param name="hash">Hash.</param>
        public UnifiedId(long hash)
        {
            this.hash = unchecked((ulong)hash);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="UnifiedId"/> struct.
        /// </summary>
        /// <param name="hex">UnifiedId HEX32.</param>
        public UnifiedId(string hex)
        {
            hash = Parse(hex);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="UnifiedId"/> struct.
        /// </summary>
        /// <param name="serializationInfo">SerializationInfo.</param>
        /// <param name="streamingContext">StreamingContext.</param>
        private UnifiedId(SerializationInfo serializationInfo, StreamingContext streamingContext)
        {
            hash = serializationInfo.GetUInt64(nameof(hash));
        }

        /// <summary>
        /// Implicit convert to ulong.
        /// </summary>
        /// <param name="id">UnifiedId.</param>
        public static implicit operator ulong(UnifiedId id) => id.hash;

        /// <summary>
        /// Explicit convert from ulong.
        /// </summary>
        /// <param name="hash">ulong hash.</param>
        public static implicit operator UnifiedId(ulong hash) => new UnifiedId(hash);

        /// <summary>
        /// Implicit convert to long.
        /// </summary>
        /// <param name="id">UnifiedId.</param>
        public static implicit operator long(UnifiedId id) => id.ToInt64();

        /// <summary>
        /// Implicit convert from long.
        /// </summary>
        /// <param name="hash">long hash.</param>
        public static implicit operator UnifiedId(long hash) => new UnifiedId(hash);

        /// <summary>
        /// Implicit convert to string.
        /// </summary>
        /// <param name="id">UnifiedId.</param>
        /// <remarks>Prefer the explicit <see cref="ToString()"/> call in new code.</remarks>
        public static implicit operator string(UnifiedId id) => id.ToString();

        /// <summary>
        /// Implicit convert from string.
        /// </summary>
        /// <param name="hex">UnifiedId HEX32.</param>
        /// <remarks>Null, empty and whitespace input converts to <see cref="Empty"/> for backwards compatibility.
        /// Prefer the explicit <see cref="Parse(string)"/> call when invalid input must throw.</remarks>
        public static implicit operator UnifiedId(string? hex) => hex is null || string.IsNullOrWhiteSpace(hex) ? Empty : Parse(hex);

        /// <summary>
        /// Equality operator.
        /// </summary>
        /// <param name="a">Left UnifiedId.</param>
        /// <param name="b">Right UnifiedId.</param>
        /// <returns>Result of equality boolean.</returns>
        public static bool operator ==(UnifiedId a, UnifiedId b)
        {
            return a.hash == b.hash;
        }

        /// <summary>
        /// Not equality operator.
        /// </summary>
        /// <param name="a">Left UnifiedId.</param>
        /// <param name="b">Right UnifiedId.</param>
        /// <returns>Result of equality boolean.</returns>
        public static bool operator !=(UnifiedId a, UnifiedId b)
        {
            return a.hash != b.hash;
        }

        /// <summary>
        /// Equality operator with a HEX32 string.
        /// </summary>
        /// <param name="a">Left UnifiedId.</param>
        /// <param name="b">Right HEX32 string.</param>
        /// <returns>Result of equality boolean.</returns>
        public static bool operator ==(UnifiedId a, string? b)
        {
            return a.Equals(b);
        }

        /// <summary>
        /// Not equality operator with a HEX32 string.
        /// </summary>
        /// <param name="a">Left UnifiedId.</param>
        /// <param name="b">Right HEX32 string.</param>
        /// <returns>Result of equality boolean.</returns>
        public static bool operator !=(UnifiedId a, string? b)
        {
            return !a.Equals(b);
        }

        /// <summary>
        /// Equality operator with a HEX32 string.
        /// </summary>
        /// <param name="a">Left HEX32 string.</param>
        /// <param name="b">Right UnifiedId.</param>
        /// <returns>Result of equality boolean.</returns>
        public static bool operator ==(string? a, UnifiedId b)
        {
            return b.Equals(a);
        }

        /// <summary>
        /// Not equality operator with a HEX32 string.
        /// </summary>
        /// <param name="a">Left HEX32 string.</param>
        /// <param name="b">Right UnifiedId.</param>
        /// <returns>Result of equality boolean.</returns>
        public static bool operator !=(string? a, UnifiedId b)
        {
            return !b.Equals(a);
        }

        /// <summary>
        /// Less equality operator.
        /// </summary>
        /// <param name="left">Left UnifiedId.</param>
        /// <param name="right">Right UnifiedId.</param>
        /// <returns>Result of equality boolean.</returns>
        public static bool operator <(UnifiedId left, UnifiedId right)
        {
            return left.CompareTo(right) < 0;
        }

        /// <summary>
        /// Less or equal equality operator.
        /// </summary>
        /// <param name="left">Left UnifiedId.</param>
        /// <param name="right">Right UnifiedId.</param>
        /// <returns>Result of equality boolean.</returns>
        public static bool operator <=(UnifiedId left, UnifiedId right)
        {
            return left.CompareTo(right) <= 0;
        }

        /// <summary>
        /// More equality operator.
        /// </summary>
        /// <param name="left">Left UnifiedId.</param>
        /// <param name="right">Right UnifiedId.</param>
        /// <returns>Result of equality boolean.</returns>
        public static bool operator >(UnifiedId left, UnifiedId right)
        {
            return left.CompareTo(right) > 0;
        }

        /// <summary>
        /// More or equal equality operator.
        /// </summary>
        /// <param name="left">Left UnifiedId.</param>
        /// <param name="right">Right UnifiedId.</param>
        /// <returns>Result of equality boolean.</returns>
        public static bool operator >=(UnifiedId left, UnifiedId right)
        {
            return left.CompareTo(right) >= 0;
        }

        /// <summary>
        /// Get uniform virtual partition for UnifiedId.
        /// </summary>
        /// <param name="length">Partitioning key length. Default range 16K partitions 000-FVV.</param>
        /// <returns>Uniform virtual partition.</returns>
        public string PartitionKey(byte length = 3)
        {
            if (length == 0 || length >= Length)
            {
                throw new ArgumentOutOfRangeException(nameof(length), $"Argument {nameof(length)} is out of range, allowed value from 1 to 12.");
            }

            return NewHex(hash, length);
        }

        /// <summary>
        /// Get fixed-string virtual partition for UnifiedId. Slower but provide partition count configuration. 
        /// </summary>
        /// <param name="count">Partition count. Default range 0000-9998.</param>
        /// <returns>Fixed-string virtual partition.</returns>
        public string PartitionNumberAsString(uint count = 9999)
        {
            var partition = PartitionNumber(count);
            var digits = Convert.ToInt32(Math.Floor(Math.Log10(count)) + 1);
#if NET8_0_OR_GREATER
            Span<char> buffer = stackalloc char[20];
            partition.TryFormat(buffer, out var written, default, CultureInfo.InvariantCulture);

            if (written >= digits)
            {
                return new string(buffer[..written]);
            }

            Span<char> padded = stackalloc char[digits];
            padded[..(digits - written)].Fill('0');
            buffer[..written].CopyTo(padded[(digits - written)..]);
            return new string(padded);
#else
            return partition.ToString(CultureInfo.InvariantCulture).PadLeft(digits, '0');
#endif
        }

        /// <summary>
        /// Get numbered virtual partition for UnifiedId. Provide partition count configuration. 
        /// </summary>
        /// <param name="count">Partition count.</param>
        /// <returns>Numeric virtual partition in the range 0..count-1. Default range 0-32767.</returns>
        public ulong PartitionNumber(uint count = 32768)
        {
            if (count == 0 || count > ushort.MaxValue)
            {
                throw new ArgumentOutOfRangeException($"Argument {nameof(count)} is out of range, allowed value from 1 to {ushort.MaxValue}.");
            }

            if (count == 1)
            {
                return 0;
            }

            var bucket = hash / (ulong.MaxValue / count);
            return bucket < count ? bucket : count - 1;
        }

        /// <summary>
        /// Parse UnifiedId HEX32 to UnifiedId. throws exception if invalid.
        /// </summary>
        /// <param name="hex">HEX.</param>
        /// <returns>UnifiedId.</returns>
        public static UnifiedId Parse(string hex)
        {
            if (hex is null)
            {
                throw new ArgumentNullException(nameof(hex));
            }

            if (TryParse(hex, out var id))
            {
                return id;
            }

            throw new FormatException($"Argument '{nameof(hex)}'({hex}) should be 13 HEX32 symbols from '0' to 'V' with the first symbol from '0' to 'F'.");
        }

        /// <summary>
        /// TryParse UnifiedId HEX32 to UnifiedId.
        /// </summary>
        /// <param name="hex">HEX.</param>
        /// <param name="id">UnifiedId.</param>
        /// <returns>UnifiedId.</returns>
        public static bool TryParse(string? hex, out UnifiedId id)
        {
            if (hex is null || hex.Length != Length)
            {
                id = Empty;
                return false;
            }

            ulong decoded = 0;
            for (byte grade = 0; grade < Length; grade++)
            {
                var index = SymbolIndex(hex[grade]);
                if (index < 0 || (grade == 0 && index >= 16))
                {
                    id = Empty;
                    return false;
                }

                decoded += (ulong)index << (X32Shift * (Length - grade - 1));
            }

            id = new UnifiedId(decoded);
            return true;
        }

        /// <summary>
        /// Generate x64 FNV hash based on random GUID.
        /// </summary>
        /// <returns>UnifiedId.</returns>
        public static UnifiedId NewId()
        {
            return FromGuid(Guid.NewGuid());
        }

        /// <summary>
        /// Generates new UnifiedId from byte[].
        /// </summary>
        /// <param name="bytes">Array of bytes to generate new hash.</param>
        /// <returns>UnifiedId.</returns>
        public static UnifiedId FromBytes(byte[] bytes)
        {
            if (bytes == null)
            {
                throw new ArgumentNullException(nameof(bytes));
            }

            if (bytes.Length == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(bytes), $"Argument {nameof(bytes)} should not be empty.");
            }

            return new UnifiedId(NewHash(bytes));
        }

        /// <summary>
        /// Generates new UnifiedId from byte[].
        /// </summary>
        /// <param name="id">GUID to generate new hash.</param>
        /// <returns>UnifiedId.</returns>
        public static UnifiedId FromGuid(Guid id)
        {
            if(id == Guid.Empty)
            {
                throw new ArgumentOutOfRangeException(nameof(id), $"Argument {nameof(id)} should not be empty.");
            }
#if NET8_0_OR_GREATER
            Span<byte> bytes = stackalloc byte[16];
            _ = id.TryWriteBytes(bytes);
            return new UnifiedId(NewHash(bytes));
#else
            return FromBytes(id.ToByteArray());
#endif
        }

        /// <summary>
        /// Generate new UnifiedId from UInt64.
        /// </summary>
        /// <returns>UnifiedId.</returns>
        public static UnifiedId FromUInt64(ulong number)
        {
            if (number == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(number), $"Argument {nameof(number)} should not be 0.");
            }

            return new UnifiedId(NewHash(number));
        }

        /// <summary>
        /// Generate new UnifiedId from Int64.
        /// </summary>
        /// <returns>UnifiedId.</returns>
        public static UnifiedId FromInt64(long number)
        {
            if (number == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(number), $"Argument {nameof(number)} should not be 0.");
            }

            return new UnifiedId(NewHash(unchecked((ulong)number)));
        }

        /// <summary>
        /// Generates new UnifiedId from UTF8 text.
        /// </summary>
        /// <param name="text">UTF8 Text to generate new hash.</param>
        /// <returns>UnifiedId.</returns>
        public static UnifiedId FromString(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                throw new ArgumentException($"Argument {nameof(text)} should not be empty or whitespace.", nameof(text));
            }
#if NET8_0_OR_GREATER
            var maxBytes = Encoding.UTF8.GetMaxByteCount(text.Length);
            if (maxBytes <= 256)
            {
                Span<byte> buffer = stackalloc byte[256];
                var written = Encoding.UTF8.GetBytes(text, buffer);
                return new UnifiedId(NewHash(buffer[..written]));
            }

            var rented = ArrayPool<byte>.Shared.Rent(maxBytes);
            try
            {
                var written = Encoding.UTF8.GetBytes(text, rented);
                return new UnifiedId(NewHash(rented.AsSpan(0, written)));
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(rented);
            }
#else
            var bytes = Encoding.UTF8.GetBytes(text);
            return FromBytes(bytes);
#endif
        }

        /// <summary>
        /// GetObjectData.
        /// </summary>
        /// <param name="info">SerializationInfo.</param>
        /// <param name="context">StreamingContext.</param>
        public void GetObjectData(SerializationInfo info, StreamingContext context)
        {
            if (info is null)
            {
                throw new ArgumentNullException(nameof(info));
            }

            info.AddValue(nameof(hash), hash, typeof(ulong));
        }

        /// <inheritdoc/>
        public override string ToString()
        {
            return NewHex(hash);
        }

#if NET8_0_OR_GREATER
        /// <inheritdoc/>
        /// <remarks>The <paramref name="format"/> and <paramref name="formatProvider"/> are ignored: UnifiedId has a single canonical HEX32 representation.</remarks>
        public string ToString(string? format, IFormatProvider? formatProvider)
        {
            return NewHex(hash);
        }
#endif

        /// <summary>
        /// Returns UInt64.
        /// </summary>
        /// <returns>ULong hash.</returns>
        public ulong ToUInt64()
        {
            return hash;
        }

        /// <summary>
        /// Return Long hash with space negative shift.
        /// </summary>
        /// <returns>Long hash.</returns>
        public long ToInt64()
        {
            return unchecked((long)hash);
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            if (obj is ulong castedUInt64)
            {
                return Equals(castedUInt64);
            }
            if (obj is long castedInt64)
            {
                return Equals(castedInt64);
            }
            if (obj is string castedString)
            {
                return Equals(castedString);
            }
            if (obj is UnifiedId castedUnifiedId)
            {
                return Equals(castedUnifiedId);
            }

            return false;
        }

        /// <inheritdoc/>
        public bool Equals(UnifiedId other)
        {
            return this.hash.Equals(other.hash);
        }

        /// <inheritdoc/>
        public bool Equals(string? other)
        {
            if (other is null || other.Length != Length)
            {
                return false;
            }

            for (byte grade = 0; grade < Length; grade++)
            {
                var slice = hash >> (X32Shift * (Length - grade - 1));
                var expected = (int)(slice & 31);

                if (SymbolIndex(other[grade]) != expected)
                {
                    return false;
                }
            }

            return true;
        }

        /// <inheritdoc/>
        public bool Equals(ulong other)
        {
            return hash.Equals(other);
        }

        /// <inheritdoc/>
        public bool Equals(long other)
        {
            return ToInt64().Equals(other);
        }

        /// <inheritdoc/>
        public int CompareTo(object? obj)
        {
            return obj switch
            {
                UnifiedId other => CompareTo(other),
                ulong other => CompareTo(other),
                long other => CompareTo(other),
                string other => CompareTo(other),
                _ => 1,
            };
        }

        /// <inheritdoc/>
        public int CompareTo(UnifiedId other)
        {
            if (this.hash < other.hash)
            {
                return -1;
            }

            if (this.hash > other.hash)
            {
                return 1;
            }

            return 0;
        }

        /// <inheritdoc/>
        public int CompareTo(string? other)
        {
            if (!TryParse(other, out var parsed))
            {
                return 1;
            }

            return hash.CompareTo(parsed.hash);
        }

        /// <inheritdoc/>
        public int CompareTo(ulong other)
        {
            return hash.CompareTo(other);
        }

        /// <inheritdoc/>
        public int CompareTo(long other)
        {
            return ToInt64().CompareTo(other);
        }

        /// <inheritdoc/>
        public override int GetHashCode()
        {
            return hash.GetHashCode();
        }

        /// <inheritdoc/>
        public object Clone()
        {
            return new UnifiedId(this.hash);
        }

        /// <summary>
        /// Generate x64 FNV hash based on data bytes.
        /// </summary>
        /// <param name="bytes">Array of bytes.</param>
        /// <returns>ulong hash.</returns>
#if NET8_0_OR_GREATER
        private static ulong NewHash(ReadOnlySpan<byte> bytes)
#else
        private static ulong NewHash(byte[] bytes)
#endif
        {
            var fnv = Offset; // FNV offset basis

            foreach (var @byte in bytes)
            {
                fnv ^= @byte;
                fnv *= Prime; // FNV prime
            }

            return fnv;
        }

        /// <summary>
        /// Generate x64 FNV hash from a 64-bit value using its little-endian bytes.
        /// </summary>
        private static ulong NewHash(ulong number)
        {
            var fnv = Offset;

            for (var i = 0; i < 8; i++)
            {
                fnv ^= (byte)number;
                fnv *= Prime;
                number >>= 8;
            }

            return fnv;
        }

        /// <summary>
        /// Generate HEX32 from ulong hash.
        /// </summary>
        /// <param name="hash">Hash.</param>
        /// <param name="length">Length of HEX32. Should be 13 for full x32 encode.</param>
        /// <returns>HEX32.</returns>
        private static string NewHex(ulong hash, byte length = Length)
        {
#if NET8_0_OR_GREATER
            return string.Create(length, (hash, length), static (chars, state) =>
            {
                var (value, len) = state;
                for (byte grade = 0; grade < len; grade++)
                {
                    // slice = hash >> slice(shift * grade)
                    var slice = value >> (X32Shift * (Length - grade - 1));

                    // index = slice & 31 = (32(1<<shift) - 1)
                    var index = (byte)(slice & 31);
                    chars[grade] = Symbols[index];
                }
            });
#else
            if (hash == 0)
            {
                return new string('0', length);
            }

            var hex = new char[length];
            for (byte grade = 0; grade < length; grade++)
            {
                // slice = hash >> slice(shift * grade)
                var slice = hash >> (X32Shift * (Length - grade - 1));

                // index = slice & 31 = (32(1<<shift) - 1)
                var index = (byte)(slice & 31);
                hex[grade] = Symbols[index];
            }

            return new string(hex);
#endif
        }

        /// <summary>
        /// Maps a HEX32 symbol to its 0..31 value. Only ASCII is accepted.
        /// </summary>
        private static int SymbolIndex(char value)
        {
            if (value > 0x7F)
            {
                return -1;
            }

            return Array.LastIndexOf(Symbols, char.ToUpperInvariant(value));
        }

#if NET8_0_OR_GREATER
        /// <inheritdoc/>
        /// <remarks>The <paramref name="provider"/> is ignored: UnifiedId has a single canonical HEX32 representation.</remarks>
        public static UnifiedId Parse(string s, IFormatProvider? provider)
        {
            return Parse(s);
        }

        /// <inheritdoc/>
        /// <remarks>The <paramref name="provider"/> is ignored: UnifiedId has a single canonical HEX32 representation.</remarks>
        public static bool TryParse(string? s, IFormatProvider? provider, out UnifiedId result)
        {
            return TryParse(s, out result);
        }

        /// <inheritdoc/>
        /// <remarks>The <paramref name="provider"/> is ignored: UnifiedId has a single canonical HEX32 representation.</remarks>
        public static UnifiedId Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
        {
            if (TryParse(s, provider, out var result))
            {
                return result;
            }

            // Invalid input throws the descriptive FormatException from the string overload.
            // Only the (rare) non-happy path allocates.
            return Parse(s.ToString());
        }

        /// <inheritdoc/>
        /// <remarks>The <paramref name="provider"/> is ignored: UnifiedId has a single canonical HEX32 representation.</remarks>
        public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out UnifiedId result)
        {
            result = Empty;

            if (s.Length != Length)
            {
                return false;
            }

            ulong decoded = 0;
            for (byte grade = 0; grade < Length; grade++)
            {
                var index = SymbolIndex(s[grade]);

                // Every symbol must be in the alphabet; the first symbol is limited to the low 16 (0-F).
                if (index == -1 || (grade == 0 && index >= 16))
                {
                    return false;
                }

                decoded += (ulong)index << (X32Shift * (Length - grade - 1));
            }

            result = new UnifiedId(decoded);
            return true;
        }

        /// <inheritdoc/>
        /// <remarks>The <paramref name="format"/> and <paramref name="provider"/> are ignored: UnifiedId has a single canonical HEX32 representation. Requires a destination of at least 13 characters.</remarks>
        public bool TryFormat(Span<char> destination, out int charsWritten, ReadOnlySpan<char> format, IFormatProvider? provider)
        {
            if (destination.Length < Length)
            {
                charsWritten = 0;
                return false;
            }

            if (hash == 0)
            {
                destination.Slice(0, Length).Fill('0');
                charsWritten = Length;
                return true;
            }

            for (byte grade = 0; grade < Length; grade++)
            {
                var slice = hash >> (X32Shift * (Length - grade - 1));
                var index = (byte)(slice & 31);
                destination[grade] = Symbols[index];
            }

            charsWritten = Length;
            return true;
        }
#endif
    }
}
