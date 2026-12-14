#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxFile07
{
	private BinaryReader theInputFileReader;

	private long theVtxFileOffsetStart;

	private SourceVtxFileData07 theVtxFileData;

	private readonly List<(long Offset, SourceVtxModelLod07 Lod, SourceVtxMesh07 Mesh)> groupTables = [];

	private bool theStripGroupAndStripUseExtraFields;

	public SourceVtxFile07(BinaryReader vtxFileReader, SourceVtxFileData07 vtxFileData, long vtxFileOffsetStart = 0L)
	{
		theInputFileReader = vtxFileReader;
		theVtxFileOffsetStart = vtxFileOffsetStart;
		theVtxFileData = vtxFileData;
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
		theInputFileReader.BaseStream.Position = checked(theVtxFileOffsetStart + theVtxFileData.bodyPartOffset);
		ReadSourceVtxBodyParts_Internal();
		if (groupTables.Count == 0) return;

		// Version 7 has no explicit layout flag. The group table ends at the
		// next mesh's group table or the first vertex, index or strip payload.
		// Resolve the stride before interpreting a second group's offsets.
		groupTables.Sort((left, right) => left.Offset.CompareTo(right.Offset));
		var first = groupTables[0];
		long end = groupTables.Count > 1 ? groupTables[1].Offset : theInputFileReader.BaseStream.Length;
		theInputFileReader.BaseStream.Position = first.Offset;
		for (int i = 0; i < 3; i++)
		{
			int count = theInputFileReader.ReadInt32();
			int offset = theInputFileReader.ReadInt32();
			if (count > 0) end = Math.Min(end, first.Offset + offset);
		}
		long bytes = end - first.Offset;
		if (bytes < 25L * first.Mesh.stripGroupCount)
			throw new InvalidDataException("VTX strip group table overlaps its data.");
		theStripGroupAndStripUseExtraFields = bytes >= 33L * first.Mesh.stripGroupCount;
		foreach (var table in groupTables)
			ReadSourceVtxStripGroups(table.Offset, table.Lod, table.Mesh);
	}

	public void ReadSourceVtxMaterialReplacementLists()
	{
		if (theVtxFileData.materialReplacementListOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theVtxFileOffsetStart + theVtxFileData.materialReplacementListOffset, SeekOrigin.Begin);
			theVtxFileData.theVtxMaterialReplacementLists = new List<SourceVtxMaterialReplacementList07>();
			int num = theVtxFileData.lodCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long materialReplacementListInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxMaterialReplacementList07 aMaterialReplacementList = new SourceVtxMaterialReplacementList07();
				aMaterialReplacementList.replacementCount = theInputFileReader.ReadInt32();
				aMaterialReplacementList.replacementOffset = theInputFileReader.ReadInt32();
				theVtxFileData.theVtxMaterialReplacementLists.Add(aMaterialReplacementList);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxMaterialReplacements(materialReplacementListInputFileStreamPosition, aMaterialReplacementList);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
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

	private void ReadSourceVtxStripGroups(long groupOffset, SourceVtxModelLod07 aModelLod, SourceVtxMesh07 aMesh)
	{
		checked
		{
			theInputFileReader.BaseStream.Position = groupOffset;
			aMesh.theVtxStripGroups = new List<SourceVtxStripGroup07>();
			int num = aMesh.stripGroupCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long stripGroupInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxStripGroup07 aStripGroup = new SourceVtxStripGroup07();
				aStripGroup.vertexCount = theInputFileReader.ReadInt32();
				aStripGroup.vertexOffset = theInputFileReader.ReadInt32();
				aStripGroup.indexCount = theInputFileReader.ReadInt32();
				aStripGroup.indexOffset = theInputFileReader.ReadInt32();
				aStripGroup.stripCount = theInputFileReader.ReadInt32();
				aStripGroup.stripOffset = theInputFileReader.ReadInt32();
				aStripGroup.flags = theInputFileReader.ReadByte();
				if (theStripGroupAndStripUseExtraFields)
				{
					aStripGroup.topologyIndexCount = theInputFileReader.ReadInt32();
					aStripGroup.topologyIndexOffset = theInputFileReader.ReadInt32();
				}
				aMesh.theVtxStripGroups.Add(aStripGroup);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aStripGroup.vertexCount > 0 && aStripGroup.vertexOffset != 0)
				{
					ReadSourceVtxVertexes(stripGroupInputFileStreamPosition, aStripGroup);
				}
				if (aStripGroup.indexCount > 0 && aStripGroup.indexOffset != 0)
				{
					ReadSourceVtxIndexes(stripGroupInputFileStreamPosition, aStripGroup);
				}
				if (aStripGroup.stripCount > 0 && aStripGroup.stripOffset != 0)
				{
					ReadSourceVtxStrips(stripGroupInputFileStreamPosition, aStripGroup);
				}
				if (theStripGroupAndStripUseExtraFields && aStripGroup.topologyIndexCount > 0 && aStripGroup.topologyIndexOffset != 0)
				{
					ReadSourceVtxTopologyIndexes(stripGroupInputFileStreamPosition, aStripGroup);
				}
				if ((aStripGroup.flags & 1) > 0 || (aStripGroup.flags & 4) > 0)
				{
					aModelLod.theVtxModelLodUsesFacial = true;
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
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

	private void ReadSourceVtxStrips(long stripGroupInputFileStreamPosition, SourceVtxStripGroup07 aStripGroup)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(stripGroupInputFileStreamPosition + aStripGroup.stripOffset, SeekOrigin.Begin);
			aStripGroup.theVtxStrips = new List<SourceVtxStrip07>();
			int num = aStripGroup.stripCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long stripInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxStrip07 aStrip = new SourceVtxStrip07();
				aStrip.indexCount = theInputFileReader.ReadInt32();
				aStrip.indexMeshIndex = theInputFileReader.ReadInt32();
				aStrip.vertexCount = theInputFileReader.ReadInt32();
				aStrip.vertexMeshIndex = theInputFileReader.ReadInt32();
				aStrip.boneCount = theInputFileReader.ReadInt16();
				aStrip.flags = theInputFileReader.ReadByte();
				aStrip.boneStateChangeCount = theInputFileReader.ReadInt32();
				aStrip.boneStateChangeOffset = theInputFileReader.ReadInt32();
				if (theStripGroupAndStripUseExtraFields)
				{
					aStrip.unknownBytes01 = theInputFileReader.ReadInt32();
					aStrip.unknownBytes02 = theInputFileReader.ReadInt32();
				}
				aStripGroup.theVtxStrips.Add(aStrip);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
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
		if ((aStrip.flags & 1) == 0 || (aStrip.flags & 4) > 0)
		{
			return;
		}
		int boneStateChangeCount = aStrip.boneStateChangeCount;
		if (aStrip.boneCount == 0 && aStrip.boneStateChangeOffset != 0)
		{
			boneStateChangeCount = 1;
		}
		if (boneStateChangeCount <= 0 || aStrip.boneStateChangeOffset == 0)
		{
			return;
		}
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

	private void ReadSourceVtxMaterialReplacements(long materialReplacementListInputFileStreamPosition, SourceVtxMaterialReplacementList07 aMaterialReplacementList)
	{
		if (aMaterialReplacementList.replacementCount <= 0 || aMaterialReplacementList.replacementOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(materialReplacementListInputFileStreamPosition + aMaterialReplacementList.replacementOffset, SeekOrigin.Begin);
			aMaterialReplacementList.theVtxMaterialReplacements = new List<SourceVtxMaterialReplacement07>();
			int num = aMaterialReplacementList.replacementCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long materialReplacementInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxMaterialReplacement07 aMaterialReplacement = new SourceVtxMaterialReplacement07();
				aMaterialReplacement.materialIndex = theInputFileReader.ReadInt16();
				aMaterialReplacement.nameOffset = theInputFileReader.ReadInt32();
				aMaterialReplacementList.theVtxMaterialReplacements.Add(aMaterialReplacement);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aMaterialReplacement.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(materialReplacementInputFileStreamPosition + aMaterialReplacement.nameOffset, SeekOrigin.Begin);
					aMaterialReplacement.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else if (aMaterialReplacement.theName == null)
				{
					aMaterialReplacement.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}
}
