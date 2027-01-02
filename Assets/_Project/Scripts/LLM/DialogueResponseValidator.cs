using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Hearthvale.LLM
{
    public sealed class DialogueResponseValidator
    {
        private static readonly char[] RejectedBracketCharacters =
        {
            '(', ')', '[', ']', '{', '}', '（', '）', '［', '］', '【', '】', '｛', '｝'
        };

        private readonly int _maxRawPayloadCharacters;
        private readonly int _maxSpokenTextElements;
        private readonly int _recentDuplicateWindow;

        public DialogueResponseValidator(LLMDialogueOptions options)
        {
            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            if (!options.TryValidate(out var error))
            {
                throw new ArgumentException(error, nameof(options));
            }

            _maxRawPayloadCharacters = options.MaxRawPayloadCharacters;
            _maxSpokenTextElements = options.MaxSpokenTextElements;
            _recentDuplicateWindow = options.RecentDuplicateWindow;
        }

        public bool TryValidate(
            string rawContent,
            LLMNpcProfile profile,
            IReadOnlyList<string> recentNpcReplies,
            out DialogueResponse response,
            out DialogueValidationError error,
            out string failureReason,
            IReadOnlyDictionary<string, string> requestPlaces = null)
        {
            response = null;
            error = DialogueValidationError.None;
            failureReason = null;

            if (rawContent == null)
            {
                return Fail(DialogueValidationError.MalformedJson, "Response content is null.", out response,
                    out error, out failureReason);
            }

            if (rawContent.Length > _maxRawPayloadCharacters)
            {
                return Fail(DialogueValidationError.PayloadTooLarge, "Response payload exceeds the maximum.", out response,
                    out error, out failureReason);
            }

            var parser = new ResponseParser(rawContent, requestPlaces);
            if (!parser.TryParse(out var text, out var intent, out var requestPlace, out error, out failureReason))
            {
                response = null;
                return false;
            }

            if (!string.Equals(intent, "continue", StringComparison.Ordinal) &&
                !string.Equals(intent, "leave", StringComparison.Ordinal))
            {
                return Fail(DialogueValidationError.InvalidIntent, "Intent must be continue or leave.", out response,
                    out error, out failureReason);
            }

            for (var index = 0; index < text.Length; index++)
            {
                var character = text[index];
                var category = CharUnicodeInfo.GetUnicodeCategory(character);
                if (char.IsControl(character) || category == UnicodeCategory.LineSeparator ||
                    category == UnicodeCategory.ParagraphSeparator)
                {
                    return Fail(DialogueValidationError.ControlCharacter, "Dialogue text contains control characters.", out response,
                        out error, out failureReason);
                }
            }

            text = (text ?? string.Empty).Trim();
            var displayName = profile.DisplayName != null ? profile.DisplayName.Trim() : string.Empty;
            if (displayName.Length > 0 && text.Length > displayName.Length &&
                text.StartsWith(displayName, StringComparison.OrdinalIgnoreCase))
            {
                var separatorIndex = displayName.Length;
                if (text[separatorIndex] == ':' || text[separatorIndex] == '：')
                {
                    text = text.Substring(separatorIndex + 1).Trim();
                }
            }

            var length = StringInfo.ParseCombiningCharacters(text).Length;
            if (length == 0)
            {
                return Fail(DialogueValidationError.EmptyText, "Dialogue text is empty.", out response,
                    out error, out failureReason);
            }

            if (length > _maxSpokenTextElements)
            {
                return Fail(DialogueValidationError.TooLong, "Dialogue text exceeds the character limit.", out response,
                    out error, out failureReason);
            }

            int sentences = 0;
            bool content = false;
            foreach (char ch in text)
            {
                if ("。？！.?!".IndexOf(ch) >= 0)
                {
                    if (content) sentences++;
                    content = false;
                }
                else if (!char.IsWhiteSpace(ch)) content = true;
            }
            if (sentences + (content ? 1 : 0) > 3)
                return Fail(DialogueValidationError.TooLong, "At most three sentences.", out response,
                    out error, out failureReason);

            if (text.IndexOfAny(RejectedBracketCharacters) >= 0 || text.IndexOf('*') >= 0)
            {
                return Fail(DialogueValidationError.BracketedAction, "Dialogue text contains stage-direction markers.", out response,
                    out error, out failureReason);
            }

            if (recentNpcReplies != null)
            {
                var normalized = NormalizeForDuplicateComparison(text);
                var limit = Math.Min(_recentDuplicateWindow, recentNpcReplies.Count);
                for (var index = 0; index < limit; index++)
                {
                    if (string.Equals(normalized, NormalizeForDuplicateComparison(recentNpcReplies[index]), StringComparison.Ordinal))
                    {
                        return Fail(DialogueValidationError.DuplicateOwnReply, "Dialogue repeats a recent reply.", out response,
                            out error, out failureReason);
                    }
                }
            }

            var parsedIntent = string.Equals(intent, "leave", StringComparison.Ordinal)
                ? DialogueIntent.Leave
                : DialogueIntent.Continue;
            response = new DialogueResponse(text, parsedIntent, requestPlace, parser.Declined);
            return true;
        }

        internal static string NormalizeForDuplicateComparison(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            var upper = value.ToUpperInvariant();
            var builder = new StringBuilder(upper.Length);
            for (var index = 0; index < upper.Length; index++)
            {
                var character = upper[index];
                if (char.IsWhiteSpace(character))
                {
                    continue;
                }

                var category = CharUnicodeInfo.GetUnicodeCategory(character);
                switch (category)
                {
                    case UnicodeCategory.Control:
                    case UnicodeCategory.Format:
                    case UnicodeCategory.LineSeparator:
                    case UnicodeCategory.ParagraphSeparator:
                    case UnicodeCategory.SpaceSeparator:
                    case UnicodeCategory.ConnectorPunctuation:
                    case UnicodeCategory.DashPunctuation:
                    case UnicodeCategory.OpenPunctuation:
                    case UnicodeCategory.ClosePunctuation:
                    case UnicodeCategory.InitialQuotePunctuation:
                    case UnicodeCategory.FinalQuotePunctuation:
                    case UnicodeCategory.OtherPunctuation:
                    case UnicodeCategory.MathSymbol:
                    case UnicodeCategory.CurrencySymbol:
                    case UnicodeCategory.ModifierSymbol:
                    case UnicodeCategory.OtherSymbol:
                        break;
                    default:
                        builder.Append(character);
                        break;
                }
            }

            return builder.ToString();
        }

        private static bool Fail(
            DialogueValidationError error,
            string reason,
            out DialogueResponse response,
            out DialogueValidationError outError,
            out string outReason)
        {
            response = null;
            outError = error;
            outReason = reason;
            return false;
        }

        internal static bool TryEvaluate(string raw, out int delta, out string reason)
        {
            delta = 0;
            reason = null;
            return raw != null && raw.Length <= 4096 &&
                new ResponseParser(raw, null).ReadEvaluation(out delta, out reason);
        }

        private sealed class ResponseParser
        {
            private readonly string _content;
            private int _index;
            private readonly IReadOnlyDictionary<string, string> _requestPlaces;

            internal bool Declined { get; private set; }

            internal ResponseParser(string content, IReadOnlyDictionary<string, string> requestPlaces)
            {
                _content = content;
                _requestPlaces = requestPlaces;
            }

            internal bool TryParse(
                out string text,
                out string intent,
                out string requestPlace,
                out DialogueValidationError error,
                out string reason)
            {
                text = null;
                intent = null;
                requestPlace = null;
                error = DialogueValidationError.None;
                reason = null;

                SkipWhitespace();
                if (!Consume('{'))
                {
                    return Fail(DialogueValidationError.MalformedJson, "Expected a JSON object.", out error, out reason);
                }

                SkipWhitespace();
                if (Peek('}'))
                {
                    return Fail(DialogueValidationError.MissingField, "Expected text and intent.", out error, out reason);
                }

                while (true)
                {
                    SkipWhitespace();
                    if (!TryReadString(out var key))
                    {
                        return Fail(DialogueValidationError.MalformedJson, "Expected a property name.", out error, out reason);
                    }

                    var isRequest = (key == "request" || key == "requestDeclined") && _requestPlaces?.Count > 0;
                    if (key != "text" && key != "intent" && !isRequest)
                    {
                        return Fail(DialogueValidationError.ExtraField, "Unexpected property.", out error, out reason);
                    }

                    SkipWhitespace();
                    if (!Consume(':'))
                    {
                        return Fail(isRequest ? DialogueValidationError.InvalidRequest : DialogueValidationError.MalformedJson,
                            "Expected ':' after property name.", out error, out reason);
                    }

                    SkipWhitespace();
                    if (isRequest)
                    {
                        if (key == "requestDeclined")
                        {
                            if (Declined || requestPlace != null || !Consume('t') || !Consume('r') || !Consume('u') || !Consume('e'))
                                return Fail(DialogueValidationError.InvalidRequest, "Invalid refusal.", out error, out reason);
                            Declined = true;
                        }
                        else if (Declined || requestPlace != null || !TryReadRequest(out requestPlace))
                        {
                            return Fail(DialogueValidationError.InvalidRequest, "Invalid request proposal.", out error, out reason);
                        }
                    }
                    else if (!TryReadDialogueField(key, ref text, ref intent, out error, out reason))
                    {
                        return false;
                    }

                    SkipWhitespace();
                    if (Consume(','))
                    {
                        continue;
                    }

                    if (Consume('}'))
                    {
                        break;
                    }

                    return Fail(DialogueValidationError.MalformedJson, "Expected ',' or '}'.", out error, out reason);
                }

                SkipWhitespace();
                if (_index != _content.Length)
                {
                    return Fail(DialogueValidationError.MalformedJson, "Unexpected trailing content.", out error, out reason);
                }

                if (text == null || intent == null)
                {
                    return Fail(DialogueValidationError.MissingField, "Both text and intent are required.", out error, out reason);
                }

                return true;
            }

            internal bool ReadEvaluation(out int delta, out string reason)
            {
                delta = 0;
                reason = null;
                bool hasDelta = false;
                SkipWhitespace();
                if (!Consume('{')) return false;
                for (int field = 0; field < 2; field++)
                {
                    SkipWhitespace();
                    if (!TryReadString(out var key)) return false;
                    SkipWhitespace();
                    if (!Consume(':')) return false;
                    SkipWhitespace();
                    if (key == "delta" && !hasDelta)
                    {
                        var negative = Consume('-');
                        if (_index == _content.Length || _content[_index] < '0' || _content[_index] > '2') return false;
                        delta = (_content[_index++] - '0') * (negative ? -1 : 1);
                        hasDelta = true;
                    }
                    else if (key == "reason" && reason == null)
                    {
                        if (!TryReadString(out reason) || string.IsNullOrWhiteSpace(reason) ||
                            StringInfo.ParseCombiningCharacters(reason).Length > 40) return false;
                        foreach (char c in reason)
                            if (char.IsControl(c) || c == '\u2028' || c == '\u2029') return false;
                    }
                    else return false;
                    SkipWhitespace();
                    if (!Consume(field == 0 ? ',' : '}')) return false;
                }
                SkipWhitespace();
                return hasDelta && reason != null && _index == _content.Length;
            }

            private bool TryReadRequest(out string place)
            {
                place = null;
                string type = null;
                if (!Consume('{')) return false;
                for (var field = 0; field < 2; field++)
                {
                    SkipWhitespace();
                    if (!TryReadString(out var key)) return false;
                    SkipWhitespace();
                    if (!Consume(':')) return false;
                    SkipWhitespace();
                    if (!TryReadString(out var value)) return false;
                    if (key == "type" && type == null) type = value;
                    else if (key == "place" && place == null) place = value;
                    else return false;
                    SkipWhitespace();
                    if (!Consume(field == 0 ? ',' : '}')) return false;
                }

                return type == "go_to" && place != null && _requestPlaces.ContainsKey(place);
            }

            private bool TryReadDialogueField(string key, ref string text, ref string intent,
                out DialogueValidationError error, out string reason)
            {
                error = DialogueValidationError.None;
                reason = null;
                if (!Peek('"'))
                {
                    return Fail(DialogueValidationError.WrongFieldType, "Property value must be a string.", out error, out reason);
                }

                if (!TryReadString(out var value))
                {
                    return Fail(DialogueValidationError.MalformedJson, "Invalid JSON string.", out error, out reason);
                }

                if (key == "text")
                {
                    if (text != null)
                        return Fail(DialogueValidationError.DuplicateField, "Duplicate text property.", out error, out reason);
                    text = value;
                }
                else
                {
                    if (intent != null)
                        return Fail(DialogueValidationError.DuplicateField, "Duplicate intent property.", out error, out reason);
                    intent = value;
                }

                return true;
            }

            private bool TryReadString(out string value)
            {
                value = null;
                if (!Consume('"'))
                {
                    return false;
                }

                var builder = new StringBuilder();
                while (_index < _content.Length)
                {
                    var character = _content[_index++];
                    if (character == '"')
                    {
                        value = builder.ToString();
                        return true;
                    }

                    if (character < 0x20)
                    {
                        return false;
                    }

                    if (character != '\\')
                    {
                        if (char.IsHighSurrogate(character))
                        {
                            if (_index >= _content.Length || !char.IsLowSurrogate(_content[_index]))
                            {
                                return false;
                            }

                            builder.Append(character);
                            builder.Append(_content[_index++]);
                        }
                        else if (char.IsLowSurrogate(character))
                        {
                            return false;
                        }
                        else
                        {
                            builder.Append(character);
                        }

                        continue;
                    }

                    if (_index >= _content.Length)
                    {
                        return false;
                    }

                    var escaped = _content[_index++];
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
                            if (!TryReadUnicodeEscape(out var codeUnit))
                            {
                                return false;
                            }

                            if (char.IsHighSurrogate(codeUnit))
                            {
                                if (_index + 1 >= _content.Length || _content[_index] != '\\' || _content[_index + 1] != 'u')
                                {
                                    return false;
                                }

                                _index += 2;
                                if (!TryReadUnicodeEscape(out var lowUnit) || !char.IsLowSurrogate(lowUnit))
                                {
                                    return false;
                                }

                                builder.Append(codeUnit);
                                builder.Append(lowUnit);
                            }
                            else if (char.IsLowSurrogate(codeUnit))
                            {
                                return false;
                            }
                            else
                            {
                                builder.Append(codeUnit);
                            }

                            break;
                        default:
                            return false;
                    }
                }

                return false;
            }

            private bool TryReadUnicodeEscape(out char value)
            {
                value = default;
                if (_index + 4 > _content.Length)
                {
                    return false;
                }

                var parsed = 0;
                for (var offset = 0; offset < 4; offset++)
                {
                    var character = _content[_index + offset];
                    int digit;
                    if (character >= '0' && character <= '9') digit = character - '0';
                    else if (character >= 'a' && character <= 'f') digit = character - 'a' + 10;
                    else if (character >= 'A' && character <= 'F') digit = character - 'A' + 10;
                    else return false;
                    parsed = (parsed << 4) | digit;
                }

                _index += 4;
                value = (char)parsed;
                return true;
            }

            private void SkipWhitespace()
            {
                while (_index < _content.Length && char.IsWhiteSpace(_content[_index]))
                {
                    _index++;
                }
            }

            private bool Peek(char expected)
            {
                return _index < _content.Length && _content[_index] == expected;
            }

            private bool Consume(char expected)
            {
                if (!Peek(expected))
                {
                    return false;
                }

                _index++;
                return true;
            }

            private static bool Fail(
                DialogueValidationError error,
                string reason,
                out DialogueValidationError outError,
                out string outReason)
            {
                outError = error;
                outReason = reason;
                return false;
            }
        }
    }
}
