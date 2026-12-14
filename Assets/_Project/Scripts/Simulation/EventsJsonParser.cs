using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HouseEdge.Simulation
{
    // Importer cekirdegi icin kucuk, bagimliliksiz JSON ayristirici.
    // Unity JsonUtility, saf katmanda ve dotnet test kosumunda kullanilamaz;
    // bu yuzden DOM + recursive-descent parser WP6'ya aittir. Yalnizca
    // content/events/*.json'in kullandigi JSON altkumesi desteklenir:
    // nesne/dizi/string (kacislarla)/sayi/true/false/null.

    public enum EventsJsonKind
    {
        Null,
        Bool,
        Number,
        String,
        Array,
        Object
    }

    public class EventsJsonValue
    {
        public EventsJsonKind Kind = EventsJsonKind.Null;
        public bool BoolValue = false;
        public double NumberValue = 0;
        public string StringValue = "";
        public List<EventsJsonValue> ArrayValue = new List<EventsJsonValue>();
        public Dictionary<string, EventsJsonValue> ObjectValue = new Dictionary<string, EventsJsonValue>();
        public List<string> ObjectKeys = new List<string>();

        public static EventsJsonValue Null()
        {
            return new EventsJsonValue();
        }

        public static EventsJsonValue FromBool(bool value)
        {
            EventsJsonValue result = new EventsJsonValue();
            result.Kind = EventsJsonKind.Bool;
            result.BoolValue = value;
            return result;
        }

        public static EventsJsonValue FromNumber(double value)
        {
            EventsJsonValue result = new EventsJsonValue();
            result.Kind = EventsJsonKind.Number;
            result.NumberValue = value;
            return result;
        }

        public static EventsJsonValue FromString(string value)
        {
            EventsJsonValue result = new EventsJsonValue();
            result.Kind = EventsJsonKind.String;
            result.StringValue = value ?? "";
            return result;
        }

        public bool IsNull
        {
            get { return Kind == EventsJsonKind.Null; }
        }

        public EventsJsonValue Get(string key)
        {
            EventsJsonValue value;
            if (Kind == EventsJsonKind.Object && ObjectValue.TryGetValue(key, out value))
            {
                return value;
            }
            return null;
        }

        public bool Has(string key)
        {
            return Get(key) != null;
        }

        public string AsString(string fallback)
        {
            if (Kind == EventsJsonKind.String)
            {
                return StringValue;
            }
            if (Kind == EventsJsonKind.Number)
            {
                return NumberValue.ToString(CultureInfo.InvariantCulture);
            }
            return fallback;
        }

        public double AsNumber(double fallback)
        {
            return Kind == EventsJsonKind.Number ? NumberValue : fallback;
        }

        public int AsInt(int fallback)
        {
            if (Kind != EventsJsonKind.Number || double.IsNaN(NumberValue) || double.IsInfinity(NumberValue))
            {
                return fallback;
            }
            return (int)Math.Round(NumberValue);
        }

        public bool AsBool(bool fallback)
        {
            return Kind == EventsJsonKind.Bool ? BoolValue : fallback;
        }

        public List<string> AsStringList()
        {
            List<string> result = new List<string>();
            if (Kind != EventsJsonKind.Array)
            {
                return result;
            }
            for (int i = 0; i < ArrayValue.Count; i++)
            {
                EventsJsonValue item = ArrayValue[i];
                if (item != null && item.Kind == EventsJsonKind.String)
                {
                    result.Add(item.StringValue);
                }
                else if (item != null)
                {
                    result.Add(item.AsString(""));
                }
            }
            return result;
        }
    }

    public class EventsJsonParseResult
    {
        public EventsJsonValue Root = null;
        public List<string> Errors = new List<string>();

        public bool Success
        {
            get { return Errors.Count == 0 && Root != null; }
        }
    }

    public static class EventsJsonParser
    {
        public static EventsJsonParseResult Parse(string text)
        {
            EventsJsonParseResult result = new EventsJsonParseResult();
            if (string.IsNullOrWhiteSpace(text))
            {
                result.Errors.Add("JSON metni bos.");
                return result;
            }

            Parser parser = new Parser(text, result.Errors);
            result.Root = parser.ParseValue();
            parser.SkipWhitespace();
            if (result.Errors.Count == 0 && !parser.AtEnd)
            {
                result.Errors.Add("JSON sonunda beklenmeyen icerik (konum " + parser.Position + ").");
            }
            if (result.Errors.Count > 0)
            {
                result.Root = null;
            }
            return result;
        }

        private class Parser
        {
            // Derin ic ice nesne/dizi yigin tasmasi yaratmamali (icerik ~6 derinlikte).
            private const int MaxDepth = 100;

            private readonly string _text;
            private readonly List<string> _errors;
            private int _pos;
            private int _depth = 0;

            public Parser(string text, List<string> errors)
            {
                _text = text;
                _errors = errors;
                _pos = 0;
            }

            public int Position
            {
                get { return _pos; }
            }

            public bool AtEnd
            {
                get { return _pos >= _text.Length; }
            }

            public void SkipWhitespace()
            {
                while (_pos < _text.Length)
                {
                    char c = _text[_pos];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
                    {
                        _pos++;
                    }
                    else
                    {
                        break;
                    }
                }
            }

            public EventsJsonValue ParseValue()
            {
                SkipWhitespace();
                if (AtEnd)
                {
                    Error("Deger bekleniyor, metin bitti.");
                    return EventsJsonValue.Null();
                }

                char c = _text[_pos];
                if (c == '{' || c == '[')
                {
                    if (_depth >= MaxDepth)
                    {
                        Error("JSON cok derin (konum " + _pos + ").");
                        _pos++;
                        return EventsJsonValue.Null();
                    }
                    _depth++;
                    EventsJsonValue nested = c == '{' ? ParseObject() : ParseArray();
                    _depth--;
                    return nested;
                }
                if (c == '"')
                {
                    return EventsJsonValue.FromString(ParseString());
                }
                if (c == 't' || c == 'f')
                {
                    return ParseBool();
                }
                if (c == 'n')
                {
                    return ParseNull();
                }
                if (c == '-' || (c >= '0' && c <= '9'))
                {
                    return ParseNumber();
                }

                Error("Beklenmeyen karakter '" + c + "' (konum " + _pos + ").");
                _pos++;
                return EventsJsonValue.Null();
            }

            private EventsJsonValue ParseObject()
            {
                EventsJsonValue result = new EventsJsonValue();
                result.Kind = EventsJsonKind.Object;
                _pos++;
                SkipWhitespace();
                if (!AtEnd && _text[_pos] == '}')
                {
                    _pos++;
                    return result;
                }

                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd || _text[_pos] != '"')
                    {
                        Error("Nesne anahtari bekleniyor (konum " + _pos + ").");
                        break;
                    }
                    string key = ParseString();
                    SkipWhitespace();
                    if (AtEnd || _text[_pos] != ':')
                    {
                        Error("Nesne anahtar-indisi ':' bekleniyor (konum " + _pos + ").");
                        break;
                    }
                    _pos++;
                    EventsJsonValue value = ParseValue();
                    if (result.ObjectValue.ContainsKey(key))
                    {
                        // Yinelenen anahtar sessizce ezilmez; ithal hata ile reddedilir.
                        Error("Yinelenen anahtar '" + key + "' (konum " + _pos + ").");
                    }
                    else
                    {
                        result.ObjectKeys.Add(key);
                    }
                    result.ObjectValue[key] = value;
                    SkipWhitespace();
                    if (AtEnd)
                    {
                        Error("Nesne kapanmadan metin bitti.");
                        break;
                    }
                    if (_text[_pos] == ',')
                    {
                        _pos++;
                        continue;
                    }
                    if (_text[_pos] == '}')
                    {
                        _pos++;
                        break;
                    }
                    Error("Nesnede ',' veya '}' bekleniyor (konum " + _pos + ").");
                    break;
                }
                return result;
            }

            private EventsJsonValue ParseArray()
            {
                EventsJsonValue result = new EventsJsonValue();
                result.Kind = EventsJsonKind.Array;
                _pos++;
                SkipWhitespace();
                if (!AtEnd && _text[_pos] == ']')
                {
                    _pos++;
                    return result;
                }

                while (true)
                {
                    EventsJsonValue value = ParseValue();
                    result.ArrayValue.Add(value);
                    SkipWhitespace();
                    if (AtEnd)
                    {
                        Error("Dizi kapanmadan metin bitti.");
                        break;
                    }
                    if (_text[_pos] == ',')
                    {
                        _pos++;
                        continue;
                    }
                    if (_text[_pos] == ']')
                    {
                        _pos++;
                        break;
                    }
                    Error("Dizide ',' veya ']' bekleniyor (konum " + _pos + ").");
                    break;
                }
                return result;
            }

            private string ParseString()
            {
                StringBuilder builder = new StringBuilder();
                _pos++;
                while (_pos < _text.Length)
                {
                    char c = _text[_pos++];
                    if (c == '"')
                    {
                        return builder.ToString();
                    }
                    if (c == '\\')
                    {
                        if (_pos >= _text.Length)
                        {
                            Error("Metin kacisi yarim kaldi.");
                            break;
                        }
                        char esc = _text[_pos++];
                        switch (esc)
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
                                if (_pos + 4 <= _text.Length)
                                {
                                    string hex = _text.Substring(_pos, 4);
                                    int code;
                                    if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                                    {
                                        builder.Append((char)code);
                                    }
                                    else
                                    {
                                        Error("Gecersiz \\u kacisi: " + hex);
                                    }
                                    _pos += 4;
                                }
                                else
                                {
                                    Error("Metin \\u kacisi yarim kaldi.");
                                }
                                break;
                            default:
                                Error("Bilinmeyen metin kacisi '\\" + esc + "'.");
                                builder.Append(esc);
                                break;
                        }
                    }
                    else
                    {
                        if (c < 0x20)
                        {
                            Error("Metinde kacissiz kontrol karakteri (konum " + (_pos - 1) + ").");
                        }
                        builder.Append(c);
                    }
                }
                Error("Metin kapanmadan bitti.");
                return builder.ToString();
            }

            private EventsJsonValue ParseBool()
            {
                if (MatchLiteral("true"))
                {
                    return EventsJsonValue.FromBool(true);
                }
                if (MatchLiteral("false"))
                {
                    return EventsJsonValue.FromBool(false);
                }
                Error("Gecersiz mantiksal deger (konum " + _pos + ").");
                return EventsJsonValue.FromBool(false);
            }

            private EventsJsonValue ParseNull()
            {
                if (MatchLiteral("null"))
                {
                    return EventsJsonValue.Null();
                }
                Error("Gecersiz null degeri (konum " + _pos + ").");
                return EventsJsonValue.Null();
            }

            private bool MatchLiteral(string literal)
            {
                if (_pos + literal.Length <= _text.Length &&
                    string.Compare(_text, _pos, literal, 0, literal.Length, StringComparison.Ordinal) == 0)
                {
                    _pos += literal.Length;
                    return true;
                }
                return false;
            }

            private EventsJsonValue ParseNumber()
            {
                int start = _pos;
                if (!AtEnd && _text[_pos] == '-')
                {
                    _pos++;
                }
                while (!AtEnd && char.IsDigit(_text[_pos]))
                {
                    _pos++;
                }
                if (!AtEnd && _text[_pos] == '.')
                {
                    _pos++;
                    while (!AtEnd && char.IsDigit(_text[_pos]))
                    {
                        _pos++;
                    }
                }
                if (!AtEnd && (_text[_pos] == 'e' || _text[_pos] == 'E'))
                {
                    _pos++;
                    if (!AtEnd && (_text[_pos] == '+' || _text[_pos] == '-'))
                    {
                        _pos++;
                    }
                    while (!AtEnd && char.IsDigit(_text[_pos]))
                    {
                        _pos++;
                    }
                }

                string token = _text.Substring(start, _pos - start);
                double number;
                if (!double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                {
                    Error("Gecersiz sayi: '" + token + "' (konum " + start + ").");
                    number = 0;
                }
                return EventsJsonValue.FromNumber(number);
            }

            private void Error(string message)
            {
                if (_errors.Count < 50)
                {
                    _errors.Add(message);
                }
            }
        }
    }
}
