using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace CyberInvasion
{
    /// <summary>
    /// 輕量 JSON 解析／輸出。Unity 的 JsonUtility 不支援 Dictionary，而 SRS §6 的存檔格式
    /// （unlockedSkills、bestRank、bestTimeSec）都是物件對應表，所以自行實作，不依賴額外套件。
    /// 解析結果型別：物件 → Dictionary&lt;string, object&gt;、陣列 → List&lt;object&gt;、
    /// 字串 → string、數字 → double、true/false → bool、null → null。
    /// </summary>
    public static class MiniJson
    {
        public static object Parse(string json)
        {
            if (json == null)
            {
                throw new FormatException("JSON 內容為 null");
            }

            var parser = new Parser(json);
            object value = parser.ParseValue();
            parser.SkipWhitespace();
            if (!parser.AtEnd)
            {
                throw new FormatException("JSON 結尾有多餘內容，位置 " + parser.Position);
            }

            return value;
        }

        public static string Serialize(object value, bool pretty = true)
        {
            var builder = new StringBuilder();
            WriteValue(builder, value, pretty, 0);
            return builder.ToString();
        }

        // ---------------- 解析 ----------------

        private sealed class Parser
        {
            private readonly string _text;
            private int _index;
            private int _depth;

            public Parser(string text)
            {
                _text = text;
            }

            public int Position
            {
                get { return _index; }
            }

            public bool AtEnd
            {
                get { return _index >= _text.Length; }
            }

            public void SkipWhitespace()
            {
                while (_index < _text.Length && char.IsWhiteSpace(_text[_index]))
                {
                    _index++;
                }
            }

            public object ParseValue()
            {
                SkipWhitespace();
                if (AtEnd)
                {
                    throw Error("JSON 意外結束");
                }

                char c = _text[_index];
                switch (c)
                {
                    case '{':
                        return ParseObject();
                    case '[':
                        return ParseArray();
                    case '"':
                        return ParseString();
                    case 't':
                        Expect("true");
                        return true;
                    case 'f':
                        Expect("false");
                        return false;
                    case 'n':
                        Expect("null");
                        return null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9'))
                        {
                            return ParseNumber();
                        }

                        throw Error("無法辨識的字元 '" + c + "'");
                }
            }

            private Dictionary<string, object> ParseObject()
            {
                EnterNested();
                var result = new Dictionary<string, object>();
                _index++; // {
                SkipWhitespace();
                if (Peek() == '}')
                {
                    _index++;
                    _depth--;
                    return result;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (Peek() != '"')
                    {
                        throw Error("物件的鍵必須是字串");
                    }

                    string key = ParseString();
                    SkipWhitespace();
                    if (Peek() != ':')
                    {
                        throw Error("缺少 ':'");
                    }

                    _index++;
                    result[key] = ParseValue();
                    SkipWhitespace();
                    char next = Peek();
                    _index++;
                    if (next == ',')
                    {
                        continue;
                    }

                    if (next == '}')
                    {
                        break;
                    }

                    throw Error("物件中缺少 ',' 或 '}'");
                }

                _depth--;
                return result;
            }

            private List<object> ParseArray()
            {
                EnterNested();
                var result = new List<object>();
                _index++; // [
                SkipWhitespace();
                if (Peek() == ']')
                {
                    _index++;
                    _depth--;
                    return result;
                }

                while (true)
                {
                    result.Add(ParseValue());
                    SkipWhitespace();
                    char next = Peek();
                    _index++;
                    if (next == ',')
                    {
                        continue;
                    }

                    if (next == ']')
                    {
                        break;
                    }

                    throw Error("陣列中缺少 ',' 或 ']'");
                }

                _depth--;
                return result;
            }

            private string ParseString()
            {
                _index++; // "
                var builder = new StringBuilder();
                while (true)
                {
                    if (AtEnd)
                    {
                        throw Error("字串沒有結束");
                    }

                    char c = _text[_index++];
                    if (c == '"')
                    {
                        break;
                    }

                    if (c != '\\')
                    {
                        builder.Append(c);
                        continue;
                    }

                    if (AtEnd)
                    {
                        throw Error("跳脫字元不完整");
                    }

                    char escaped = _text[_index++];
                    switch (escaped)
                    {
                        case '"': builder.Append('"'); break;
                        case '\\': builder.Append('\\'); break;
                        case '/': builder.Append('/'); break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            if (_index + 4 > _text.Length)
                            {
                                throw Error("\\u 跳脫不完整");
                            }

                            string hex = _text.Substring(_index, 4);
                            int code;
                            if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                            {
                                throw Error("\\u 跳脫格式錯誤");
                            }

                            builder.Append((char)code);
                            _index += 4;
                            break;
                        default:
                            throw Error("未知的跳脫字元 \\" + escaped);
                    }
                }

                return builder.ToString();
            }

            private double ParseNumber()
            {
                int start = _index;
                while (_index < _text.Length)
                {
                    char c = _text[_index];
                    bool numeric = (c >= '0' && c <= '9') || c == '-' || c == '+' || c == '.' || c == 'e' || c == 'E';
                    if (!numeric)
                    {
                        break;
                    }

                    _index++;
                }

                string token = _text.Substring(start, _index - start);
                double value;
                if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                {
                    throw Error("數字格式錯誤：" + token);
                }

                return value;
            }

            private void Expect(string literal)
            {
                if (string.CompareOrdinal(_text, _index, literal, 0, literal.Length) != 0)
                {
                    throw Error("預期 " + literal);
                }

                _index += literal.Length;
            }

            private char Peek()
            {
                if (AtEnd)
                {
                    throw Error("JSON 意外結束");
                }

                return _text[_index];
            }

            private void EnterNested()
            {
                _depth++;
                if (_depth > 64)
                {
                    throw Error("巢狀層數過深");
                }
            }

            private FormatException Error(string message)
            {
                return new FormatException(message + "（位置 " + _index + "）");
            }
        }

        // ---------------- 輸出 ----------------

        private static void WriteValue(StringBuilder builder, object value, bool pretty, int indent)
        {
            if (value == null)
            {
                builder.Append("null");
                return;
            }

            string text = value as string;
            if (text != null)
            {
                WriteString(builder, text);
                return;
            }

            if (value is bool)
            {
                builder.Append((bool)value ? "true" : "false");
                return;
            }

            if (value is float)
            {
                WriteFloating(builder, (float)value);
                return;
            }

            if (value is double)
            {
                WriteFloating(builder, (double)value);
                return;
            }

            if (value is int || value is long || value is short || value is byte || value is uint || value is ulong)
            {
                builder.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                return;
            }

            if (value is decimal)
            {
                builder.Append(((decimal)value).ToString(CultureInfo.InvariantCulture));
                return;
            }

            IDictionary dictionary = value as IDictionary;
            if (dictionary != null)
            {
                WriteObject(builder, dictionary, pretty, indent);
                return;
            }

            IEnumerable list = value as IEnumerable;
            if (list != null)
            {
                WriteArray(builder, list, pretty, indent);
                return;
            }

            // 其他型別（例如 enum）以字串輸出。
            WriteString(builder, Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        private static void WriteFloating(StringBuilder builder, double number)
        {
            if (double.IsNaN(number) || double.IsInfinity(number))
            {
                builder.Append('0');
                return;
            }

            builder.Append(number.ToString("R", CultureInfo.InvariantCulture));
        }

        private static void WriteFloating(StringBuilder builder, float number)
        {
            if (float.IsNaN(number) || float.IsInfinity(number))
            {
                builder.Append('0');
                return;
            }

            builder.Append(number.ToString("R", CultureInfo.InvariantCulture));
        }

        private static void WriteObject(StringBuilder builder, IDictionary dictionary, bool pretty, int indent)
        {
            if (dictionary.Count == 0)
            {
                builder.Append("{}");
                return;
            }

            builder.Append('{');
            bool first = true;
            foreach (DictionaryEntry entry in dictionary)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                NewLine(builder, pretty, indent + 1);
                WriteString(builder, Convert.ToString(entry.Key, CultureInfo.InvariantCulture));
                builder.Append(pretty ? ": " : ":");
                WriteValue(builder, entry.Value, pretty, indent + 1);
            }

            NewLine(builder, pretty, indent);
            builder.Append('}');
        }

        private static void WriteArray(StringBuilder builder, IEnumerable list, bool pretty, int indent)
        {
            builder.Append('[');
            bool first = true;
            foreach (object item in list)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                NewLine(builder, pretty, indent + 1);
                WriteValue(builder, item, pretty, indent + 1);
            }

            if (!first)
            {
                NewLine(builder, pretty, indent);
            }

            builder.Append(']');
        }

        private static void NewLine(StringBuilder builder, bool pretty, int indent)
        {
            if (!pretty)
            {
                return;
            }

            builder.Append('\n');
            builder.Append(' ', indent * 2);
        }

        private static void WriteString(StringBuilder builder, string text)
        {
            builder.Append('"');
            foreach (char c in text)
            {
                switch (c)
                {
                    case '"': builder.Append("\\\""); break;
                    case '\\': builder.Append("\\\\"); break;
                    case '\b': builder.Append("\\b"); break;
                    case '\f': builder.Append("\\f"); break;
                    case '\n': builder.Append("\\n"); break;
                    case '\r': builder.Append("\\r"); break;
                    case '\t': builder.Append("\\t"); break;
                    default:
                        if (c < ' ')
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

            builder.Append('"');
        }
    }
}
