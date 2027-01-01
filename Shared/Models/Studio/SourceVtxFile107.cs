#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceVtxFile107
{
	private BinaryReader theInputFileReader;

	private SourceVtxFileData107 theVtxFileData;

	public SourceVtxFile107(BinaryReader vtxFileReader, SourceVtxFileData107 vtxFileData)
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
		if (theVtxFileData.bodyPartCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theVtxFileData.bodyPartOffset, SeekOrigin.Begin);
			theVtxFileData.theVtxBodyParts = new List<SourceVtxBodyPart107>();
			int num = theVtxFileData.bodyPartCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long bodyPartInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxBodyPart107 aBodyPart = new SourceVtxBodyPart107();
				aBodyPart.modelCount = theInputFileReader.ReadInt32();
				aBodyPart.modelOffset = theInputFileReader.ReadInt32();
				theVtxFileData.theVtxBodyParts.Add(aBodyPart);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxModels(bodyPartInputFileStreamPosition, aBodyPart);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxModels(long bodyPartInputFileStreamPosition, SourceVtxBodyPart107 aBodyPart)
	{
		if (aBodyPart.modelCount <= 0 || aBodyPart.modelOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(bodyPartInputFileStreamPosition + aBodyPart.modelOffset, SeekOrigin.Begin);
			aBodyPart.theVtxModels = new List<SourceVtxModel107>();
			int num = aBodyPart.modelCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long modelInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxModel107 aModel = new SourceVtxModel107();
				aModel.lodCount = theInputFileReader.ReadInt32();
				aModel.lodOffset = theInputFileReader.ReadInt32();
				aBodyPart.theVtxModels.Add(aModel);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxModelLods(modelInputFileStreamPosition, aModel);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxModelLods(long modelInputFileStreamPosition, SourceVtxModel107 aModel)
	{
		if (aModel.lodCount <= 0 || aModel.lodOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.lodOffset, SeekOrigin.Begin);
			aModel.theVtxModelLods = new List<SourceVtxModelLod107>();
			int num = aModel.lodCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long modelLodInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxModelLod107 aModelLod = new SourceVtxModelLod107();
				aModelLod.meshCount = theInputFileReader.ReadInt32();
				aModelLod.meshOffset = theInputFileReader.ReadInt32();
				aModelLod.switchPoint = theInputFileReader.ReadSingle();
				aModel.theVtxModelLods.Add(aModelLod);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadSourceVtxMeshes(modelLodInputFileStreamPosition, aModelLod);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxMeshes(long modelLodInputFileStreamPosition, SourceVtxModelLod107 aModelLod)
	{
		if (aModelLod.meshCount <= 0 || aModelLod.meshOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelLodInputFileStreamPosition + aModelLod.meshOffset, SeekOrigin.Begin);
			aModelLod.theVtxMeshes = new List<SourceVtxMesh107>();
			int num = aModelLod.meshCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long meshInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxMesh107 aMesh = new SourceVtxMesh107();
				aMesh.stripGroupCount = theInputFileReader.ReadInt16();
				aMesh.flags = theInputFileReader.ReadByte();
				aMesh.unknown = theInputFileReader.ReadByte();
				aMesh.stripGroupOffset = theInputFileReader.ReadInt32();
				aModelLod.theVtxMeshes.Add(aMesh);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aMesh.stripGroupCount > 0 && aMesh.stripGroupOffset != 0)
				{
					ReadSourceVtxStripGroups(meshInputFileStreamPosition, aMesh);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxStripGroups(long meshInputFileStreamPosition, SourceVtxMesh107 aMesh)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(meshInputFileStreamPosition + aMesh.stripGroupOffset, SeekOrigin.Begin);
			aMesh.theVtxStripGroups = new List<SourceVtxStripGroup107>();
			int num = aMesh.stripGroupCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long stripGroupInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxStripGroup107 aStripGroup = new SourceVtxStripGroup107();
				aStripGroup.vertexCount = theInputFileReader.ReadInt16();
				aStripGroup.indexCount = theInputFileReader.ReadInt16();
				aStripGroup.stripCount = theInputFileReader.ReadInt16();
				aStripGroup.flags = theInputFileReader.ReadByte();
				aStripGroup.unknown = theInputFileReader.ReadByte();
				aStripGroup.vertexOffset = theInputFileReader.ReadInt32();
				aStripGroup.indexOffset = theInputFileReader.ReadInt32();
				aStripGroup.stripOffset = theInputFileReader.ReadInt32();
				aMesh.theVtxStripGroups.Add(aStripGroup);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aStripGroup.vertexCount > 0 && aStripGroup.vertexOffset != 0)
				{
					if ((aStripGroup.flags & 0x10) > 0)
					{
						ReadSourceVtxVertexesForStaticProp(stripGroupInputFileStreamPosition, aStripGroup);
					}
					else
					{
						ReadSourceVtxVertexes(stripGroupInputFileStreamPosition, aStripGroup);
					}
				}
				if (aStripGroup.indexCount > 0 && aStripGroup.indexOffset != 0)
				{
					ReadSourceVtxIndexes(stripGroupInputFileStreamPosition, aStripGroup);
				}
				if (aStripGroup.stripCount > 0 && aStripGroup.stripOffset != 0)
				{
					ReadSourceVtxStrips(stripGroupInputFileStreamPosition, aStripGroup);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxVertexesForStaticProp(long stripGroupInputFileStreamPosition, SourceVtxStripGroup107 aStripGroup)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(stripGroupInputFileStreamPosition + aStripGroup.vertexOffset, SeekOrigin.Begin);
			aStripGroup.theVtxVertexesForStaticProp = new List<ushort>();
			int num = aStripGroup.vertexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				ushort aVertexMeshIndex = theInputFileReader.ReadUInt16();
				aStripGroup.theVtxVertexesForStaticProp.Add(aVertexMeshIndex);
			}
		}
	}

	private void ReadSourceVtxVertexes(long stripGroupInputFileStreamPosition, SourceVtxStripGroup107 aStripGroup)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(stripGroupInputFileStreamPosition + aStripGroup.vertexOffset, SeekOrigin.Begin);
			aStripGroup.theVtxVertexes = new List<SourceVtxVertex107>();
			int num = aStripGroup.vertexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceVtxVertex107 aVertex = new SourceVtxVertex107();
				aVertex.unknown01 = theInputFileReader.ReadInt16();
				int num2 = aVertex.boneIndex.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aVertex.boneIndex[x] = theInputFileReader.ReadInt16();
				}
				aVertex.unknown02 = theInputFileReader.ReadInt16();
				aVertex.originalMeshVertexIndex = theInputFileReader.ReadUInt16();
				aStripGroup.theVtxVertexes.Add(aVertex);
			}
		}
	}

	private void ReadSourceVtxIndexes(long stripGroupInputFileStreamPosition, SourceVtxStripGroup107 aStripGroup)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(stripGroupInputFileStreamPosition + aStripGroup.indexOffset, SeekOrigin.Begin);
			aStripGroup.theVtxIndexes = new List<ushort>();
			int num = aStripGroup.indexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				ushort anIndex = theInputFileReader.ReadUInt16();
				aStripGroup.theVtxIndexes.Add(anIndex);
			}
		}
	}

	private void ReadSourceVtxStrips(long stripGroupInputFileStreamPosition, SourceVtxStripGroup107 aStripGroup)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(stripGroupInputFileStreamPosition + aStripGroup.stripOffset, SeekOrigin.Begin);
			aStripGroup.theVtxStrips = new List<SourceVtxStrip107>();
			int num = aStripGroup.stripCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long stripInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVtxStrip107 aStrip = new SourceVtxStrip107();
				aStrip.indexCount = theInputFileReader.ReadInt16();
				aStrip.indexMeshIndex = theInputFileReader.ReadInt16();
				aStrip.vertexCount = theInputFileReader.ReadInt16();
				aStrip.vertexMeshIndex = theInputFileReader.ReadInt16();
				aStrip.boneCount = theInputFileReader.ReadByte();
				aStrip.flags = theInputFileReader.ReadByte();
				aStrip.boneStateChangeCount = theInputFileReader.ReadInt16();
				aStrip.boneStateChangeOffset = theInputFileReader.ReadInt32();
				aStripGroup.theVtxStrips.Add(aStrip);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aStrip.boneStateChangeCount > 0 && aStrip.boneStateChangeOffset != 0)
				{
					ReadSourceVtxBoneStateChanges(stripInputFileStreamPosition, aStrip);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadSourceVtxBoneStateChanges(long stripInputFileStreamPosition, SourceVtxStrip107 aStrip)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(stripInputFileStreamPosition + aStrip.boneStateChangeOffset, SeekOrigin.Begin);
			aStrip.theVtxBoneStateChanges = new List<SourceVtxBoneStateChange107>();
			int num = aStrip.boneStateChangeCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceVtxBoneStateChange107 aBoneStateChange = new SourceVtxBoneStateChange107();
				aBoneStateChange.hardwareId = theInputFileReader.ReadInt16();
				aBoneStateChange.newBoneId = theInputFileReader.ReadInt16();
				aStrip.theVtxBoneStateChanges.Add(aBoneStateChange);
			}
		}
	}
}
