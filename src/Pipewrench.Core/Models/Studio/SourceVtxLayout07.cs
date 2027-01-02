namespace Pipewrench.Assets.Studio;

// Packed v7 records have either a 25/27-byte group/strip pair or a 33/35-byte
// pair. All offsets are relative to the record that declares the table.
internal sealed class SourceVtxLayout07
{
    internal readonly record struct Entry(long Offset, SourceVtxModelLod07 Lod, SourceVtxMesh07 Mesh,
        SourceVtxStripGroup07 Group, int StripSize);

    // Fixed tables are collected while reading the hierarchy and materials. Each
    // candidate gets its own copy so a rejected stride cannot claim any bytes.
    internal sealed class Tables
    {
        private readonly List<(long Start, long End)> ranges;
        private readonly long first;
        private readonly long end;
        private long remaining;

        internal Tables(long start, long length)
        {
            first = checked(start + 36);
            end = length;
            remaining = end - first;
            ranges = [];
        }

        internal Tables(Tables source)
        {
            first = source.first;
            end = source.end;
            remaining = source.remaining;
            ranges = [.. source.ranges];
        }

        internal void Add(long start, int count, int stride)
        {
            if (count != 0 && !TryAdd(start, count, stride))
                throw new InvalidDataException("Invalid VTX table offset or count.");
        }

        internal bool TryAdd(long start, int count, int stride)
        {
            long length = (long)count * stride;
            if (!Fits(start, length)) return false;
            remaining -= length;
            ranges.Add((start, start + length));
            return true;
        }

        private bool Fits(long start, long length) =>
            length > 0 && start >= first && length <= remaining && start <= end - length;

        // Called on the sorted, disjoint ranges from TryGroups, before any
        // full-width strip or bone state regions have been added.
        internal bool CanPlace(long start, long length)
        {
            if (!Fits(start, length)) return false;
            int index = ranges.BinarySearch((start, start + length));
            if (index >= 0) return false;
            index = ~index;
            return (index == 0 || ranges[index - 1].End <= start) &&
                (index == ranges.Count || ranges[index].Start >= start + length);
        }

        internal bool Disjoint()
        {
            ranges.Sort();
            for (int i = 1; i < ranges.Count; i++)
                if (ranges[i - 1].End > ranges[i].Start) return false;
            return true;
        }
    }

    private readonly List<Entry> groups = [];
    private readonly Tables occupied;
    private readonly bool extended;

    private SourceVtxLayout07(Tables fixedTables, bool extended)
    {
        occupied = new(fixedTables);
        this.extended = extended;
    }

    internal static IReadOnlyList<Entry> Read(BinaryReader reader, Tables fixedTables,
        List<(long Offset, SourceVtxModelLod07 Lod, SourceVtxMesh07 Mesh)> tables)
    {
        if (!fixedTables.Disjoint()) throw new InvalidDataException("Overlapping VTX hierarchy or material tables.");
        var extended = new SourceVtxLayout07(fixedTables, extended: true);
        if (extended.TryGroups(reader, tables))
        {
            // Unlike arbitrary nonzero padding, a physically located topology
            // table identifies this layout even if the final strip is truncated.
            bool topology = extended.groups.Any(e => e.Group.topologyIndexOffset > 0 &&
                extended.occupied.CanPlace(e.Offset + e.Group.topologyIndexOffset, 2L * e.Group.topologyIndexCount));
            if (extended.TryStrips(reader))
            {
                // A failed payload validation must not trigger a compact retry.
                extended.ValidateTopology();
                return extended.groups;
            }
            if (topology) throw new InvalidDataException("Invalid or truncated extended VTX strip table.");
        }

        var compact = new SourceVtxLayout07(fixedTables, extended: false);
        if (!compact.TryGroups(reader, tables) || !compact.TryStrips(reader))
            throw new InvalidDataException("Invalid or overlapping VTX group, strip or bone state tables.");
        return compact.groups;
    }

