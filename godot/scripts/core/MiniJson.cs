using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Ginga.Core
{
    /// <summary>
    /// Parser JSON RFC 8259 mínimo e determinístico (zero dependências, netstandard2.1).
    /// Retorna Dictionary&lt;string, object&gt;, List&lt;object&gt;, string, double, bool ou null.
    /// </summary>
    public static class MiniJson
    {
        public const int DefaultMaxDepth = 64;

        public static bool TryParse(string json, out object root, out string error)
        {
            return TryParse(json, DefaultMaxDepth, out root, out error);
        }

        public static bool TryParse(string json, int maxDepth, out object root, out string error)
        {
            root = null;
            if (json == null)
            {
                error = "JSON input is null.";
                return false;
            }
            if (maxDepth < 1)
                maxDepth = DefaultMaxDepth;

            var parser = new Parser(json, maxDepth);
            if (!parser.TryParseRoot(out root, out error))
            {
                root = null;
                return false;
            }

            error = null;
            return true;
        }

        private struct Parser
        {
            private readonly string _src;
            private readonly int _len;
            private readonly int _maxDepth;
            private int _pos;
            private int _line;
            private int _col;

            public Parser(string src, int maxDepth)
            {
                _src = src;
                _len = src.Length;
                _maxDepth = maxDepth;
                _pos = 0;
                _line = 1;
                _col = 1;
            }

            public bool TryParseRoot(out object value, out string error)
            {
                SkipWhitespace();
                if (_pos >= _len)
                {
                    value = null;
                    error = FormatError("Unexpected end of JSON input.");
                    return false;
                }

                if (!TryParseValue(0, out value, out error))
                    return false;

                SkipWhitespace();
                if (_pos < _len)
                {
                    value = null;
                    error = FormatError($"Unexpected trailing character '{_src[_pos]}'.");
                    return false;
                }

                return true;
            }

            private bool TryParseValue(int depth, out object value, out string error)
            {
                SkipWhitespace();
                if (_pos >= _len)
                {
                    value = null;
                    error = FormatError("Unexpected end of JSON input while expecting value.");
                    return false;
                }

                char c = _src[_pos];
                switch (c)
                {
                    case '{':
                        return TryParseObject(depth + 1, out value, out error);
                    case '[':
                        return TryParseArray(depth + 1, out value, out error);
                    case '"':
                        if (TryParseString(out string s, out error))
                        {
                            value = s;
                            return true;
                        }
                        value = null;
                        return false;
                    case 't':
                        return TryParseLiteral("true", true, out value, out error);
                    case 'f':
                        return TryParseLiteral("false", false, out value, out error);
                    case 'n':
                        return TryParseLiteral("null", null, out value, out error);
                    default:
                        if (c == '-' || (c >= '0' && c <= '9'))
                        {
                            if (TryParseNumber(out double num, out error))
                            {
                                value = num;
                                return true;
                            }
                            value = null;
                            return false;
                        }
                        value = null;
                        error = FormatError($"Unexpected character '{c}'.");
                        return false;
                }
            }

            private bool TryParseObject(int depth, out object value, out string error)
            {
                if (depth > _maxDepth)
                {
                    value = null;
                    error = FormatError($"Maximum nesting depth ({_maxDepth}) exceeded.");
                    return false;
                }

                Advance(); // consume '{'
                var dict = new Dictionary<string, object>(StringComparer.Ordinal);
                SkipWhitespace();

                if (_pos < _len && _src[_pos] == '}')
                {
                    Advance();
                    value = dict;
                    error = null;
                    return true;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (_pos >= _len)
                    {
                        value = null;
                        error = FormatError("Unclosed JSON object.");
                        return false;
                    }
                    if (_src[_pos] != '"')
                    {
                        value = null;
                        error = FormatError($"Expected string key in object, found '{_src[_pos]}'.");
                        return false;
                    }
                    if (!TryParseString(out string key, out error))
                    {
                        value = null;
                        return false;
                    }

                    SkipWhitespace();
                    if (_pos >= _len || _src[_pos] != ':')
                    {
                        value = null;
                        error = FormatError("Expected ':' after object key.");
                        return false;
                    }
                    Advance(); // consume ':'

                    if (!TryParseValue(depth, out object itemVal, out error))
                    {
                        value = null;
                        return false;
                    }

                    dict[key] = itemVal;

                    SkipWhitespace();
                    if (_pos >= _len)
                    {
                        value = null;
                        error = FormatError("Unclosed JSON object.");
                        return false;
                    }

                    char sep = _src[_pos];
                    if (sep == ',')
                    {
                        Advance();
                        continue;
                    }
                    if (sep == '}')
                    {
                        Advance();
                        value = dict;
                        error = null;
                        return true;
                    }

                    value = null;
                    error = FormatError($"Expected ',' or '}}' in object, found '{sep}'.");
                    return false;
                }
            }

            private bool TryParseArray(int depth, out object value, out string error)
            {
                if (depth > _maxDepth)
                {
                    value = null;
                    error = FormatError($"Maximum nesting depth ({_maxDepth}) exceeded.");
                    return false;
                }

                Advance(); // consume '['
                var list = new List<object>();
                SkipWhitespace();

                if (_pos < _len && _src[_pos] == ']')
                {
                    Advance();
                    value = list;
                    error = null;
                    return true;
                }

                while (true)
                {
                    if (!TryParseValue(depth, out object item, out error))
                    {
                        value = null;
                        return false;
                    }
                    list.Add(item);

                    SkipWhitespace();
                    if (_pos >= _len)
                    {
                        value = null;
                        error = FormatError("Unclosed JSON array.");
                        return false;
                    }

                    char sep = _src[_pos];
                    if (sep == ',')
                    {
                        Advance();
                        continue;
                    }
                    if (sep == ']')
                    {
                        Advance();
                        value = list;
                        error = null;
                        return true;
                    }

                    value = null;
                    error = FormatError($"Expected ',' or ']' in array, found '{sep}'.");
                    return false;
                }
            }

            private bool TryParseString(out string result, out string error)
            {
                Advance(); // consume opening '"'
                var sb = new StringBuilder();

                while (_pos < _len)
                {
                    char c = _src[_pos];
                    if (c == '"')
                    {
                        Advance();
                        result = sb.ToString();
                        error = null;
                        return true;
                    }
                    if (c < 0x20)
                    {
                        result = null;
                        error = FormatError("Unescaped control character in string.");
                        return false;
                    }
                    if (c == '\\')
                    {
                        Advance();
                        if (_pos >= _len)
                        {
                            result = null;
                            error = FormatError("Unterminated escape sequence in string.");
                            return false;
                        }

                        char esc = _src[_pos];
                        Advance();
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (!TryParseHex4(out int codeUnit, out error))
                                {
                                    result = null;
                                    return false;
                                }
                                if (codeUnit >= 0xD800 && codeUnit <= 0xDBFF)
                                {
                                    // High surrogate: require matching low surrogate
                                    if (_pos + 1 < _len && _src[_pos] == '\\' && _src[_pos + 1] == 'u')
                                    {
                                        Advance();
                                        Advance();
                                        if (!TryParseHex4(out int lowUnit, out error))
                                        {
                                            result = null;
                                            return false;
                                        }
                                        if (lowUnit < 0xDC00 || lowUnit > 0xDFFF)
                                        {
                                            result = null;
                                            error = FormatError("Invalid low surrogate in \\uXXXX escape sequence.");
                                            return false;
                                        }
                                        sb.Append((char)codeUnit);
                                        sb.Append((char)lowUnit);
                                    }
                                    else
                                    {
                                        result = null;
                                        error = FormatError("Missing low surrogate after high surrogate in string.");
                                        return false;
                                    }
                                }
                                else if (codeUnit >= 0xDC00 && codeUnit <= 0xDFFF)
                                {
                                    result = null;
                                    error = FormatError("Unexpected lone low surrogate in string.");
                                    return false;
                                }
                                else
                                {
                                    sb.Append((char)codeUnit);
                                }
                                break;
                            default:
                                result = null;
                                error = FormatError($"Invalid escape sequence '\\{esc}'.");
                                return false;
                        }
                    }
                    else
                    {
                        sb.Append(c);
                        Advance();
                    }
                }

                result = null;
                error = FormatError("Unclosed JSON string.");
                return false;
            }

            private bool TryParseHex4(out int value, out string error)
            {
                value = 0;
                if (_pos + 4 > _len)
                {
                    error = FormatError("Incomplete \\uXXXX escape sequence.");
                    return false;
                }

                for (int i = 0; i < 4; i++)
                {
                    char c = _src[_pos];
                    int digit;
                    if (c >= '0' && c <= '9') digit = c - '0';
                    else if (c >= 'a' && c <= 'f') digit = 10 + (c - 'a');
                    else if (c >= 'A' && c <= 'F') digit = 10 + (c - 'A');
                    else
                    {
                        error = FormatError($"Invalid hex digit '{c}' in \\uXXXX escape sequence.");
                        return false;
                    }
                    value = (value << 4) | digit;
                    Advance();
                }

                error = null;
                return true;
            }

            private bool TryParseNumber(out double value, out string error)
            {
                int start = _pos;

                if (_src[_pos] == '-')
                    Advance();

                if (_pos >= _len)
                {
                    value = 0;
                    error = FormatError("Incomplete number after '-'.");
                    return false;
                }

                if (_src[_pos] == '0')
                {
                    Advance();
                    if (_pos < _len && _src[_pos] >= '0' && _src[_pos] <= '9')
                    {
                        value = 0;
                        error = FormatError("Leading zeros are not allowed in JSON numbers.");
                        return false;
                    }
                }
                else if (_src[_pos] >= '1' && _src[_pos] <= '9')
                {
                    while (_pos < _len && _src[_pos] >= '0' && _src[_pos] <= '9')
                        Advance();
                }
                else
                {
                    value = 0;
                    error = FormatError($"Invalid character '{_src[_pos]}' in number.");
                    return false;
                }

                if (_pos < _len && _src[_pos] == '.')
                {
                    Advance();
                    if (_pos >= _len || _src[_pos] < '0' || _src[_pos] > '9')
                    {
                        value = 0;
                        error = FormatError("Expected digit after decimal point in number.");
                        return false;
                    }
                    while (_pos < _len && _src[_pos] >= '0' && _src[_pos] <= '9')
                        Advance();
                }

                if (_pos < _len && (_src[_pos] == 'e' || _src[_pos] == 'E'))
                {
                    Advance();
                    if (_pos < _len && (_src[_pos] == '+' || _src[_pos] == '-'))
                        Advance();
                    if (_pos >= _len || _src[_pos] < '0' || _src[_pos] > '9')
                    {
                        value = 0;
                        error = FormatError("Expected digit in number exponent.");
                        return false;
                    }
                    while (_pos < _len && _src[_pos] >= '0' && _src[_pos] <= '9')
                        Advance();
                }

                string token = _src.Substring(start, _pos - start);
                if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                    || double.IsNaN(value) || double.IsInfinity(value))
                {
                    value = 0;
                    error = FormatError($"Number '{token}' is invalid or non-finite.");
                    return false;
                }

                error = null;
                return true;
            }

            private bool TryParseLiteral(string literal, object literalValue, out object value, out string error)
            {
                if (_pos + literal.Length > _len)
                {
                    value = null;
                    error = FormatError($"Expected '{literal}'.");
                    return false;
                }

                for (int i = 0; i < literal.Length; i++)
                {
                    if (_src[_pos + i] != literal[i])
                    {
                        value = null;
                        error = FormatError($"Expected '{literal}'.");
                        return false;
                    }
                }

                for (int i = 0; i < literal.Length; i++)
                    Advance();

                value = literalValue;
                error = null;
                return true;
            }

            private void SkipWhitespace()
            {
                while (_pos < _len)
                {
                    char c = _src[_pos];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
                        Advance();
                    else
                        break;
                }
            }

            private void Advance()
            {
                if (_pos >= _len)
                    return;
                char c = _src[_pos++];
                if (c == '\n')
                {
                    _line++;
                    _col = 1;
                }
                else
                {
                    _col++;
                }
            }

            private string FormatError(string message)
            {
                return $"JSON parse error at line {_line}, column {_col} (pos {_pos}): {message}";
            }
        }
    }
}
