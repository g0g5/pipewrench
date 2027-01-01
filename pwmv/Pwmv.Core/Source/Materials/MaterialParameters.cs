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
        "$receiveflashlight", "$flashlightnolambert",
        "$multipass" // DX6/7 pass selection has no effect on a DX9 model.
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

    internal static float Bit(bool value) => value ? 1 : 0;

    internal Vector4 Plane(string key, Vector4 fallback)
    {
        if (Get(key) is not { } raw) return fallback;
        var parts = Parts(raw);
        if (parts.Length == 4 && Parse(parts[0], out float x) && Parse(parts[1], out float y) &&
            Parse(parts[2], out float z) && Parse(parts[3], out float w)) return new(x, y, z, w);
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
        if (parts.Length == 2 && Parse(parts[0], out float x) && Parse(parts[1], out float y))
            return new(x, y, 0);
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
        if (kind == "empty") return true;
        if (target == null || !target.StartsWith('$')) return false;
        float Input(string key, float fallback = 0)
        {
            if (proxy.Get(key) is not { } raw) return fallback;
            if (raw.StartsWith('$'))
            {
                if (raw.EndsWith(']') && raw.IndexOf('[') is > 0 and var open)
                {
                    if (!int.TryParse(raw.AsSpan(open + 1, raw.Length - open - 2), out int i) || i is < 0 or > 2)
                        return float.NaN;
                    var keyName = raw[..open];
                    return Vector(keyName, keyName.Equals("$color", StringComparison.OrdinalIgnoreCase)
                        ? Vector3.One : new(float.NaN))[i];
                }
                raw = Get(raw) ?? (raw.Equals("$alpha", StringComparison.OrdinalIgnoreCase) ? "1" : "");
            }
            return Parse(raw, out float x) ? x : float.NaN;
        }
        // A variable copy may carry a texture name, transform or entire
        // vector. Component destinations still use the scalar route below.
        bool whole = !target.Contains('[');
        string? Copy(string key)
        {
            string? source = proxy.Get(key);
            return source?.StartsWith('$') == true && !source.Contains('[') ? Get(source) : null;
        }
        if (whole && kind == "equals" && Copy("srcvar1") is { } sourceValue)
        {
            values[target] = sourceValue;
            return true;
        }

        float a = Input("srcvar1", float.NaN), b = Input("srcvar2", float.NaN);
        if (whole && kind == "lessorequal" && float.IsFinite(a) && float.IsFinite(b) &&
            Copy(a <= b ? "lessequalvar" : "greatervar") is { } selected)
        {
            values[target] = selected;
            return true;
        }
        float period = Input("sineperiod", 1);
        if (period == 0) period = 1;
        float min = Input("sinemin"), max = Input("sinemax", 1);
        static float Limit(float x, float lo, float hi) => MathF.Min(MathF.Max(lo, hi), MathF.Max(MathF.Min(lo, hi), x));
        static float Wrap(float x, float lo, float hi)
        {
            if (hi <= lo) return lo;
            float relative = (x - lo) % (hi - lo);
            return relative + (x < lo ? hi : lo);
        }
        float Compute(float a, float b) => kind switch
        {
            "sine" => min + (max - min) * (.5f - .5f * MathF.Sin(MathF.Tau * Input("timeoffset") / period)),
            "linearramp" => Input("initialvalue"),
            "currenttime" or "animatedtexture" => 0,
            "equals" => a, "add" => a + b, "subtract" => a - b, "multiply" => a * b,
            "divide" => b == 0 ? a : a / b, "abs" => Math.Abs(a), "frac" => a - MathF.Truncate(a),
            "int" => MathF.Truncate(a),
            "exponential" => Limit(Input("scale", 1) * MathF.Exp(a + Input("offset")),
                Input("minval", float.MinValue), Input("maxval", float.MaxValue)),
            "wrapminmax" => Wrap(a, Input("minval"), Input("maxval", 1)),
            "lessorequal" when float.IsFinite(a) && float.IsFinite(b) =>
                Input(a <= b ? "lessequalvar" : "greatervar", float.NaN),
            "selectfirstifnonzero" when float.IsFinite(a) => a != 0 ? a : b,
            "clamp" => Limit(a, Input("min"), Input("max", 1)),
            _ => float.NaN
        };
        if (whole && kind is "add" or "subtract" or "multiply" or "divide" or "frac" or "int" or "clamp" or "selectfirstifnonzero")
        {
            bool IsVector(string key) => Copy(key)?.TrimStart() is { Length: > 0 } v && v[0] is '[' or '{';
            Vector3 Source(string key, float scalar) => IsVector(key)
                ? Vector(proxy.Get(key)!, new(float.NaN)) : new(scalar);
            if (IsVector("srcvar1") || IsVector("srcvar2"))
            {
                var x = Source("srcvar1", a);
                var y = Source("srcvar2", b);
                var z = kind == "selectfirstifnonzero" ? (x == Vector3.Zero ? y : x) :
                    new Vector3(Compute(x.X, y.X), Compute(x.Y, y.Y), Compute(x.Z, y.Z));
                if (!float.IsFinite(z.LengthSquared())) return false;
                values[target] = FormattableString.Invariant($"[{z.X} {z.Y} {z.Z}]");
                return true;
            }
        }
        float result = Compute(a, b);
        if (kind == "texturetransform")
        {
            Vector3 Param(string name, Vector3 fallback) => proxy.Get(name) is { } source
                ? Vector(source, new(float.NaN)) : fallback;
            Vector3 center = Param("centervar", new(.5f)), scale = Param("scalevar", Vector3.One);
            Vector3 translate = Param("translatevar", default);
            float rotation = Input("rotatevar");
            if (!float.IsFinite(center.X + scale.X + translate.X + rotation)) return false;
            values[target] = FormattableString.Invariant($"center {center.X} {center.Y} scale {scale.X} {scale.Y} rotate {rotation} translate {translate.X} {translate.Y}");
            return true;
        }
        if (kind == "texturescroll")
        {
            float scale = Input("texturescale", 1);
            if (!float.IsFinite(scale)) return false;
            values[target] = FormattableString.Invariant($"center 0 0 scale {scale} {scale}");
            return true;
        }
        if (!float.IsFinite(result) || Math.Abs(result) > 1e10f) return false;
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