    private bool TryGroups(BinaryReader reader,
        List<(long Offset, SourceVtxModelLod07 Lod, SourceVtxMesh07 Mesh)> tables)
    {
        int groupSize = extended ? 33 : 25;
        foreach (var (offset, lod, mesh) in tables)
        {
            if (!occupied.TryAdd(offset, mesh.stripGroupCount, groupSize)) return false;
            reader.BaseStream.Position = offset;
            for (int i = 0; i < mesh.stripGroupCount; i++)
            {
                long origin = reader.BaseStream.Position;
                var group = new SourceVtxStripGroup07
                {
                    vertexCount = reader.ReadInt32(), vertexOffset = reader.ReadInt32(),
                    indexCount = reader.ReadInt32(), indexOffset = reader.ReadInt32(),
                    stripCount = reader.ReadInt32(), stripOffset = reader.ReadInt32(),
                    flags = reader.ReadByte()
                };
                if (extended)
                {
                    group.topologyIndexCount = reader.ReadInt32();
                    group.topologyIndexOffset = reader.ReadInt32();
                }
                // Both formats need at least 27 bytes per strip. Reserve this
                // minimum before trusting bytes 25..32 as the topology fields.
                if (group.vertexOffset <= 0 || group.indexOffset <= 0 || group.stripOffset <= 0 ||
                    !occupied.TryAdd(origin + group.vertexOffset, group.vertexCount, 9) ||
                    !occupied.TryAdd(origin + group.indexOffset, group.indexCount, 2) ||
                    !occupied.TryAdd(origin + group.stripOffset, group.stripCount, 27)) return false;
                groups.Add(new(origin, lod, mesh, group, extended ? 35 : 27));
            }
        }
        return occupied.Disjoint();
    }

    private bool TryStrips(BinaryReader reader)
    {
        foreach (var entry in groups)
        {
            var group = entry.Group;
            long start = entry.Offset + group.stripOffset;
            // Complete the contiguous strip interval, then use the candidate's
            // actual stride for each record and its relative bone-state pointer.
            if (extended && !occupied.TryAdd(start + 27L * group.stripCount, group.stripCount, 8)) return false;
            reader.BaseStream.Position = start;
            group.theVtxStrips = [];
            for (int i = 0; i < group.stripCount; i++)
            {
                long origin = reader.BaseStream.Position;
                var strip = new SourceVtxStrip07
                {
                    indexCount = reader.ReadInt32(), indexMeshIndex = reader.ReadInt32(),
                    vertexCount = reader.ReadInt32(), vertexMeshIndex = reader.ReadInt32(),
                    boneCount = reader.ReadInt16(), flags = reader.ReadByte(),
                    boneStateChangeCount = reader.ReadInt32(), boneStateChangeOffset = reader.ReadInt32()
                };
                if (extended)
                {
                    strip.unknownBytes01 = reader.ReadInt32();
                    strip.unknownBytes02 = reader.ReadInt32();
                }
                if (strip.boneStateChangeCount != 0 && (strip.boneStateChangeOffset <= 0 ||
                    !occupied.TryAdd(origin + strip.boneStateChangeOffset, strip.boneStateChangeCount, 8))) return false;
                // Only subsequent strip positions depend on the chosen stride.
                if (extended && i > 0 && !VtxIntegrity.ValidStripRange(strip.indexMeshIndex, strip.indexCount,
                    strip.vertexMeshIndex, strip.vertexCount, strip.flags, group.indexCount, group.vertexCount)) return false;
                group.theVtxStrips.Add(strip);
            }
        }
        return occupied.Disjoint();
    }

    private void ValidateTopology()
    {
        foreach (var entry in groups)
        {
            var group = entry.Group;
            if (group.topologyIndexCount != 0 && (group.topologyIndexOffset <= 0 ||
                !occupied.TryAdd(entry.Offset + group.topologyIndexOffset, group.topologyIndexCount, 2)))
                throw new InvalidDataException("Invalid VTX topology table.");
            foreach (var strip in group.theVtxStrips)
            {
                int count = strip.unknownBytes01, offset = strip.unknownBytes02;
                if (count < 0 || count > 0 && (offset < 0 || offset > group.topologyIndexCount - count))
                    throw new InvalidDataException("Invalid VTX strip topology range.");
            }
        }
        if (!occupied.Disjoint()) throw new InvalidDataException("Overlapping VTX topology table.");
    }
}
