#nullable enable

using System;
using System.Globalization;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace FlappyTemplate
{
	public static class JTokenExtensions
	{
		public static bool GetBoolean(this JToken jsonToken)
		{
			return jsonToken.Value<bool>();
		}

		public static int GetInt32(this JToken jsonToken)
		{
			return jsonToken.Value<int>();
		}

		public static long GetInt64(this JToken jsonToken)
		{
			return jsonToken.Value<long>();
		}

		public static double GetDouble(this JToken jsonToken)
		{
			return jsonToken.Value<double>();
		}

		public static int? GetInt32_Nullable(this JToken jsonToken)
		{
			return jsonToken.Type switch
			{
				JTokenType.Null => null,
				JTokenType.Undefined => null,
				JTokenType.Integer => jsonToken.GetInt32(),
				JTokenType.Float => jsonToken.Value<int>(),
				JTokenType.String when int.TryParse(jsonToken.Value<string>(), out var result) => result,
				_ => null,
			};
		}

		public static string? GetString(this JToken jsonToken)
		{
			return jsonToken.Type switch
			{
				JTokenType.Null => null,
				JTokenType.Undefined => null,
				JTokenType.String => jsonToken.Value<string>(),
				JTokenType.Integer => jsonToken.Value<long>().ToString(),
				JTokenType.Float => Number(jsonToken),
				_ => jsonToken.ToString(Formatting.None),
			};
		}

		public static string? GetString_Nullable(this JToken jsonToken)
		{
			return jsonToken.Type switch
			{
				JTokenType.Null => null,
				JTokenType.Undefined => null,
				JTokenType.String => jsonToken.Value<string>(),
				JTokenType.Integer => jsonToken.Value<long>().ToString(),
				JTokenType.Float => Number(jsonToken),
				_ => jsonToken.ToString(Formatting.None),
			};
		}

		// A fraction as plain invariant text: "0.000000123", never "1.23E-07" or "0,5". Amounts are kept as
		// strings so a game can decimal.Parse them, and a small bitcoin amount written the double way could
		// not be read back. A token already holding a decimal is printed as it is; a double goes through
		// decimal when it fits, which also drops the binary noise a double carries in its last digits.
		static string Number(JToken jsonToken)
		{
			if (jsonToken is JValue { Value: decimal exact })
				return exact.ToString(CultureInfo.InvariantCulture);

			var value = jsonToken.Value<double>();
			if (!double.IsNaN(value) && !double.IsInfinity(value) && Math.Abs(value) < 7.9e28)
				return ((decimal)value).ToString(CultureInfo.InvariantCulture);

			return value.ToString("R", CultureInfo.InvariantCulture);
		}
	}
}
