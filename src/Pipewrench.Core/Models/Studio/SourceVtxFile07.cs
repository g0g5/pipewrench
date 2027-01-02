#nullable disable
using System;
using System.Collections.Generic;
using System.IO;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxFile07
{
	private BinaryReader theInputFileReader;

	private long theVtxFileOffsetStart;

	private SourceVtxFileData07 theVtxFileData;

	private readonly List<(long Offset, SourceVtxModelLod07 Lod, SourceVtxMesh07 Mesh)> groupTables = [];
	private readonly SourceVtxLayout07.Tables fixedTables;

	public SourceVtxFile07(BinaryReader vtxFileReader, SourceVtxFileData07 vtxFileData, long vtxFileOffsetStart = 0L)
	{
		theInputFileReader = vtxFileReader;
		theVtxFileOffsetStart = vtxFileOffsetStart;
		theVtxFileData = vtxFileData;
		fixedTables = new SourceVtxLayout07.Tables(vtxFileOffsetStart, vtxFileReader.BaseStream.Length);
	}

	public void ReadSourceVtxHeader()
	{
		theVtxFileData.version = theInputFileReader.ReadInt32();
		theVtxFileData.vertexCacheSize = theInputFileReader.ReadInt32();
		theVtxFileData.maxBonesPerStrip = theInputFileReader.ReadUInt16();
		theVtxFileData.maxBonesPerTri = theInputFileReader.ReadUInt16();
		theVtxFileData.maxBonesPerVertex = theInputFileReader.ReadInt32();
		theVtxFileData.checksum = theInputFileReader.ReadInt32();
		theVtxFileData.lodCount = theInputFileReader.ReadInt32();
		theVtxFileData.materialReplacementListOffset = theInputFileReader.ReadInt32();
		theVtxFileData.bodyPartCount = theInputFileReader.ReadInt32();
		theVtxFileData.bodyPartOffset = theInputFileReader.ReadInt32();
	}

	public void ReadSourceVtxBodyParts()
	{
		if (theVtxFileData.bodyPartCount <= 0)
		{
			return;
		}
		long parts = checked(theVtxFileOffsetStart + theVtxFileData.bodyPartOffset);
		fixedTables.Add(parts, theVtxFileData.bodyPartCount, 8);
		theInputFileReader.BaseStream.Position = parts;
		ReadSourceVtxBodyParts_Internal();
		ReadSourceVtxMaterialReplacementLists();

		// VTX 7 has no layout tag. Resolve all header strides before publishing
		// groups or following their payload pointers.
		var layout = SourceVtxLayout07.Read(theInputFileReader, fixedTables, groupTables);
		foreach (var entry in layout)
		{
			var group = entry.Group;
			entry.Mesh.theVtxStripGroups ??= [];
			entry.Mesh.theVtxStripGroups.Add(group);
			if ((group.flags & (SourceVtxStripGroup07.SourceStripGroupFlexed | SourceVtxStripGroup07.SourceStripGroupDeltaFixed)) != 0)
				entry.Lod.theVtxModelLodUsesFacial = true;
			ReadSourceVtxVertexes(entry.Offset, group);
			ReadSourceVtxIndexes(entry.Offset, group);
			if (group.topologyIndexCount > 0) ReadSourceVtxTopologyIndexes(entry.Offset, group);
			long stripStart = entry.Offset + group.stripOffset;
			foreach (var strip in group.theVtxStrips)
			{
				ReadSourceVtxBoneStateChanges(stripStart, strip);
				stripStart += entry.StripSize;
			}
		}
	}

	public void ReadSourceVtxMaterialReplacementLists()
	{
		if (theVtxFileData.materialReplacementListOffset == 0 || theVtxFileData.theVtxMaterialReplacementLists != null)
			return;

		// The pointers here can be negative: real files share names and store
		// the strings and replacement records before their LOD list headers.
		var stream = theInputFileReader.BaseStream;
		long lists = theVtxFileOffsetStart + theVtxFileData.materialReplacementListOffset;
		fixedTables.Add(lists, theVtxFileData.lodCount, 8);
		var names = new Dictionary<long, string>();
		var result = new List<SourceVtxMaterialReplacementList07>();
		for (int i = 0; i < theVtxFileData.lodCount; i++)
		{
			long origin = lists + i * 8L;
			stream.Position = origin;
			var list = new SourceVtxMaterialReplacementList07
			{
				replacementCount = theInputFileReader.ReadInt32(),
				replacementOffset = theInputFileReader.ReadInt32()
			};
			result.Add(list);
			if (list.replacementCount == 0) continue;

			long records = origin + list.replacementOffset;
			fixedTables.Add(records, list.replacementCount, 6);
			list.theVtxMaterialReplacements = [];
			for (int j = 0; j < list.replacementCount; j++)
			{
				long record = records + j * 6L;
				stream.Position = record;
				var item = new SourceVtxMaterialReplacement07
				{
					materialIndex = theInputFileReader.ReadInt16(),
					nameOffset = theInputFileReader.ReadInt32(),
					theName = ""
				};
				if (item.nameOffset != 0)
				{
					long address = record + item.nameOffset;
					if (!names.TryGetValue(address, out var name))
					{
						stream.Position = address;
						name = FileManager.ReadNullTerminatedString(theInputFileReader);
						fixedTables.Add(address, checked((int)(stream.Position - address)), 1);
						names.Add(address, name);
					}
					item.theName = name;
				}
				list.theVtxMaterialReplacements.Add(item);
			}
		}
		theVtxFileData.theVtxMaterialReplacementLists = result;
	}

	private void ReadSourceVtxBodyParts_Internal()
	{
		checked
		{
			theVtxFileData.theVtxBodyParts = new List<SourceVtxBodyPart07>();
			int num = theVtxFileData.bodyPartCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long bodyPartInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxBodyPart07 aBodyPart = new SourceVtxBodyPart07();
				aBodyPart.modelCount = theInputFileReader.ReadInt32();
				aBodyPart.modelOffset = theInputFileReader.ReadInt32();
				fixedTables.Add(bodyPartInputFileStreamPosition + aBodyPart.modelOffset, aBodyPart.modelCount, 8);
				theVtxFileData.theVtxBodyParts.Add(aBodyPart);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxModels(bodyPartInputFileStreamPosition, aBodyPart);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxModels(long bodyPartInputFileStreamPosition, SourceVtxBodyPart07 aBodyPart)
	{
		if (aBodyPart.modelCount <= 0 || aBodyPart.modelOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(bodyPartInputFileStreamPosition + aBodyPart.modelOffset, SeekOrigin.Begin);
			aBodyPart.theVtxModels = new List<SourceVtxModel07>();
			int num = aBodyPart.modelCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long modelInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxModel07 aModel = new SourceVtxModel07();
				aModel.lodCount = theInputFileReader.ReadInt32();
				aModel.lodOffset = theInputFileReader.ReadInt32();
				fixedTables.Add(modelInputFileStreamPosition + aModel.lodOffset, aModel.lodCount, 12);
				aBodyPart.theVtxModels.Add(aModel);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aModel.lodCount > 0 && aModel.lodOffset != 0)
				{
					ReadSourceVtxModelLods(modelInputFileStreamPosition, aModel);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxModelLods(long modelInputFileStreamPosition, SourceVtxModel07 aModel)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.lodOffset, SeekOrigin.Begin);
			aModel.theVtxModelLods = new List<SourceVtxModelLod07>();
			int num = aModel.lodCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long modelLodInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxModelLod07 aModelLod = new SourceVtxModelLod07();
				aModelLod.meshCount = theInputFileReader.ReadInt32();
				aModelLod.meshOffset = theInputFileReader.ReadInt32();
				fixedTables.Add(modelLodInputFileStreamPosition + aModelLod.meshOffset, aModelLod.meshCount, 9);
				aModelLod.switchPoint = theInputFileReader.ReadSingle();
				aModelLod.theVtxModelLodUsesFacial = false;
				aModel.theVtxModelLods.Add(aModelLod);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aModelLod.meshCount > 0 && aModelLod.meshOffset != 0)
				{
					ReadSourceVtxMeshes(modelLodInputFileStreamPosition, aModelLod);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxMeshes(long modelLodInputFileStreamPosition, SourceVtxModelLod07 aModelLod)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(modelLodInputFileStreamPosition + aModelLod.meshOffset, SeekOrigin.Begin);
			aModelLod.theVtxMeshes = new List<SourceVtxMesh07>();
			int num = aModelLod.meshCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long meshInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxMesh07 aMesh = new SourceVtxMesh07();
				aMesh.stripGroupCount = theInputFileReader.ReadInt32();
				aMesh.stripGroupOffset = theInputFileReader.ReadInt32();
				aMesh.flags = theInputFileReader.ReadByte();
				aModelLod.theVtxMeshes.Add(aMesh);
				if (aMesh.stripGroupCount > 0 && aMesh.stripGroupOffset != 0)
				{
					groupTables.Add((meshInputFileStreamPosition + aMesh.stripGroupOffset, aModelLod, aMesh));
				}
			}
		}
	}

	private void ReadSourceVtxVertexes(long stripGroupInputFileStreamPosition, SourceVtxStripGroup07 aStripGroup)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(stripGroupInputFileStreamPosition + aStripGroup.vertexOffset, SeekOrigin.Begin);
			aStripGroup.theVtxVertexes = new List<SourceVtxVertex07>();
			int num = aStripGroup.vertexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceVtxVertex07 aVertex = new SourceVtxVertex07();
				int num2 = SourceConstants.MAX_NUM_BONES_PER_VERT - 1;
				for (int i = 0; i <= num2; i++)
				{
					aVertex.boneWeightIndex[i] = theInputFileReader.ReadByte();
				}
				aVertex.boneCount = theInputFileReader.ReadByte();
				aVertex.originalMeshVertexIndex = theInputFileReader.ReadUInt16();
				int num3 = SourceConstants.MAX_NUM_BONES_PER_VERT - 1;
				for (int k = 0; k <= num3; k++)
				{
					aVertex.boneId[k] = theInputFileReader.ReadByte();
				}
				aStripGroup.theVtxVertexes.Add(aVertex);
			}
		}
	}

	private void ReadSourceVtxIndexes(long stripGroupInputFileStreamPosition, SourceVtxStripGroup07 aStripGroup)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(stripGroupInputFileStreamPosition + aStripGroup.indexOffset, SeekOrigin.Begin);
			aStripGroup.theVtxIndexes = new List<ushort>();
			int num = aStripGroup.indexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				aStripGroup.theVtxIndexes.Add(theInputFileReader.ReadUInt16());
			}
		}
	}

	private void ReadSourceVtxTopologyIndexes(long stripGroupInputFileStreamPosition, SourceVtxStripGroup07 aStripGroup)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(stripGroupInputFileStreamPosition + aStripGroup.topologyIndexOffset, SeekOrigin.Begin);
			aStripGroup.theVtxTopologyIndexes = new List<ushort>();
			int num = aStripGroup.topologyIndexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				ushort topologyIndex = theInputFileReader.ReadUInt16();
				aStripGroup.theVtxTopologyIndexes.Add(topologyIndex);
			}
		}
	}

	private void ReadSourceVtxBoneStateChanges(long stripInputFileStreamPosition, SourceVtxStrip07 aStrip)
	{
		int boneStateChangeCount = aStrip.boneStateChangeCount;
		if (boneStateChangeCount == 0) return;
		checked
		{
			theInputFileReader.BaseStream.Seek(stripInputFileStreamPosition + aStrip.boneStateChangeOffset, SeekOrigin.Begin);
			aStrip.theVtxBoneStateChanges = new List<SourceVtxBoneStateChange07>();
			int num = boneStateChangeCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceVtxBoneStateChange07 aBoneStateChange = new SourceVtxBoneStateChange07();
				aBoneStateChange.hardwareId = theInputFileReader.ReadInt32();
				aBoneStateChange.newBoneId = theInputFileReader.ReadInt32();
				aStrip.theVtxBoneStateChanges.Add(aBoneStateChange);
			}
		}
	}
}
