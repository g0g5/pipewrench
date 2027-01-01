using System.Numerics;
using Pipewrench.Assets.Studio;
using static Pipewrench.Assets.Studio.SourceMdlIkRule;
using static Pipewrench.Assets.Studio.SourceMdlAnimationDesc49;
using static Pwmv.Core.Source.LocalTransform;

namespace Pwmv.Core.Source;

// Stateless across frames. Resolve sequence locks around each layer stack,
// then resolve the accumulated constraints against the composed skeleton.
internal sealed class SourceIk(SourceLibrary library)
{
    private readonly SourceMdlFileData49 mdl = library.Root;
    internal readonly record struct Chain(int Hip, int Knee, int Foot, Vector3 Bend);
    internal readonly record struct Lock(Chain Chain, SourceMdlIkLock Settings, LocalTransform Foot,
        Vector3 Pole, Vector3? Knee);

    private readonly record struct Rule(int Type, int Slot, int Bone, float Influence, float Layer,
        LocalTransform Offset);
    private readonly SortedDictionary<int, List<Rule>> rules = [];
    private readonly HashSet<int> sequenceLocks = [];

    private bool TryChain(int index, out Chain chain)
    {
        chain = default;
        if ((uint)index >= mdl.ikChainCount || mdl.theIkChains[index].theLinks is not { Count: 3 } links)
            return false;
        chain = new(links[0].boneIndex, links[1].boneIndex, links[2].boneIndex, library.Bends[index]);
        return true;
    }

