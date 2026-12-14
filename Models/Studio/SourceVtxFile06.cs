#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxFile06
{
	private BinaryReader theInputFileReader;

	private SourceVtxFileData06 theVtxFileData;

	public SourceVtxFile06(BinaryReader vtxFileReader, SourceVtxFileData06 vtxFileData)
	{
		theInputFileReader = vtxFileReader;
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
		if (theVtxFileData.bodyPartCount <= 0 || theVtxFileData.bodyPartOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theVtxFileData.bodyPartOffset, SeekOrigin.Begin);
			theVtxFileData.theVtxBodyParts = new List<SourceVtxBodyPart06>();
			int num = theVtxFileData.bodyPartCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long bodyPartInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxBodyPart06 aBodyPart = new SourceVtxBodyPart06();
				aBodyPart.modelCount = theInputFileReader.ReadInt32();
				aBodyPart.modelOffset = theInputFileReader.ReadInt32();
				theVtxFileData.theVtxBodyParts.Add(aBodyPart);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxModels(bodyPartInputFileStreamPosition, aBodyPart);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadSourceVtxMaterialReplacementLists()
	{
		if (theVtxFileData.materialReplacementListOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theVtxFileData.materialReplacementListOffset, SeekOrigin.Begin);
			theVtxFileData.theVtxMaterialReplacementLists = new List<SourceVtxMaterialReplacementList06>();
			int num = theVtxFileData.lodCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long materialReplacementListInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxMaterialReplacementList06 aMaterialReplacementList = new SourceVtxMaterialReplacementList06();
				aMaterialReplacementList.replacementCount = theInputFileReader.ReadInt32();
				aMaterialReplacementList.replacementOffset = theInputFileReader.ReadInt32();
				theVtxFileData.theVtxMaterialReplacementLists.Add(aMaterialReplacementList);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxMaterialReplacements(materialReplacementListInputFileStreamPosition, aMaterialReplacementList);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxModels(long bodyPartInputFileStreamPosition, SourceVtxBodyPart06 aBodyPart)
	{
		if (aBodyPart.modelCount <= 0 || aBodyPart.modelOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(bodyPartInputFileStreamPosition + aBodyPart.modelOffset, SeekOrigin.Begin);
			aBodyPart.theVtxModels = new List<SourceVtxModel06>();
			int num = aBodyPart.modelCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long modelInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxModel06 aModel = new SourceVtxModel06();
				aModel.lodCount = theInputFileReader.ReadInt32();
				aModel.lodOffset = theInputFileReader.ReadInt32();
				aBodyPart.theVtxModels.Add(aModel);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxModelLods(modelInputFileStreamPosition, aModel);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxModelLods(long modelInputFileStreamPosition, SourceVtxModel06 aModel)
	{
		if (aModel.lodCount <= 0 || aModel.lodOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.lodOffset, SeekOrigin.Begin);
			aModel.theVtxModelLods = new List<SourceVtxModelLod06>();
			int num = aModel.lodCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long modelLodInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxModelLod06 aModelLod = new SourceVtxModelLod06();
				aModelLod.meshCount = theInputFileReader.ReadInt32();
				aModelLod.meshOffset = theInputFileReader.ReadInt32();
				aModelLod.switchPoint = theInputFileReader.ReadSingle();
				aModelLod.theVtxModelLodUsesFacial = false;
				aModel.theVtxModelLods.Add(aModelLod);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxMeshes(modelLodInputFileStreamPosition, aModelLod);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxMeshes(long modelLodInputFileStreamPosition, SourceVtxModelLod06 aModelLod)
	{
		if (aModelLod.meshCount <= 0 || aModelLod.meshOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelLodInputFileStreamPosition + aModelLod.meshOffset, SeekOrigin.Begin);
			aModelLod.theVtxMeshes = new List<SourceVtxMesh06>();
			int num = aModelLod.meshCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long meshInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxMesh06 aMesh = new SourceVtxMesh06();
				aMesh.stripGroupCount = theInputFileReader.ReadInt32();
				aMesh.stripGroupOffset = theInputFileReader.ReadInt32();
				aMesh.flags = theInputFileReader.ReadByte();
				aModelLod.theVtxMeshes.Add(aMesh);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxStripGroups(meshInputFileStreamPosition, aModelLod, aMesh);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxStripGroups(long meshInputFileStreamPosition, SourceVtxModelLod06 aModelLod, SourceVtxMesh06 aMesh)
	{
		if (aMesh.stripGroupCount <= 0 || aMesh.stripGroupOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(meshInputFileStreamPosition + aMesh.stripGroupOffset, SeekOrigin.Begin);
			aMesh.theVtxStripGroups = new List<SourceVtxStripGroup06>();
			int num = aMesh.stripGroupCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long stripGroupInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxStripGroup06 aStripGroup = new SourceVtxStripGroup06();
				aStripGroup.vertexCount = theInputFileReader.ReadInt32();
				aStripGroup.vertexOffset = theInputFileReader.ReadInt32();
				aStripGroup.indexCount = theInputFileReader.ReadInt32();
				aStripGroup.indexOffset = theInputFileReader.ReadInt32();
				aStripGroup.stripCount = theInputFileReader.ReadInt32();
				aStripGroup.stripOffset = theInputFileReader.ReadInt32();
				aStripGroup.flags = theInputFileReader.ReadByte();
				aMesh.theVtxStripGroups.Add(aStripGroup);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxVertexes(stripGroupInputFileStreamPosition, aStripGroup);
				ReadSourceVtxIndexes(stripGroupInputFileStreamPosition, aStripGroup);
				ReadSourceVtxStrips(stripGroupInputFileStreamPosition, aStripGroup);
				if ((aStripGroup.flags & 1) > 0)
				{
					aModelLod.theVtxModelLodUsesFacial = true;
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxVertexes(long stripGroupInputFileStreamPosition, SourceVtxStripGroup06 aStripGroup)
	{
		if (aStripGroup.vertexCount <= 0 || aStripGroup.vertexOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(stripGroupInputFileStreamPosition + aStripGroup.vertexOffset, SeekOrigin.Begin);
			aStripGroup.theVtxVertexes = new List<SourceVtxVertex06>();
			int num = aStripGroup.vertexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceVtxVertex06 aVertex = new SourceVtxVertex06();
				int num2 = aVertex.boneWeightIndex.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aVertex.boneWeightIndex[x] = theInputFileReader.ReadByte();
				}
				int num3 = aVertex.boneIndex.Length - 1;
				for (int i = 0; i <= num3; i++)
				{
					aVertex.boneIndex[i] = theInputFileReader.ReadInt16();
				}
				aVertex.originalMeshVertexIndex = theInputFileReader.ReadInt16();
				aVertex.boneCount = theInputFileReader.ReadByte();
				aStripGroup.theVtxVertexes.Add(aVertex);
			}
		}
	}

	private void ReadSourceVtxIndexes(long stripGroupInputFileStreamPosition, SourceVtxStripGroup06 aStripGroup)
	{
		if (aStripGroup.indexCount <= 0 || aStripGroup.indexOffset == 0)
		{
			return;
		}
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

	private void ReadSourceVtxStrips(long stripGroupInputFileStreamPosition, SourceVtxStripGroup06 aStripGroup)
	{
		if (aStripGroup.stripCount <= 0 || aStripGroup.stripOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(stripGroupInputFileStreamPosition + aStripGroup.stripOffset, SeekOrigin.Begin);
			aStripGroup.theVtxStrips = new List<SourceVtxStrip06>();
			int num = aStripGroup.stripCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long stripInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxStrip06 aStrip = new SourceVtxStrip06();
				aStrip.indexCount = theInputFileReader.ReadInt32();
				aStrip.indexMeshIndex = theInputFileReader.ReadInt32();
				aStrip.vertexCount = theInputFileReader.ReadInt32();
				aStrip.vertexMeshIndex = theInputFileReader.ReadInt32();
				aStrip.boneCount = theInputFileReader.ReadInt16();
				aStrip.flags = theInputFileReader.ReadByte();
				aStrip.boneStateChangeCount = theInputFileReader.ReadInt32();
				aStrip.boneStateChangeOffset = theInputFileReader.ReadInt32();
				aStripGroup.theVtxStrips.Add(aStrip);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxBoneStateChanges(stripInputFileStreamPosition, aStrip);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxBoneStateChanges(long stripInputFileStreamPosition, SourceVtxStrip06 aStrip)
	{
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
			aStrip.theVtxBoneStateChanges = new List<SourceVtxBoneStateChange06>();
			int num = boneStateChangeCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceVtxBoneStateChange06 aBoneStateChange = new SourceVtxBoneStateChange06();
				aBoneStateChange.hardwareId = theInputFileReader.ReadInt32();
				aBoneStateChange.newBoneId = theInputFileReader.ReadInt32();
				aStrip.theVtxBoneStateChanges.Add(aBoneStateChange);
			}
		}
	}

	private void ReadSourceVtxMaterialReplacements(long materialReplacementListInputFileStreamPosition, SourceVtxMaterialReplacementList06 aMaterialReplacementList)
	{
		if (aMaterialReplacementList.replacementCount <= 0 || aMaterialReplacementList.replacementOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(materialReplacementListInputFileStreamPosition + aMaterialReplacementList.replacementOffset, SeekOrigin.Begin);
			aMaterialReplacementList.theVtxMaterialReplacements = new List<SourceVtxMaterialReplacement06>();
			int num = aMaterialReplacementList.replacementCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long materialReplacementInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxMaterialReplacement06 aMaterialReplacement = new SourceVtxMaterialReplacement06();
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
