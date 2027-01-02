using System.Text;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Source.Materials;

internal sealed record VmtEntry(string Key, string? Value, List<VmtEntry>? Children)
{
    internal bool Is(string key) => Key.Equals(key, StringComparison.OrdinalIgnoreCase);
    internal string? Get(string name) => Children?.LastOrDefault(e => e.Is(name))?.Value;
}

// Keep repeated blocks (especially proxies) and literal backslashes. Includes
// go through the scene's virtual mounts, never through the process filesystem.
internal sealed class Vmt(Func<string, Resource> find, string baseline, CancellationToken token)
{
    private readonly HashSet<string> includes = new(StringComparer.OrdinalIgnoreCase);
    internal string Shader { get; private set; } = "";
    private long remainingBytes = 4 << 20;
    private int remainingEntries = 65536;

    internal VmtEntry Read(Resource resource)
    {
        token.ThrowIfCancellationRequested();
        if (includes.Count >= 32 || !includes.Add(resource.VirtualPath))
            throw new InvalidDataException($"Recursive VMT include '{resource.VirtualPath}'.");
        try
        {
            string text;
            using (var stream = resource.Open(token))
            {
                if ((remainingBytes -= stream.Length) < 0)
                    throw new InvalidDataException("VMT include size limit exceeded.");
                using var reader = new StreamReader(stream, Encoding.UTF8, true);
                text = reader.ReadToEnd().TrimEnd('\0', '\r', '\n', ' ', '\t');
            }
            var input = new Tokens(text);
            var bases = new List<string>();
            while (input.Peek() is "#include" or "#base")
            {
                input.Next();
                bases.Add(input.Next());
            }
            string shader = input.Next();
            if (includes.Count == 1 || Shader.Equals("patch", StringComparison.OrdinalIgnoreCase))
                Shader = shader;
            if (string.IsNullOrWhiteSpace(shader) || input.Next() != "{")
                throw new InvalidDataException("Expected a VMT shader block.");
            var fields = Block(input, 0);
            if (input.Peek() != null) throw new InvalidDataException("Unexpected data after VMT block.");
            fields = Select(fields, shader);
            foreach (string path in bases)
                Merge(fields, Read(find(path)).Children!, false);
            var doc = new VmtEntry(shader, null, fields);
            if (!doc.Is("patch")) return doc;
            string parent = doc.Get("include") ?? throw new InvalidDataException("Patch has no include.");
            var result = Read(find(parent));
            foreach (var e in fields)
                if (e.Children != null && (e.Is("replace") || e.Is("insert")))
                    Merge(result.Children!, Select(e.Children, result.Key), e.Is("replace"));
            return result;
        }
        finally { includes.Remove(resource.VirtualPath); }
    }

