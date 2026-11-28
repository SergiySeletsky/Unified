using System;
using Newtonsoft.Json;

namespace Unified.Json
{
    /// <summary>
    /// Legacy Newtonsoft.Json converter. Use <see cref="UnifiedIdJsonConverter"/> with System.Text.Json.
    /// </summary>
    [Obsolete("Use UnifiedIdJsonConverter (System.Text.Json) instead. This converter is not compatible with Native AOT.")] // NOSONAR: intentionally retained for Newtonsoft.Json migration.
    public class UnifiedIdConverter : JsonConverter<UnifiedId>
    {
        /// <inheritdoc/>
        public override UnifiedId ReadJson(JsonReader reader, Type objectType, UnifiedId existingValue, bool hasExistingValue, JsonSerializer serializer)
        {
            if (reader.Value is not string value || !UnifiedId.TryParse(value, out var id))
            {
                throw new JsonSerializationException("UnifiedId must be a 13-character HEX32 string.");
            }

            return id;
        }

        /// <inheritdoc/>
        public override void WriteJson(JsonWriter writer, UnifiedId value, JsonSerializer serializer)
        {
            writer.WriteValue(value.ToString());
        }
    }
}
