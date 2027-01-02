using System.Numerics;
using static Pipewrench.Assets.Studio.SourceAniFrameAnim49;

namespace Pipewrench.Assets.Studio;

// STUDIO_FRAMEANIM stores one flag byte per bone, followed by two independently
// addressed payloads. Both MDL and ANI supply the exclusive end of the owning block.
internal static class SourceFrameAnimation49
{
    internal static void Read(BinaryReader reader, SourceAniFrameAnim49 section, int bones, int frames, long start, long end)
    {
        long headerBytes = 24L + bones;
        ModelIntegrity.Range(start, headerBytes, 1, end);
        reader.BaseStream.Position = start;
        section.constantsOffset = reader.ReadInt32();
        section.frameOffset = reader.ReadInt32();
        section.frameLength = reader.ReadInt32();
        for (int i = 0; i < section.unused.Length; i++) section.unused[i] = reader.ReadInt32();

        const int packedConstants = STUDIO_FRAME_RAWPOS | STUDIO_FRAME_RAWROT | STUDIO_FRAME_CONST_ROT2;
        const int packedFrame = STUDIO_FRAME_ANIMPOS | STUDIO_FRAME_ANIMROT | STUDIO_FRAME_ANIM_ROT2;
        long constants = 0, perFrame = 0;
        section.theBoneFlags = new(bones);
        for (int i = 0; i < bones; i++)
        {
            byte flags = reader.ReadByte();
            section.theBoneFlags.Add(flags);
            constants += 6 * BitOperations.PopCount((uint)(flags & packedConstants));
            perFrame += 6 * BitOperations.PopCount((uint)(flags & packedFrame));
            if ((flags & STUDIO_FRAME_CONST_POS2) != 0) constants += 12;
            if ((flags & STUDIO_FRAME_FULLANIMPOS) != 0) perFrame += 12;
        }

        if (section.constantsOffset < 0 || section.frameOffset < 0 || section.frameLength < perFrame)
            throw new InvalidDataException("Invalid frame animation offset or stride.");
        long available = end - start;
        long frameBytes = (long)frames * section.frameLength;
        if (constants > 0 && (section.constantsOffset < headerBytes || section.constantsOffset + constants > available))
            throw new InvalidDataException("Invalid frame animation constants table.");
        if (perFrame > 0 && (section.frameOffset < headerBytes || section.frameOffset + frameBytes > available))
            throw new InvalidDataException("Invalid frame animation sample table.");
        if (constants > 0 && perFrame > 0 && frameBytes > 0 &&
            section.frameOffset < section.constantsOffset + constants && section.constantsOffset < section.frameOffset + frameBytes)
            throw new InvalidDataException("Frame animation constants overlap the samples.");

        if (constants > 0)
        {
            reader.BaseStream.Position = start + section.constantsOffset;
            section.theBoneConstantInfos = new(bones);
            foreach (byte flags in section.theBoneFlags)
            {
                var bone = new BoneConstantInfo49();
                if ((flags & STUDIO_FRAME_CONST_ROT2) != 0) bone.theConstantRotation2 = ReadRotation2(reader);
                if ((flags & STUDIO_FRAME_CONST_POS2) != 0) bone.theConstantPosition2 = ReadPosition(reader);
                if ((flags & STUDIO_FRAME_RAWROT) != 0) bone.theConstantRawRot = ReadRotation(reader);
                if ((flags & STUDIO_FRAME_RAWPOS) != 0) bone.theConstantRawPos = ReadHalfPosition(reader);
                section.theBoneConstantInfos.Add(bone);
            }
        }
        if (perFrame == 0) return;

        section.theBoneFrameDataInfos = [];
        for (int i = 0; i < frames; i++)
        {
            // Compilers can pad a record beyond the sum of its bone fields.
            reader.BaseStream.Position = start + section.frameOffset + (long)i * section.frameLength;
            var frame = new List<BoneFrameDataInfo49>(bones);
            foreach (byte flags in section.theBoneFlags)
            {
                var bone = new BoneFrameDataInfo49();
                if ((flags & STUDIO_FRAME_ANIM_ROT2) != 0) bone.theAnimRotationUnknown = ReadRotation2(reader);
                if ((flags & STUDIO_FRAME_ANIMROT) != 0) bone.theAnimRotation = ReadRotation(reader);
                if ((flags & STUDIO_FRAME_ANIMPOS) != 0) bone.theAnimPosition = ReadHalfPosition(reader);
                if ((flags & STUDIO_FRAME_FULLANIMPOS) != 0) bone.theFullAnimPosition = ReadPosition(reader);
                frame.Add(bone);
            }
            section.theBoneFrameDataInfos.Add(frame);
        }
    }

    private static SourceVector ReadPosition(BinaryReader reader)
    {
        var value = new SourceVector(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
        ModelIntegrity.CheckVector(value, "frame position");
        return value;
    }

    private static SourceVector48bits ReadHalfPosition(BinaryReader reader)
    {
        var value = new SourceVector48bits();
        value.theXInput.the16BitValue = Component();
        value.theYInput.the16BitValue = Component();
        value.theZInput.the16BitValue = Component();
        return value;

        ushort Component()
        {
            ushort bits = reader.ReadUInt16();
            if (!Half.IsFinite(BitConverter.UInt16BitsToHalf(bits)))
                throw new InvalidDataException("Non-finite packed frame position.");
            return bits;
        }
    }

    private static SourceQuaternion48bits ReadRotation(BinaryReader reader) => new()
    {
        theXInput = reader.ReadUInt16(), theYInput = reader.ReadUInt16(), theZWInput = reader.ReadUInt16()
    };

    private static SourceQuaternion48bitsViaBytes ReadRotation2(BinaryReader reader)
    {
        var value = new SourceQuaternion48bitsViaBytes();
        reader.BaseStream.ReadExactly(value.theBytes);
        return value;
    }
}
