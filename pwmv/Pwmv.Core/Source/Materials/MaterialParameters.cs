using System.Globalization;
using System.Numerics;

namespace Pwmv.Core.Source.Materials;

// Read parameters by name so an extension only has to consume its own keys.
// What remains is reported individually instead of silently disappearing.
internal sealed class MaterialParameters
{
    private readonly Dictionary<string, string> values = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> consumed = new(StringComparer.OrdinalIgnoreCase)
    {
        "$surfaceprop", "$surfaceprop2", "$model", "$nodecal", "$decal", "$nofog",
        "$receiveflashlight"
    };
    internal readonly HashSet<string> Unsupported = new(StringComparer.OrdinalIgnoreCase);

    internal MaterialParameters() { }

    internal MaterialParameters(VmtEntry doc)
    {
        foreach (var e in doc.Children!)
        {
            if (e.Value != null) values[e.Key] = e.Value;
            else if (!e.Is("Proxies") && !e.Is("Fallback") && !e.Is("ToolParameters"))
                Unsupported.Add(e.Key);
        }
        foreach (var e in doc.Children.Where(e => e.Is("Proxies") && e.Children != null))
            foreach (var proxy in e.Children!)
                if (!Evaluate(proxy)) Unsupported.Add("Proxies/" + proxy.Key);
    }

    internal string? Get(string key)
    {
        consumed.Add(key);
        return values.GetValueOrDefault(key);
    }

    internal string[] Unhandled()
    {
        foreach (string key in values.Keys)
            if (!consumed.Contains(key) && !key.StartsWith('%')) Unsupported.Add(key);
        return Unsupported.ToArray();
    }

    private static bool Parse(string? s, out float value) =>
        float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
        && float.IsFinite(value) && Math.Abs(value) <= 1e10f;

    internal float Number(string key, float fallback = 0)
    {
        if (Get(key) is not { } raw) return fallback;
        if (Parse(raw, out float value)) return value;
        if (bool.TryParse(raw, out bool flag)) return flag ? 1 : 0;
        Unsupported.Add(key);
        return fallback;
    }

    internal bool Flag(string key) => Number(key) != 0;

    private static string[] Parts(string value) =>
        value.Trim().Trim('[', ']', '{', '}').Split([' ', '\t', '\r', '\n', ','], StringSplitOptions.RemoveEmptyEntries);

    internal Vector3 Vector(string key, Vector3 fallback)
    {
        if (Get(key) is not { } text) return fallback;
        var parts = Parts(text);
        if (parts.Length == 1 && Parse(parts[0], out float scalar)) return new(scalar);
        if (parts.Length >= 3 && Parse(parts[0], out float r) && Parse(parts[1], out float g) && Parse(parts[2], out float b))
            return new Vector3(r, g, b) / (text.TrimStart().StartsWith('{') ? 255 : 1);
        Unsupported.Add(key);
        return fallback;
    }

    internal static Vector3 Linear(Vector3 gamma)
    {
        static float Channel(float c) => c > 1 ? c : MathF.Pow(Math.Max(0, c), 2.2f);
        return new(Channel(gamma.X), Channel(gamma.Y), Channel(gamma.Z));
    }

    internal Matrix3x2 Transform(string key, Matrix3x2 fallback)
    {
        if (Get(key) is not { } raw) return fallback;
        string[] fields = Parts(raw);
        Vector2 center = new(.5f), scale = Vector2.One, offset = default;
        float rotation = 0;
        int i = 0;
        while (i < fields.Length)
        {
            string op = fields[i++].ToLowerInvariant();
            if (i == fields.Length || !Parse(fields[i++], out float x)) return Invalid();
            if (op == "rotate") { rotation = x; continue; }
            if (i == fields.Length || !Parse(fields[i++], out float y)) return Invalid();
            switch (op)
            {
                case "center": center = new(x, y); break;
                case "scale": scale = new(x, y); break;
                case "translate": offset = new(x, y); break;
                default: return Invalid();
            }
        }
        return Matrix3x2.CreateTranslation(-center) * Matrix3x2.CreateScale(scale) *
            Matrix3x2.CreateRotation(rotation * (MathF.PI / 180)) * Matrix3x2.CreateTranslation(center + offset);

        Matrix3x2 Invalid()
        {
            Unsupported.Add(key);
            return fallback;
        }
    }

    // Resolve has no clock. Use the fixed preview time t=0, including in
    // chained computations. Never invent game-entity values for a proxy.
    private bool Evaluate(VmtEntry proxy)
    {
        string kind = proxy.Key.ToLowerInvariant();
        string? target = proxy.Get(kind switch
        {
            "texturescroll" => "texturescrollvar",
            "animatedtexture" => "animatedtextureframenumvar",
            _ => "resultvar"
        });
        if (target == null || !target.StartsWith('$')) return false;
        float Input(string key, float fallback = 0)
        {
            if (proxy.Get(key) is not { } raw) return fallback;
            if (raw.StartsWith('$')) raw = Get(raw) ?? (raw.Equals("$alpha", StringComparison.OrdinalIgnoreCase) ? "1" : "");
            return Parse(raw, out float x) ? x : float.NaN;
        }
        float a = Input("srcvar1", float.NaN), b = Input("srcvar2", float.NaN);
        float period = Input("sineperiod", 1);
        if (period == 0) period = 1;
        float min = Input("sinemin"), max = Input("sinemax", 1);
        float result = kind switch
        {
            "sine" => min + (max - min) * (.5f - .5f * MathF.Sin(MathF.Tau * Input("timeoffset") / period)),
            "linearramp" => Input("initialvalue"),
            "currenttime" or "animatedtexture" => 0,
            "equals" => a, "add" => a + b, "subtract" => a - b, "multiply" => a * b,
            "divide" when b != 0 => a / b, "abs" => Math.Abs(a), "frac" => a - MathF.Floor(a),
            "int" => MathF.Truncate(a),
            "clamp" => MathF.Min(Input("max", 1), MathF.Max(Input("min"), a)),
            _ => float.NaN
        };
        if (kind == "texturescroll")
        {
            float scale = Input("texturescale", 1);
            if (!float.IsFinite(scale)) return false;
            values[target] = FormattableString.Invariant($"center 0 0 scale {scale} {scale}");
            return true;
        }
        if (!float.IsFinite(result)) return false;
        string value = result.ToString(CultureInfo.InvariantCulture);
        int start = target.IndexOf('[');
        if (start > 0 && target.EndsWith(']'))
        {
            if (!int.TryParse(target.AsSpan(start + 1, target.Length - start - 2), out int component)
                || component is < 0 or > 2) return false;
            target = target[..start];
            var vector = Vector(target, Vector3.One);
            vector[component] = result;
            value = FormattableString.Invariant($"[{vector.X} {vector.Y} {vector.Z}]");
            consumed.Remove(target);
        }
        values[target] = value;
        return true;
    }
}
