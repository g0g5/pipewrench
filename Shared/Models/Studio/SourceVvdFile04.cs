#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceVvdFile04
{
	private BinaryReader theInputFileReader;

	private long theVvdFileOffsetStart;

	private SourceVvdFileData04 theVvdFileData;

	public SourceVvdFile04(BinaryReader vvdFileReader, SourceVvdFileData04 vvdFileData, long vvdFileOffsetStart = 0L)
	{
		theInputFileReader = vvdFileReader;
		theVvdFileOffsetStart = vvdFileOffsetStart;
		theVvdFileData = vvdFileData;
	}

	public void ReadSourceVvdHeader()
	{
		theVvdFileData.id = theInputFileReader.ReadChars(4);
		theVvdFileData.version = theInputFileReader.ReadInt32();
		theVvdFileData.checksum = theInputFileReader.ReadInt32();
		theVvdFileData.lodCount = theInputFileReader.ReadInt32();
		checked
		{
			int num = SourceConstants.MAX_NUM_LODS - 1;
			for (int i = 0; i <= num; i++)
			{
				theVvdFileData.lodVertexCount[i] = theInputFileReader.ReadInt32();
			}
			theVvdFileData.fixupCount = theInputFileReader.ReadInt32();
			theVvdFileData.fixupTableOffset = theInputFileReader.ReadInt32();
			theVvdFileData.vertexDataOffset = theInputFileReader.ReadInt32();
			theVvdFileData.tangentDataOffset = theInputFileReader.ReadInt32();
		}
	}

	public void ReadVertexes(int mdlVersion = 0)
	{
		if (theVvdFileData.lodCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theVvdFileOffsetStart + theVvdFileData.vertexDataOffset, SeekOrigin.Begin);
			int vertexCount = theVvdFileData.lodVertexCount[0];
			theVvdFileData.theVertexes = new List<SourceVertex>();
			int num = vertexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceVertex aStudioVertex = new SourceVertex();
				SourceBoneWeight boneWeight = new SourceBoneWeight();
				int num2 = SourceConstants.MAX_NUM_BONES_PER_VERT - 1;
				for (int x = 0; x <= num2; x++)
				{
					float weight = theInputFileReader.ReadSingle();
					boneWeight.weight[x] = weight;
				}
				int num3 = SourceConstants.MAX_NUM_BONES_PER_VERT - 1;
				for (int i = 0; i <= num3; i++)
				{
					byte boneIndex = theInputFileReader.ReadByte();
					boneWeight.bone[i] = boneIndex;
				}
				boneWeight.boneCount = theInputFileReader.ReadByte();
				aStudioVertex.boneWeight = boneWeight;
				aStudioVertex.positionX = theInputFileReader.ReadSingle();
				aStudioVertex.positionY = theInputFileReader.ReadSingle();
				aStudioVertex.positionZ = theInputFileReader.ReadSingle();
				aStudioVertex.normalX = theInputFileReader.ReadSingle();
				aStudioVertex.normalY = theInputFileReader.ReadSingle();
				aStudioVertex.normalZ = theInputFileReader.ReadSingle();
				aStudioVertex.texCoordX = theInputFileReader.ReadSingle();
				aStudioVertex.texCoordY = theInputFileReader.ReadSingle();
				if (mdlVersion >= 54 && mdlVersion <= 59)
				{
					theInputFileReader.ReadSingle();
					theInputFileReader.ReadSingle();
					theInputFileReader.ReadSingle();
					theInputFileReader.ReadSingle();
				}
				theVvdFileData.theVertexes.Add(aStudioVertex);
			}
		}
	}

	public void ReadTangents()
	{
		checked
		{
			if (theVvdFileData.lodCount > 0)
			{
				theInputFileReader.BaseStream.Seek(theVvdFileOffsetStart + theVvdFileData.tangentDataOffset, SeekOrigin.Begin);
				int vertexCount = theVvdFileData.lodVertexCount[0];
				theVvdFileData.theTangents = new List<SourceVector4D>();
				int num = vertexCount - 1;
				for (int j = 0; j <= num; j++)
				{
					SourceVector4D aSourceVector4D = new SourceVector4D();
					aSourceVector4D.x = theInputFileReader.ReadSingle();
					aSourceVector4D.y = theInputFileReader.ReadSingle();
					aSourceVector4D.z = theInputFileReader.ReadSingle();
					aSourceVector4D.w = theInputFileReader.ReadSingle();
					theVvdFileData.theTangents.Add(aSourceVector4D);
				}
			}
		}
	}

	public void ReadFixups()
	{
		if (theVvdFileData.fixupCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theVvdFileOffsetStart + theVvdFileData.fixupTableOffset, SeekOrigin.Begin);
			theVvdFileData.theFixups = new List<SourceVvdFixup04>();
			int num = theVvdFileData.fixupCount - 1;
			for (int fixupIndex = 0; fixupIndex <= num; fixupIndex++)
			{
				SourceVvdFixup04 aFixup = new SourceVvdFixup04();
				aFixup.lodIndex = theInputFileReader.ReadInt32();
				aFixup.vertexIndex = theInputFileReader.ReadInt32();
				aFixup.vertexCount = theInputFileReader.ReadInt32();
				if (aFixup.lodIndex < 0 || aFixup.lodIndex >= theVvdFileData.lodCount ||
					aFixup.vertexIndex < 0 || aFixup.vertexCount <= 0 ||
					aFixup.vertexIndex > theVvdFileData.lodVertexCount[0] - aFixup.vertexCount)
					throw new InvalidDataException("Invalid VVD fixup.");
				theVvdFileData.theFixups.Add(aFixup);
			}
			if (theVvdFileData.lodCount > 0)
			{
				theInputFileReader.BaseStream.Seek(theVvdFileOffsetStart + theVvdFileData.vertexDataOffset, SeekOrigin.Begin);
				int next = 0;
				foreach (var fixup in theVvdFileData.theFixups.OrderBy(f => f.vertexIndex))
				{
					if (fixup.vertexIndex != next) throw new InvalidDataException("Overlapping or disjoint VVD fixups.");
					next += fixup.vertexCount;
				}
				int num2 = theVvdFileData.lodCount - 1;
				for (int lodIndex = 0; lodIndex <= num2; lodIndex++)
				{
					if (theVvdFileData.theFixups.Where(f => f.lodIndex >= lodIndex).Sum(f => (long)f.vertexCount)
						!= theVvdFileData.lodVertexCount[lodIndex])
						throw new InvalidDataException("VVD fixup count does not match LOD.");
					SetupFixedVertexes(lodIndex);
				}
			}
		}
	}

	public void ReadExtraData()
	{
		if (theVvdFileData.lodCount <= 0)
		{
			return;
		}
		checked
		{
			long fileOffsetStart = default;
			long fileOffsetEnd;
			{
				long extraDataOffset = theVvdFileOffsetStart + theVvdFileData.tangentDataOffset + theVvdFileData.lodVertexCount[0] * 16;
				if (extraDataOffset >= theInputFileReader.BaseStream.Length)
				{
					return;
				}
				theInputFileReader.BaseStream.Seek(extraDataOffset, SeekOrigin.Begin);
				fileOffsetStart = theInputFileReader.BaseStream.Position;
				int extraDataCount = theInputFileReader.ReadInt32();
				int extraDataByteCount = theInputFileReader.ReadInt32();
				fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				fileOffsetStart = theInputFileReader.BaseStream.Position;
				int vertexCount = theVvdFileData.lodVertexCount[0];
				theVvdFileData.theExtraDatas = new List<SourceVvdExtraData04>();
				int num = extraDataCount - 1;
				for (int i = 0; i <= num; i++)
				{
					SourceVvdExtraData04 anExtraData = new SourceVvdExtraData04();
					anExtraData.type = unchecked((SourceVvdExtraData04.ExtraVertexAttributeType)theInputFileReader.ReadInt32());
					anExtraData.offset = theInputFileReader.ReadInt32();
					anExtraData.bytesPerVertex = theInputFileReader.ReadInt32();
					theVvdFileData.theExtraDatas.Add(anExtraData);
					anExtraData.theTextureCoordinates = new List<SourceTextureCoordinates>();
					int num2 = vertexCount - 1;
					for (int j = 0; j <= num2; j++)
					{
						SourceTextureCoordinates aTextureCoordinates = new SourceTextureCoordinates();
						aTextureCoordinates.X = theInputFileReader.ReadSingle();
						aTextureCoordinates.Y = theInputFileReader.ReadSingle();
						anExtraData.theTextureCoordinates.Add(aTextureCoordinates);
					}
				}
			}
			fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
		}
	}

	private void SetupFixedVertexes(int lodIndex)
	{
		checked
		{
			theVvdFileData.theFixedVertexesByLod[lodIndex] = new List<SourceVertex>();
			int num = theVvdFileData.theFixups.Count - 1;
			for (int fixupIndex = 0; fixupIndex <= num; fixupIndex++)
			{
				SourceVvdFixup04 aFixup = theVvdFileData.theFixups[fixupIndex];
				if (aFixup.lodIndex >= lodIndex)
				{
					int num2 = aFixup.vertexCount - 1;
					for (int j = 0; j <= num2; j++)
					{
						SourceVertex aStudioVertex = theVvdFileData.theVertexes[aFixup.vertexIndex + j];
						theVvdFileData.theFixedVertexesByLod[lodIndex].Add(aStudioVertex);
					}
				}
			}
		}
	}
}
