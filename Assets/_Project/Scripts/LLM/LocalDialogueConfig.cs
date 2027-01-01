using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;

namespace Hearthvale.LLM
{
    // Short-lived, never serialized back to disk or retained by the runtime.
    internal sealed class LocalDialogueConfig
    {
        private const int MaxBytes = 64 * 1024;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
        // Unity's JSON reader accepts trailing commas and even a missing closing brace.
        // Require a complete flat object of scalar settings before decoding its values.
        private const string Space = @"[ \t\r\n]*";
        private const string Quoted = @"""(?>[^""\\\x00-\x1f]|\\(?:[""\\/bfnrt]|u[0-9a-fA-F]{4}))*""";
        private const string Field = Quoted + Space + ":" + Space +
            "(?:" + Quoted + "|null|true|false|-?(?:0|[1-9][0-9]*))" + Space;
        private static readonly Regex ObjectSyntax = new Regex(
            @"\A" + Space + "{" + Space + "(?:" + Field + "(?:," + Space + Field + ")*)?}" + Space + @"\z",
            RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        private readonly Dictionary<string, XmlElement> _fields = new Dictionary<string, XmlElement>();

        internal sealed class InvalidField : Exception
        {
            internal string Name { get; }
            internal InvalidField(string name) { Name = name; }
        }

        internal static string ReadFile(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new IOException();
            try
            {
                using var file = File.OpenRead(Path.Combine(directory, "llm.local.json"));
                if (file.Length > MaxBytes) throw new InvalidDataException();
                using var reader = new StreamReader(file, Utf8, false);
                return reader.ReadToEnd();
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
        }

        internal LocalDialogueConfig(string json)
        {
            if (json == null) return;
            if (json.Length > 0 && json[0] == '\uFEFF') json = json.Substring(1);
            var bytes = Utf8.GetBytes(json);
            if (bytes.Length == 0 || bytes.Length > MaxBytes || !ObjectSyntax.IsMatch(json)) throw new InvalidDataException();
            var quotas = new XmlDictionaryReaderQuotas { MaxDepth = 4, MaxStringContentLength = MaxBytes };
            using var reader = JsonReaderWriterFactory.CreateJsonReader(bytes, quotas);
            var document = new XmlDocument { XmlResolver = null };
            document.Load(reader);
            var root = document.DocumentElement;
            if (root?.GetAttribute("type") != "object") throw new InvalidDataException();
            foreach (XmlElement field in root.ChildNodes)
                _fields.Add(field.Name, field);
        }

        internal string Get(string variable)
        {
            var name = variable switch
            {
                "HEARTHVALE_LLM_PROVIDER" => "provider",
                "DEEPSEEK_API_KEY" => "deepseekApiKey",
                "DEEPSEEK_MODEL" => "deepseekModel",
                "DEEPSEEK_BASE_URL" => "deepseekBaseUrl",
                "OLLAMA_HOST" => "ollamaHost",
                "OLLAMA_MODEL" => "ollamaModel",
                "HEARTHVALE_LLM_TIMEOUT_SECONDS" => "timeoutSeconds",
                _ => throw new ArgumentOutOfRangeException()
            };
            if (!_fields.TryGetValue(name, out var field)) return null;
            var type = field.GetAttribute("type");
            if (type == "null") return null;
            if (type != "string" && !(name == "timeoutSeconds" && type == "number"))
                throw new InvalidField(name);
            return field.InnerText;
        }
    }
}
