using System;
using System.Globalization;

namespace Hearthvale.LLM
{
    public enum DialoguePlayerInputError
    {
        None = 0,
        Empty = 1,
        TooLong = 2,
        ControlCharacter = 3
    }

    public readonly struct DialoguePlayerInputValidationResult
    {
        public DialoguePlayerInputValidationResult(
            DialoguePlayerInputError error,
            string normalizedText,
            int textElementCount)
        {
            Error = error;
            NormalizedText = normalizedText ?? string.Empty;
            TextElementCount = textElementCount;
        }

        public bool IsValid => Error == DialoguePlayerInputError.None;
        public DialoguePlayerInputError Error { get; }
        public string NormalizedText { get; }
        public int TextElementCount { get; }
        public string ErrorReason => DialoguePlayerInputValidator.GetChineseReason(Error);
    }

    /// <summary>
    /// Pure C# validator for player free-text dialogue input. Pipeline: trim, reject empty,
    /// reject more than 100 Unicode text elements (never truncates), reject control characters
    /// (C0 includes newline/tab/carriage return, DEL and C1). Valid input is returned trimmed and
    /// is submitted verbatim.
    /// </summary>
    public static class DialoguePlayerInputValidator
    {
        public const int MaxTextElements = 100;

        public static DialoguePlayerInputValidationResult Validate(string rawInput)
        {
            var trimmed = (rawInput ?? string.Empty).Trim();
            var elementCount = trimmed.Length == 0 ? 0 : StringInfo.ParseCombiningCharacters(trimmed).Length;
            if (elementCount == 0)
            {
                return new DialoguePlayerInputValidationResult(DialoguePlayerInputError.Empty, string.Empty, 0);
            }

            if (elementCount > MaxTextElements)
            {
                return new DialoguePlayerInputValidationResult(
                    DialoguePlayerInputError.TooLong,
                    string.Empty,
                    elementCount);
            }

            for (var index = 0; index < trimmed.Length; index++)
            {
                if (char.IsControl(trimmed[index]))
                {
                    return new DialoguePlayerInputValidationResult(
                        DialoguePlayerInputError.ControlCharacter,
                        string.Empty,
                        elementCount);
                }
            }

            return new DialoguePlayerInputValidationResult(DialoguePlayerInputError.None, trimmed, elementCount);
        }

        public static bool TryValidate(string rawInput, out DialoguePlayerInputValidationResult result)
        {
            result = Validate(rawInput);
            return result.IsValid;
        }

        public static string GetChineseReason(DialoguePlayerInputError error)
        {
            switch (error)
            {
                case DialoguePlayerInputError.None:
                    return string.Empty;
                case DialoguePlayerInputError.Empty:
                    return "请输入内容后再发送。";
                case DialoguePlayerInputError.TooLong:
                    return "消息过长：最多 " + MaxTextElements + " 个字符（按文本元素计），请精简后再发送。";
                case DialoguePlayerInputError.ControlCharacter:
                    return "消息包含不允许的控制字符（如换行、制表符），请修改后再发送。";
                default:
                    return "输入不合法，请修改后再发送。";
            }
        }
    }
}