    private static void Merge(List<VmtEntry> fields, List<VmtEntry> updates, bool replace)
    {
        var indices = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < fields.Count; i++) indices[fields[i].Key] = i;
        foreach (var e in updates)
        {
            if (indices.TryGetValue(e.Key, out int index))
            {
                if (fields[index].Children is { } sub && e.Children != null)
                    Merge(sub, e.Children, replace);
                else if (replace) fields[index] = e;
            }
            else if (!replace)
            {
                indices[e.Key] = fields.Count;
                fields.Add(e);
            }
        }
    }

    private List<VmtEntry> Block(Tokens input, int depth)
    {
        if (depth > 48) throw new InvalidDataException("VMT nesting limit exceeded.");
        List<VmtEntry> fields = [];
        while (true)
        {
            token.ThrowIfCancellationRequested();
            string key = input.Next();
            if (key == "}") break;
            if (--remainingEntries < 0 || key is "" or "{")
                throw new InvalidDataException("Invalid or excessive VMT keys.");
            string value = input.Next();
            if (value == "}") throw new InvalidDataException($"Missing value for '{key}'.");
            // Some stock model VMTs use three unquoted scalars for a tint.
            // Restrict continuation to vector keys and numeric tokens.
            if (key.ToLowerInvariant() is "$color" or "$color2" or "$envmaptint" or "$selfillumtint"
                or "$detailtint" or "$phongtint" or "$phongfresnelranges" && Numeric(value))
            {
                for (int i = 0; i < 2 && Numeric(input.Peek()); i++) value += " " + input.Next();
            }
            var children = value == "{" ? Block(input, depth + 1) : null;
            if (input.Peek() is { } test &&
                (test.StartsWith("[$", StringComparison.Ordinal) || test.StartsWith("[!$", StringComparison.Ordinal)))
            {
                string condition = input.Next().Trim('[', ']');
                if (Active(condition, Shader) != true) continue;
            }

            fields.Add(new(key, children == null ? value : null, children));
        }
        return fields;
    }

    private static bool Numeric(string? text) => float.TryParse(text, System.Globalization.NumberStyles.Float,
        System.Globalization.CultureInfo.InvariantCulture, out _);

    // Parse the tree first. Even a #base in a nested block must not touch
    // the resource set until all its enclosing conditions have matched.
    private List<VmtEntry> Select(List<VmtEntry> entries, string shader)
    {
        List<VmtEntry> fields = [], overrides = [];
        foreach (var e in entries)
        {
            token.ThrowIfCancellationRequested();
            string key = e.Key;
            int split = key.IndexOf('?');
            bool conditional = false;
            if (split > 0 && Active(key[..split], shader) is bool match)
            {
                if (!match) continue;
                key = key[(split + 1)..];
                conditional = true;
            }
            if (e.Children != null && Active(key, shader) is bool use)
            {
                if (use) overrides.AddRange(Select(e.Children, shader));
                continue;
            }
            if (e.Is("#base") || e.Is("#include"))
            {
                if (e.Value == null) throw new InvalidDataException("Expected a VMT include path.");
                Merge(fields, Read(find(e.Value)).Children!, false);
                continue;
            }

            // The included document supplies the actual shader, possibly
            // through another Patch. Keep edits raw until Read resolves it.
            bool patchEdit = shader.Equals("patch", StringComparison.OrdinalIgnoreCase) &&
                (key.Equals("insert", StringComparison.OrdinalIgnoreCase) ||
                 key.Equals("replace", StringComparison.OrdinalIgnoreCase));
            var children = e.Children == null || patchEdit ? e.Children : Select(e.Children, shader);
            (conditional ? overrides : fields).Add(new(key, e.Value, children));
        }
        fields.AddRange(overrides);
        return fields;
    }

    // Both reference HLMVs use the DX9 model path. Model the PC LDR preview,
    // with shader-model-specific blocks layered over general DX9 parameters.
    private bool? Active(string expression, string shader)
    {
        string key = expression.Trim().ToLowerInvariant().Replace(" ", "");
        // A qualified override is a conjunction, e.g. VertexLitGeneric_HDR_DX9.
        // Match the complete shader name (which can itself contain underscores).
        if (key.StartsWith(shader + "_", StringComparison.OrdinalIgnoreCase))
            key = key[(shader.Length + 1)..];
        // Both baselines support the PC DX9 shader-model 2_b path.
        key = key.Replace("dx90_20b", "dx90").Replace("dx9_20b", "dx9");
        if (!key.Contains('_')) return Term(key);
        bool unknown = false, qualified = false;
        foreach (string part in key.Split('_'))
        {
            bool? enabled = Term(part);
            if (enabled == false) return false;
            qualified |= enabled == true;
            unknown |= enabled == null;
        }
        if (!unknown) return true;
        return qualified ? false : null;
    }

    private bool? Term(string key)
    {
        bool negate = key.StartsWith('!') && !key.StartsWith("!=");
        if (negate) key = key[1..];
        key = key.TrimStart('$');
        bool? result = key switch
        {
            "win32" or "windows" or "pc" or "ldr" or "dx9" or "srgb" or "srgbread" => true,
            "360" or "x360" or "xbox" or "ps3" or "osx" or "linux" or "posix" or "hdr" or "lowend" => false,
            "win64" => baseline.Equals("sdk2013mp", StringComparison.OrdinalIgnoreCase),
            _ => DxCondition(key)
        };
        return negate ? !result : result;
    }

    private static bool? DxCondition(string key)
    {
        int dx = key.IndexOf("dx", StringComparison.Ordinal);
        if (dx < 0 || !int.TryParse(key[(dx + 2)..], out int level)) return null;
        if (level < 10) level *= 10;
        const int current = 90;
        return key[..dx] switch
        {
            "<" => current < level, "<=" => current <= level,
            ">" => current > level, ">=" => current >= level,
            "" or "=" or "==" => current == level, "!=" => current != level,
            _ => null
        };
    }

    private sealed class Tokens(string text)
    {
        private int at;
        private string? buffered;
        internal string? Peek() => buffered ??= Scan();
        internal string Next()
        {
            string value = Peek() ?? throw new InvalidDataException("Unexpected end of VMT.");
            buffered = null;
            return value;
        }

        private string? Scan()
        {
            while (at < text.Length)
            {
                if (char.IsWhiteSpace(text[at])) { at++; continue; }
                if (text.AsSpan(at).StartsWith("//"))
                {
                    while (at < text.Length && text[at] is not ('\n' or '\r')) at++;
                    continue;
                }
                if (text.AsSpan(at).StartsWith("/*"))
                {
                    int end = text.IndexOf("*/", at + 2, StringComparison.Ordinal);
                    if (end < 0) throw new InvalidDataException("Unterminated VMT comment.");
                    at = end + 2;
                    continue;
                }
                char first = text[at++];
                if (first is '{' or '}') return first.ToString();
                if (first == '"')
                {
                    int end = text.IndexOf('"', at);
                    if (end < 0) throw new InvalidDataException("Unterminated VMT string.");
                    string value = text[at..end];
                    at = end + 1;
                    return value;
                }
                int start = at - 1;
                while (at < text.Length && !char.IsWhiteSpace(text[at]) && text[at] is not ('{' or '}' or '"')) at++;
                return text[start..at];
            }
            return null;
        }
    }
}