    private static LocalTransform Transform(Matrix4x4 m) =>
        new(m.Translation, Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(m)));

    internal List<Lock>? Capture(LocalTransform[] locals, List<SourceMdlIkLock>? settings, bool autoplay = false)
    {
        if (settings is not { Count: > 0 }) return null;
        var world = SourceMix.World(mdl, locals);
        List<Lock> locks = [];
        foreach (var item in settings)
        {
            if (!TryChain(item.chainIndex, out var chain)) continue;
            // Sequence locks store a bend direction only. Autoplay also
            // captures the knee pivot in model space.
            locks.Add(new(chain, item, Transform(world[chain.Foot]),
                Vector3.TransformNormal(chain.Bend, world[chain.Hip]),
                autoplay ? world[chain.Knee].Translation : null));
        }
        return locks;
    }

    internal void Restore(LocalTransform[] locals, List<Lock>? locks)
    {
        if (locks == null) return;
        var world = SourceMix.World(mdl, locals);
        foreach (var item in locks)
        {
            int foot = item.Chain.Foot;
            // Autoplay may affect only the eyes or spine. If the end
            // effector is already held, another solve can change a knee
            // that a sequence lock just placed.
            if (!item.Knee.HasValue) sequenceLocks.Add(item.Settings.chainIndex);
            else if (sequenceLocks.Contains(item.Settings.chainIndex) &&
                Vector3.DistanceSquared(world[foot].Translation, item.Foot.Position) < 1e-10f &&
                MathF.Abs(Quaternion.Dot(Transform(world[foot]).Rotation, item.Foot.Rotation)) > .999999f)
                continue;
            var target = item.Foot with { Position = Vector3.Lerp(world[foot].Translation, item.Foot.Position,
                (float)item.Settings.posWeight) };
            var original = locals[foot].Rotation;
            Fit(locals, world, item.Chain, target, item.Knee.GetValueOrDefault(), item.Pole);
            locals[foot] = locals[foot] with { Rotation =
                Quaternion.Slerp(locals[foot].Rotation, original, (float)item.Settings.localQWeight) };
        }
    }

    internal void Add(SourceClip clip, SourceBlend[] choices, double cycle, float layer)
    {
        if (clip.Sequence.ikRuleCount == 0 || mdl.ikChainCount == 0) return;
        if (cycle >= 1) cycle = (clip.Sequence.flags & STUDIO_LOOPING) != 0 ? 0 : .9999;
        for (int i = 0; i < clip.Sequence.ikRuleCount; i++)
        {
            if (choices.Any(c => c.Animation.theIkRules == null || i >= c.Animation.theIkRules.Count)) break;
            var first = choices[0].Animation.theIkRules[i];
            if (!TryChain(first.chain, out _)) continue;
            int bone = first.bone;
            if (first.type == IK_SELF && bone != -1)
            {
                if ((uint)bone >= clip.Group.Bones.Length || clip.Group.Bones[bone] < 0) continue;
                bone = clip.Group.Bones[bone];
            }

            // Unwrap each envelope near the first before averaging. A pair
            // spanning the loop seam should not land halfway through the clip.
            Vector4 times = default;
            foreach (var (anim, weight) in choices)
            {
                var r = anim.theIkRules[i];
                float shift = (float)Math.Round(first.influenceStart - r.influenceStart);
                times += (new Vector4((float)r.influenceStart, (float)r.influencePeak,
                    (float)r.influenceTail, (float)r.influenceEnd) + new Vector4(shift)) * (float)weight;
            }
            if (times.X < 0 || times.X > 1) times -= new Vector4(MathF.Floor(times.X));
            double phase = times.W > 1 && cycle < times.X ? cycle + 1 : cycle;
            float influence = SourceAnimation.Envelope(phase, times.X, times.Y, times.Z, times.W, true);
            if (influence <= .001f)
            {
                if (first.type != IK_GROUND || times.W - times.X <= .75f ||
                    (choices[0].Animation.flags & STUDIO_LOOPING) == 0) continue;
                influence = .001f;
                phase = times.W - .001;
            }
            var offset = Identity;
            if (first.type is IK_GROUND or IK_ATTACHMENT or IK_SELF or IK_WORLD &&
                !TryOffset(choices, i, phase % 1, out offset)) continue;
            if (!rules.TryGetValue(first.chain, out var list)) rules.Add(first.chain, list = []);
            if (influence * layer > .999f && first.type != IK_UNLATCH)
            {
                list.Clear();
                if (first.type == IK_RELEASE) continue;
            }
            list.Add(new(first.type, first.slot, bone, influence, layer, offset));
        }
    }

    private static bool TryOffset(SourceBlend[] choices, int index, double phase, out LocalTransform offset)
    {
        float total = 0;
        Vector3 position = default;
        Quaternion rotation = default;
        foreach (var (animation, weight) in choices)
        {
            var rule = animation.theIkRules[index];
            double t = rule.influenceEnd > 1 && phase < rule.influenceStart ? phase + 1 : phase;
            if (rule.type != IK_GROUND && (t < rule.influenceStart || t >= rule.influenceEnd)) continue;
            double span = (animation.frameCount - 1) * (rule.influenceEnd - rule.influenceStart);
            double frame = Math.Clamp((animation.frameCount - 1) * (t - rule.influenceStart), 0, Math.Max(0, Math.Round(span)));
            LocalTransform key;
            if (rule.theIkErrors is { Count: > 0 } errors)
            {
                int k = Math.Min((int)frame, errors.Count - 1);
                var a = errors[k];
                var b = errors[Math.Min(k + 1, errors.Count - 1)];
                float f = (float)(frame - k);
                key = new(Vector3.Lerp(Vector(a.pos), Vector(b.pos), f), Quaternion.Lerp(RotationOf(a.q), RotationOf(b.q), f));
            }
            else if (rule.theCompressedIkError is { } compressed)
                key = SourceAnimation.Correction(compressed, frame);
            else continue;
            total += (float)weight;
            position += key.Position * (float)weight;
            rotation += key.Rotation * (float)(Quaternion.Dot(rotation, key.Rotation) < 0 ? -weight : weight);
        }
        offset = total > 0 ? new(position / total, Quaternion.Normalize(rotation)) : Identity;
        return total > 0;
    }

    internal void Solve(LocalTransform[] locals, float groundOffsetZ)
    {
        if (rules.Count == 0) return;
        var world = SourceMix.World(mdl, locals);
        var goals = new SortedDictionary<int, LocalTransform>();
        var pads = new SortedDictionary<int, (int Chain, int Type, LocalTransform Offset, float Weight)>();
        foreach (var (id, constraints) in rules)
        {
            if (!TryChain(id, out var chain)) continue;
            var current = Transform(world[chain.Foot]);
            foreach (var r in constraints)
            {
                var previous = goals.GetValueOrDefault(id, current);
                float t = r.Layer * r.Influence;
                if (r.Type is IK_SELF or IK_WORLD)
                {
                    var basis = r.Type == IK_SELF && r.Bone >= 0 ? world[r.Bone] : Matrix4x4.Identity;
                    goals[id] = Mix(previous, Transform(r.Offset.Matrix() * basis), t);
                    continue;
                }
                if ((uint)r.Slot >= 12) continue;
                bool active = pads.TryGetValue(r.Slot, out var pad);
                if (r.Type is IK_GROUND or IK_ATTACHMENT)
                {
                    pads[r.Slot] = active && pad.Weight > 0 ?
                        (id, r.Type, Mix(pad.Offset, r.Offset, r.Layer), pad.Weight * (1 - r.Layer) + t) :
                        (id, r.Type, r.Offset, t);
                }
                else if (r.Type == IK_RELEASE)
                {
                    if (active) pads[r.Slot] = pad with { Weight = pad.Weight * (1 - t) };
                    if (goals.ContainsKey(id)) goals[id] = Mix(previous, current, t);
                }
                // UNLATCH only affects a previous frame's contact history.
            }
        }
        foreach (var (id, type, offset, weight) in pads.Values)
        {
            if (weight <= 0 || !TryChain(id, out var chain)) continue;
            var current = Transform(world[chain.Foot]);
            var local = offset.Matrix();
            Matrix4x4.Invert(local, out var inverse);
            var estimated = inverse * world[chain.Foot];
            if (type == IK_GROUND) estimated.M43 += groundOffsetZ;
            var target = Transform(local * estimated);
            goals[id] = Mix(goals.GetValueOrDefault(id, current), target, weight);
        }
        foreach (var (id, goal) in goals)
        {
            if (!TryChain(id, out var chain)) continue;
            Fit(locals, world, chain, goal, world[chain.Knee].Translation,
                Vector3.TransformNormal(chain.Bend, world[chain.Hip]));
        }
    }

    private void Fit(LocalTransform[] locals, Matrix4x4[] world, Chain chain, LocalTransform goal,
        Vector3 pivot, Vector3 pole)
    {
        var (hip, knee, foot, _) = chain;
        var origin = world[hip].Translation;
        var upper = world[knee].Translation - origin;
        var old = world[foot].Translation - origin;
        float a = upper.Length(), b = (old - upper).Length();
        if (Math.Min(a, b) < 1e-6f) return;
        float reach = (a + b) * .9998f;
        if (pole.LengthSquared() < 1e-12f)
        {
            if (old.Length() > reach || old.LengthSquared() < 1e-12f) return;
            pole = upper - Vector3.Normalize(old) * a;
            if (pole.LengthSquared() < 1e-12f) return;
            pole = Vector3.Normalize(pole);
            pivot = world[knee].Translation;
        }

        // Two spheres meet on a circle. Project the preferred bend into
        // its plane and use the cosine law to recover the circle radius.
        var delta = goal.Position - origin;
        float distance = delta.Length();
        float minimum = Math.Max(Math.Abs(a - b) * 1.15f, Math.Min(a, b) * .15f);
        var axis = distance < minimum ? old : delta;
        if (axis.LengthSquared() < 1e-12f || minimum > reach) return;
        axis = Vector3.Normalize(axis);
        var hint = pivot - origin + pole * (100 * Math.Max(a + b, distance - Math.Min(a, b)));
        var side = hint - axis * Vector3.Dot(hint, axis);
        if (side.LengthSquared() < 1e-12f) return;
        float d = Math.Clamp(distance, minimum, reach);
        float x = (d * d + a * a - b * b) / (2 * d);
        var bend = axis * x + Vector3.Normalize(side) * MathF.Sqrt(Math.Max(0, a * a - x * x));
        world[hip] = Align(world[hip], origin, bend);
        world[knee] = Align(world[knee], origin + bend, axis * d - bend);
        world[foot] = (goal with { Position = origin + axis * d }).Matrix();
        Store(hip);
        Store(knee);
        Store(foot);

        void Store(int bone)
        {
            int parent = mdl.theBones[bone].parentBoneIndex;
            locals[bone] = Relative(world[bone], parent < 0 ? Matrix4x4.Identity : world[parent]);
        }
    }

    private static Matrix4x4 Align(Matrix4x4 basis, Vector3 position, Vector3 segment)
    {
        var x = Vector3.Normalize(segment);
        var y = Vector3.Cross(new(basis.M31, basis.M32, basis.M33), x);
        if (y.LengthSquared() < 1e-12f)
            y = Vector3.Cross(MathF.Abs(x.Z) < .9f ? Vector3.UnitZ : Vector3.UnitY, x);
        y = Vector3.Normalize(y);
        var z = Vector3.Cross(x, y);
        return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0,
            position.X, position.Y, position.Z, 1);
    }
}
