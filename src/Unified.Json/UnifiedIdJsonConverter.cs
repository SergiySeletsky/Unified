using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Unified.Json
{
    /// <summary>
    /// Converts a <see cref="UnifiedId"/> to and from its canonical 13-character HEX32 string
    /// representation for System.Text.Json, including use as a dictionary key.
    /// </summary>
    public sealed class UnifiedIdJsonConverter : JsonConverter<UnifiedId>
    {
        /// <inheritdoc/>
        public override UnifiedId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException("UnifiedId must be a JSON string.");
            }

            return ReadValue(ref reader);
        }

        /// <inheritdoc/>
        public override void Write(Utf8JsonWriter writer, UnifiedId value, JsonSerializerOptions options)
        {
            if (writer is null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

#if NET8_0_OR_GREATER
            Span<char> buffer = stackalloc char[13];
            if (!value.TryFormat(buffer, out var written, default, null))
            {
                throw new JsonException("Unable to format UnifiedId.");
            }

            writer.WriteStringValue(buffer[..written]);
#else
            writer.WriteStringValue(value.ToString());
#endif
        }

        /// <inheritdoc/>
        public override UnifiedId ReadAsPropertyName(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType != JsonTokenType.PropertyName)
            {
                throw new JsonException("UnifiedId dictionary keys must be JSON strings.");
            }

            return ReadValue(ref reader);
        }

        /// <inheritdoc/>
        public override void WriteAsPropertyName(Utf8JsonWriter writer, UnifiedId value, JsonSerializerOptions options)
        {
            if (writer is null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

#if NET8_0_OR_GREATER
            Span<char> buffer = stackalloc char[13];
            if (!value.TryFormat(buffer, out var written, default, null))
            {
                throw new JsonException("Unable to format UnifiedId.");
            }

            writer.WritePropertyName(buffer[..written]);
#else
            writer.WritePropertyName(value.ToString());
#endif
        }

        private static UnifiedId ReadValue(ref Utf8JsonReader reader)
        {
#if NET8_0_OR_GREATER
            Span<char> buffer = stackalloc char[13];
            int written;
            try
            {
                written = reader.CopyString(buffer);
            }
            catch (ArgumentException)
            {
                throw new JsonException("UnifiedId must be a 13-character HEX32 string.");
            }

            if (written != 13 || !UnifiedId.TryParse(buffer[..written], null, out var id))
            {
                throw new JsonException("UnifiedId must be a 13-character HEX32 string.");
            }

            return id;
#else
            var text = reader.GetString();
            if (!UnifiedId.TryParse(text, out var id))
            {
                throw new JsonException("UnifiedId must be a 13-character HEX32 string.");
            }

            return id;
#endif
        }
    }
}
