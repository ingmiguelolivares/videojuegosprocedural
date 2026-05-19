// Minimal JSON encoder/decoder for Unity (no external deps).
// Based on the public-domain MiniJSON pattern (dictionary/list/primitive only).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VideojuegosProcedural.API
{
	public static class MiniJson
	{
		public static object Deserialize(string json)
		{
			if (json == null)
			{
				return null;
			}

			return Parser.Parse(json);
		}

		public static string Serialize(object obj)
		{
			return Serializer.Serialize(obj);
		}

		private sealed class Parser : IDisposable
		{
			private const string WordBreak = "{}[],:\"";

			private readonly string json;
			private int index;

			private Parser(string json)
			{
				this.json = json;
			}

			public static object Parse(string json)
			{
				using var parser = new Parser(json);
				return parser.ParseValue();
			}

			public void Dispose()
			{
				// no-op
			}

			private char PeekChar => index < json.Length ? json[index] : '\0';

			private char NextChar => index < json.Length ? json[index++] : '\0';

			private string NextWord
			{
				get
				{
					var builder = new StringBuilder();
					while (index < json.Length && !IsWordBreak(PeekChar))
					{
						builder.Append(NextChar);
					}
					return builder.ToString();
				}
			}

			private static bool IsWordBreak(char character)
			{
				return char.IsWhiteSpace(character) || WordBreak.IndexOf(character) != -1;
			}

			private void EatWhitespace()
			{
				while (index < json.Length && char.IsWhiteSpace(PeekChar))
				{
					index++;
				}
			}

			private object ParseValue()
			{
				EatWhitespace();
				if (index >= json.Length)
				{
					return null;
				}

				switch (PeekChar)
				{
					case '{':
						return ParseObject();
					case '[':
						return ParseArray();
					case '"':
						return ParseString();
					default:
						return ParsePrimitive();
				}
			}

			private Dictionary<string, object> ParseObject()
			{
				var table = new Dictionary<string, object>();

				// {
				NextChar;

				while (true)
				{
					EatWhitespace();
					if (index >= json.Length)
					{
						return null;
					}

					if (PeekChar == '}')
					{
						NextChar;
						return table;
					}

					var key = ParseString();
					if (key == null)
					{
						return null;
					}

					EatWhitespace();
					if (NextChar != ':')
					{
						return null;
					}

					var value = ParseValue();
					table[key] = value;

					EatWhitespace();
					switch (PeekChar)
					{
						case ',':
							NextChar;
							continue;
						case '}':
							NextChar;
							return table;
						default:
							return null;
					}
				}
			}

			private List<object> ParseArray()
			{
				var array = new List<object>();

				// [
				NextChar;

				var parsing = true;
				while (parsing)
				{
					EatWhitespace();
					if (index >= json.Length)
					{
						return null;
					}

					if (PeekChar == ']')
					{
						NextChar;
						break;
					}

					var value = ParseValue();
					array.Add(value);

					EatWhitespace();
					switch (PeekChar)
					{
						case ',':
							NextChar;
							break;
						case ']':
							NextChar;
							parsing = false;
							break;
						default:
							return null;
					}
				}

				return array;
			}

			private string ParseString()
			{
				var builder = new StringBuilder();

				// "
				if (NextChar != '"')
				{
					return null;
				}

				var parsing = true;
				while (parsing)
				{
					if (index >= json.Length)
					{
						return null;
					}

					var c = NextChar;
					switch (c)
					{
						case '"':
							parsing = false;
							break;
						case '\\':
						{
							if (index >= json.Length)
							{
								return null;
							}

							var escaped = NextChar;
							switch (escaped)
							{
								case '"':
								case '\\':
								case '/':
									builder.Append(escaped);
									break;
								case 'b':
									builder.Append('\b');
									break;
								case 'f':
									builder.Append('\f');
									break;
								case 'n':
									builder.Append('\n');
									break;
								case 'r':
									builder.Append('\r');
									break;
								case 't':
									builder.Append('\t');
									break;
								case 'u':
								{
									if (index + 4 > json.Length)
									{
										return null;
									}

									var hex = json.Substring(index, 4);
									if (!uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var codePoint))
									{
										return null;
									}

									builder.Append((char)codePoint);
									index += 4;
									break;
								}
								default:
									return null;
							}
							break;
						}
						default:
							builder.Append(c);
							break;
					}
				}

				return builder.ToString();
			}

			private object ParsePrimitive()
			{
				var word = NextWord;
				if (word.Length == 0)
				{
					return null;
				}

				if (string.Equals(word, "null", StringComparison.OrdinalIgnoreCase))
				{
					return null;
				}

				if (string.Equals(word, "true", StringComparison.OrdinalIgnoreCase))
				{
					return true;
				}

				if (string.Equals(word, "false", StringComparison.OrdinalIgnoreCase))
				{
					return false;
				}

				if (double.TryParse(word, NumberStyles.Float, CultureInfo.InvariantCulture, out var number))
				{
					// Keep integers as long when safe, else double.
					if (Math.Abs(number % 1) < double.Epsilon && number <= long.MaxValue && number >= long.MinValue)
					{
						return (long)number;
					}
					return number;
				}

				return word;
			}
		}

		private sealed class Serializer
		{
			private readonly StringBuilder builder = new StringBuilder();

			public static string Serialize(object obj)
			{
				var serializer = new Serializer();
				serializer.SerializeValue(obj);
				return serializer.builder.ToString();
			}

			private void SerializeValue(object value)
			{
				switch (value)
				{
					case null:
						builder.Append("null");
						return;
					case string s:
						SerializeString(s);
						return;
					case bool b:
						builder.Append(b ? "true" : "false");
						return;
					case IDictionary dictionary:
						SerializeObject(dictionary);
						return;
					case IList list:
						SerializeArray(list);
						return;
					case char c:
						SerializeString(c.ToString());
						return;
				}

				if (IsNumeric(value))
				{
					builder.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
					return;
				}

				// Fallback: ToString as JSON string
				SerializeString(value.ToString());
			}

			private static bool IsNumeric(object value)
			{
				return value is sbyte or byte or short or ushort or int or uint or long or ulong or float or double or decimal;
			}

			private void SerializeObject(IDictionary obj)
			{
				var first = true;
				builder.Append('{');
				foreach (DictionaryEntry entry in obj)
				{
					if (!first)
					{
						builder.Append(',');
					}

					SerializeString(Convert.ToString(entry.Key, CultureInfo.InvariantCulture));
					builder.Append(':');
					SerializeValue(entry.Value);
					first = false;
				}
				builder.Append('}');
			}

			private void SerializeArray(IList array)
			{
				builder.Append('[');
				var first = true;
				foreach (var item in array)
				{
					if (!first)
					{
						builder.Append(',');
					}
					SerializeValue(item);
					first = false;
				}
				builder.Append(']');
			}

			private void SerializeString(string str)
			{
				builder.Append('\"');
				foreach (var c in str)
				{
					switch (c)
					{
						case '"':
							builder.Append("\\\"");
							break;
						case '\\':
							builder.Append("\\\\");
							break;
						case '\b':
							builder.Append("\\b");
							break;
						case '\f':
							builder.Append("\\f");
							break;
						case '\n':
							builder.Append("\\n");
							break;
						case '\r':
							builder.Append("\\r");
							break;
						case '\t':
							builder.Append("\\t");
							break;
						default:
							if (c < 32)
							{
								builder.Append("\\u");
								builder.Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
							}
							else
							{
								builder.Append(c);
							}
							break;
					}
				}
				builder.Append('\"');
			}
		}
	}
}

