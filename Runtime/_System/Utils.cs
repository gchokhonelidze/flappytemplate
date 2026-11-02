#nullable enable
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace FlappyTemplate
{
    public static class Utils
    {
        // Numbers with a fraction are read as decimal, not double. Amounts arrive as JSON numbers in the player's
        // own coin, and in bitcoin a freespin or a small bet is something like 0.000000123: read as a double it is
        // written back out as 1.23E-07, which is what every dataJson used to carry onwards, and what a game's
        // decimal.Parse then refused - so the amount was never shown. Decimal also keeps all the digits.
        static readonly JsonSerializerSettings Settings = new()
        {
            MissingMemberHandling = MissingMemberHandling.Ignore,
            FloatParseHandling = FloatParseHandling.Decimal,
        };

        // For the rare payload holding a number past decimal's range (about 7.9e28), which the decimal reading
        // refuses outright. Losing the event over one such value would be worse than reading it as a double.
        static readonly JsonSerializerSettings DoubleSettings = new()
        {
            MissingMemberHandling = MissingMemberHandling.Ignore,
        };

        /// <summary>Parses JSON with fractions read as decimal - see <see cref="Settings"/>. A number too large for
        /// a decimal falls back to the double reading rather than losing the whole payload.</summary>
        public static JToken Parse(string json)
        {
            try
            {
                return Read(json, FloatParseHandling.Decimal);
            }
            catch (JsonReaderException)
            {
                return Read(json, FloatParseHandling.Double);
            }
        }

        static JToken Read(string json, FloatParseHandling floats)
        {
            using var reader = new JsonTextReader(new System.IO.StringReader(json)) { FloatParseHandling = floats };
            return JToken.Load(reader);
        }

        public static void ApplyPatch<T>(T dto, string json, bool ignoreNulls = false)
        {
            var patch = Deserialize<Dictionary<string, JToken>>(json);
            if (patch is null)
                return;
            var props = typeof(T).GetProperties();
            foreach (var (key, jToken) in patch)
            {
                var prop = props.FirstOrDefault(p => p.Name == key);
                if (prop is null)
                    continue;
                if (ignoreNulls && jToken.Type == JTokenType.Null)
                    continue;
                var result = jToken.ToObject(prop.PropertyType);
                prop.SetValue(dto, result);
            }
        }

        public static T? Deserialize<T>(string json)
        {
            try
            {
                return JsonConvert.DeserializeObject<T>(json, Settings);
            }
            catch (JsonReaderException)
            {
                return JsonConvert.DeserializeObject<T>(json, DoubleSettings);
            }
        }

        public static T? TryDeserialize<T>(string json)
        {
            try
            {
                return Deserialize<T>(json);
            }
            catch (JsonException ex)
            {
                Debug.LogError($"Failed to deserialize JSON: {ex.Message}");
                return default;
            }
        }

        public static string Serialize(object obj)
        {
            return JsonConvert.SerializeObject(obj);
        }
    }
}
