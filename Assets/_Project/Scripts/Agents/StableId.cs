using System;

namespace Hearthvale.Agents
{
    internal static class StableId
    {
        public const int MaxLength = 64;

        public static bool TryValidate(string value, out string error)
        {
            if (string.IsNullOrEmpty(value))
            {
                error = "ID must not be null or empty.";
                return false;
            }

            if (value.Length > MaxLength)
            {
                error = $"ID must not exceed {MaxLength} characters.";
                return false;
            }

            if (value[0] == '.' || value[0] == '-' || value[0] == '_' || char.IsWhiteSpace(value[0]))
            {
                error = "ID must start with an ASCII letter or digit.";
                return false;
            }

            for (var index = 0; index < value.Length; index++)
            {
                var character = value[index];
                var valid = (character >= 'a' && character <= 'z') ||
                            (character >= 'A' && character <= 'Z') ||
                            (character >= '0' && character <= '9') ||
                            character == '.' || character == '-' || character == '_';
                if (!valid)
                {
                    error = $"ID contains unsupported character '{character}' at index {index}.";
                    return false;
                }
            }

            error = null;
            return true;
        }
    }
}
