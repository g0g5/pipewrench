#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFile06
{
	protected BinaryReader theInputFileReader;

	protected SourceMdlFileData06 theMdlFileData;

	public SourceMdlFile06(BinaryReader mdlFileReader, SourceMdlFileData06 mdlFileData)
	{
		theInputFileReader = mdlFileReader;
		theMdlFileData = mdlFileData;
	}

	public void ReadMdlHeader()
	{
		theMdlFileData.id = theInputFileReader.ReadChars(4);
		theMdlFileData.theID = new string(theMdlFileData.id);
		theMdlFileData.version = theInputFileReader.ReadInt32();
		theMdlFileData.name = theInputFileReader.ReadChars(64);
		theMdlFileData.theModelName = new string(theMdlFileData.name).Trim(new char[1]);
		theMdlFileData.fileSize = theInputFileReader.ReadInt32();
		theMdlFileData.theActualFileSize = theInputFileReader.BaseStream.Length;
		theMdlFileData.boneCount = theInputFileReader.ReadInt32();
		theMdlFileData.boneOffset = theInputFileReader.ReadInt32();
		theMdlFileData.boneControllerCount = theInputFileReader.ReadInt32();
		theMdlFileData.boneControllerOffset = theInputFileReader.ReadInt32();
		theMdlFileData.sequenceCount = theInputFileReader.ReadInt32();
		theMdlFileData.sequenceOffset = theInputFileReader.ReadInt32();
		theMdlFileData.textureCount = theInputFileReader.ReadInt32();
		theMdlFileData.textureOffset = theInputFileReader.ReadInt32();
		theMdlFileData.textureDataOffset = theInputFileReader.ReadInt32();
		theMdlFileData.skinReferenceCount = theInputFileReader.ReadInt32();
		theMdlFileData.skinFamilyCount = theInputFileReader.ReadInt32();
		theMdlFileData.skinOffset = theInputFileReader.ReadInt32();
		theMdlFileData.bodyPartCount = theInputFileReader.ReadInt32();
		theMdlFileData.bodyPartOffset = theInputFileReader.ReadInt32();
		checked
		{
			int num = theMdlFileData.unused.Length - 1;
			for (int x = 0; x <= num; x++)
			{
				theMdlFileData.unused[x] = theInputFileReader.ReadInt32();
			}
		}
	}

	public void ReadBones()
	{
		if (theMdlFileData.boneCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.boneOffset, SeekOrigin.Begin);
			theMdlFileData.theBones = new List<SourceMdlBone06>();
			int num = theMdlFileData.boneCount - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				SourceMdlBone06 aBone = new SourceMdlBone06();
				aBone.name = theInputFileReader.ReadChars(32);
				aBone.theName = new string(aBone.name);
				aBone.theName = StringClass.ConvertFromNullTerminatedOrFullLengthString(aBone.theName);
				if (Operators.CompareString(aBone.theName, "", TextCompare: false) == 0)
				{
					aBone.theName = "unnamed_bone_" + boneIndex.ToString("000");
				}
				aBone.parentBoneIndex = theInputFileReader.ReadInt32();
				aBone.position.x = theInputFileReader.ReadSingle();
				aBone.position.y = theInputFileReader.ReadSingle();
				aBone.position.z = theInputFileReader.ReadSingle();
				aBone.rotation.x = theInputFileReader.ReadSingle();
				aBone.rotation.y = theInputFileReader.ReadSingle();
				aBone.rotation.z = theInputFileReader.ReadSingle();
				theMdlFileData.theBones.Add(aBone);
			}
		}
	}

	public void ReadBoneControllers()
	{
		if (theMdlFileData.boneControllerCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.boneControllerOffset, SeekOrigin.Begin);
			theMdlFileData.theBoneControllers = new List<SourceMdlBoneController06>();
			int num = theMdlFileData.boneControllerCount - 1;
			for (int boneControllerIndex = 0; boneControllerIndex <= num; boneControllerIndex++)
			{
				SourceMdlBoneController06 aBoneController = new SourceMdlBoneController06();
				aBoneController.boneIndex = theInputFileReader.ReadInt32();
				aBoneController.type = theInputFileReader.ReadInt32();
				aBoneController.startAngleDegrees = theInputFileReader.ReadSingle();
				aBoneController.endAngleDegrees = theInputFileReader.ReadSingle();
				theMdlFileData.theBoneControllers.Add(aBoneController);
			}
		}
	}

	public void ReadSequences()
	{
		if (theMdlFileData.sequenceCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.sequenceOffset, SeekOrigin.Begin);
			theMdlFileData.theSequences = new List<SourceMdlSequenceDesc06>();
			int num = theMdlFileData.sequenceCount - 1;
			for (int sequenceIndex = 0; sequenceIndex <= num; sequenceIndex++)
			{
				SourceMdlSequenceDesc06 aSequence = new SourceMdlSequenceDesc06();
				aSequence.name = theInputFileReader.ReadChars(32);
				aSequence.theName = new string(aSequence.name);
				aSequence.theName = StringClass.ConvertFromNullTerminatedOrFullLengthString(aSequence.theName);
				aSequence.fps = theInputFileReader.ReadSingle();
				aSequence.flags = theInputFileReader.ReadInt32();
				aSequence.eventCount = theInputFileReader.ReadInt32();
				aSequence.eventOffset = theInputFileReader.ReadInt32();
				aSequence.frameCount = theInputFileReader.ReadInt32();
				aSequence.unused01 = theInputFileReader.ReadInt32();
				aSequence.pivotCount = theInputFileReader.ReadInt32();
				aSequence.pivotOffset = theInputFileReader.ReadInt32();
				aSequence.motiontype = theInputFileReader.ReadInt32();
				aSequence.motionbone = theInputFileReader.ReadInt32();
				aSequence.unused02 = theInputFileReader.ReadInt32();
				aSequence.linearmovement.x = theInputFileReader.ReadSingle();
				aSequence.linearmovement.y = theInputFileReader.ReadSingle();
				aSequence.linearmovement.z = theInputFileReader.ReadSingle();
				aSequence.blendCount = theInputFileReader.ReadInt32();
				if ((uint)aSequence.blendCount > theInputFileReader.BaseStream.Length)
					throw new InvalidDataException("Invalid animation blend count.");
				aSequence.animOffset = theInputFileReader.ReadInt32();
				int num2 = aSequence.unused03.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aSequence.unused03[x] = theInputFileReader.ReadInt32();
				}
				theMdlFileData.theSequences.Add(aSequence);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadEvents(aSequence);
				ReadPivots(aSequence);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadAnimations()
	{
		if (theMdlFileData.theSequences == null)
		{
			return;
		}
		checked
		{
			int num = theMdlFileData.theSequences.Count - 1;
			for (int sequenceIndex = 0; sequenceIndex <= num; sequenceIndex++)
			{
				SourceMdlSequenceDesc06 aSequence = theMdlFileData.theSequences[sequenceIndex];
				theInputFileReader.BaseStream.Seek(aSequence.animOffset, SeekOrigin.Begin);
				long fileOffsetStart = theInputFileReader.BaseStream.Position;
				aSequence.theAnimations = new List<SourceMdlAnimation06>();
				int num2 = theMdlFileData.theBones.Count - 1;
				for (int boneIndex = 0; boneIndex <= num2; boneIndex++)
				{
					fileOffsetStart = theInputFileReader.BaseStream.Position;
					SourceMdlAnimation06 anAnimation = new SourceMdlAnimation06();
					anAnimation.bonePositionCount = theInputFileReader.ReadInt32();
					anAnimation.bonePositionOffset = theInputFileReader.ReadInt32();
					anAnimation.boneRotationCount = theInputFileReader.ReadInt32();
					anAnimation.boneRotationOffset = theInputFileReader.ReadInt32();
					aSequence.theAnimations.Add(anAnimation);
					long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
					anAnimation.theBonePositionsAndRotations = new List<SourceBonePostionAndRotation06>();
					int num3 = aSequence.frameCount - 1;
					for (int frameIndex = 0; frameIndex <= num3; frameIndex++)
					{
						SourceBonePostionAndRotation06 bonePositionAndRotation = new SourceBonePostionAndRotation06();
						anAnimation.theBonePositionsAndRotations.Add(bonePositionAndRotation);
					}
					ReadAnimationBonePositions(anAnimation);
					ReadAnimationBoneRotations(anAnimation);
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
				}
			}
		}
	}

	public void ReadBodyParts()
	{
		if (theMdlFileData.bodyPartCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.bodyPartOffset, SeekOrigin.Begin);
			theMdlFileData.theBodyParts = new List<SourceMdlBodyPart06>();
			int num = theMdlFileData.bodyPartCount - 1;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				long bodyPartInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBodyPart06 aBodyPart = new SourceMdlBodyPart06();
				aBodyPart.name = theInputFileReader.ReadChars(64);
				aBodyPart.theName = new string(aBodyPart.name).Trim(new char[1]);
				aBodyPart.modelCount = theInputFileReader.ReadInt32();
				aBodyPart.@base = theInputFileReader.ReadInt32();
				aBodyPart.modelOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theBodyParts.Add(aBodyPart);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadModels(aBodyPart);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadTextures()
	{
		if (theMdlFileData.textureCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.textureOffset, SeekOrigin.Begin);
			theMdlFileData.theTextures = new List<SourceMdlTexture06>();
			int num = theMdlFileData.textureCount - 1;
			for (int textureIndex = 0; textureIndex <= num; textureIndex++)
			{
				SourceMdlTexture06 aTexture = new SourceMdlTexture06();
				aTexture.fileName = theInputFileReader.ReadChars(64);
				aTexture.theFileName = new string(aTexture.fileName).Trim(new char[1]);
				aTexture.flags = theInputFileReader.ReadInt32();
				aTexture.width = theInputFileReader.ReadUInt32();
				aTexture.height = theInputFileReader.ReadUInt32();
				aTexture.dataOffset = theInputFileReader.ReadUInt32();
				theMdlFileData.theTextures.Add(aTexture);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadTextureData(aTexture);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadSkins()
	{
		if (theMdlFileData.skinFamilyCount <= 0 || theMdlFileData.skinReferenceCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.skinOffset, SeekOrigin.Begin);
			theMdlFileData.theSkins = new List<List<short>>();
			int num = theMdlFileData.skinFamilyCount - 1;
			for (int skinFamilyIndex = 0; skinFamilyIndex <= num; skinFamilyIndex++)
			{
				List<short> aSkinFamily = new List<short>();
				int num2 = theMdlFileData.skinReferenceCount - 1;
				for (int skinRefIndex = 0; skinRefIndex <= num2; skinRefIndex++)
				{
					short aSkinRef = theInputFileReader.ReadInt16();
					aSkinFamily.Add(aSkinRef);
				}
				theMdlFileData.theSkins.Add(aSkinFamily);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void GetBoneDataFromFirstSequenceFirstFrame()
	{
		SourceMdlSequenceDesc06 aSequence = theMdlFileData.theSequences[0];
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				SourceMdlBone06 aBone = theMdlFileData.theBones[boneIndex];
				SourceMdlAnimation06 anAnimation = aSequence.theAnimations[boneIndex];
				aBone.position.x = anAnimation.theBonePositionsAndRotations[0].position.x;
				aBone.position.y = anAnimation.theBonePositionsAndRotations[0].position.y;
				aBone.position.z = anAnimation.theBonePositionsAndRotations[0].position.z;
				aBone.rotation.x = anAnimation.theBonePositionsAndRotations[0].rotation.x;
				aBone.rotation.y = anAnimation.theBonePositionsAndRotations[0].rotation.y;
				aBone.rotation.z = anAnimation.theBonePositionsAndRotations[0].rotation.z;
			}
		}
	}

	public void BuildBoneTransforms()
	{
		theMdlFileData.theBoneTransforms = new List<SourceBoneTransform06>();
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				SourceBoneTransform06 boneTransform = new SourceBoneTransform06();
				SourceMdlBone06 aBone = theMdlFileData.theBones[boneIndex];
				SourceVector boneMatrixColumn0 = new SourceVector();
				SourceVector boneMatrixColumn1 = new SourceVector();
				SourceVector boneMatrixColumn2 = new SourceVector();
				SourceVector boneMatrixColumn3 = new SourceVector();
				MathModule.AngleMatrix(aBone.rotation.y, aBone.rotation.z, aBone.rotation.x, ref boneMatrixColumn0, ref boneMatrixColumn1, ref boneMatrixColumn2, ref boneMatrixColumn3);
				boneMatrixColumn3.x = aBone.position.x;
				boneMatrixColumn3.y = aBone.position.y;
				boneMatrixColumn3.z = aBone.position.z;
				int parentBoneIndex = theMdlFileData.theBones[boneIndex].parentBoneIndex;
				if (parentBoneIndex == -1)
				{
					boneTransform.matrixColumn0.x = boneMatrixColumn0.x;
					boneTransform.matrixColumn0.y = boneMatrixColumn0.y;
					boneTransform.matrixColumn0.z = boneMatrixColumn0.z;
					boneTransform.matrixColumn1.x = boneMatrixColumn1.x;
					boneTransform.matrixColumn1.y = boneMatrixColumn1.y;
					boneTransform.matrixColumn1.z = boneMatrixColumn1.z;
					boneTransform.matrixColumn2.x = boneMatrixColumn2.x;
					boneTransform.matrixColumn2.y = boneMatrixColumn2.y;
					boneTransform.matrixColumn2.z = boneMatrixColumn2.z;
					boneTransform.matrixColumn3.x = boneMatrixColumn3.x;
					boneTransform.matrixColumn3.y = boneMatrixColumn3.y;
					boneTransform.matrixColumn3.z = boneMatrixColumn3.z;
				}
				else
				{
					SourceBoneTransform06 parentBoneTransform = theMdlFileData.theBoneTransforms[parentBoneIndex];
					MathModule.R_ConcatTransforms(parentBoneTransform.matrixColumn0, parentBoneTransform.matrixColumn1, parentBoneTransform.matrixColumn2, parentBoneTransform.matrixColumn3, boneMatrixColumn0, boneMatrixColumn1, boneMatrixColumn2, boneMatrixColumn3, ref boneTransform.matrixColumn0, ref boneTransform.matrixColumn1, ref boneTransform.matrixColumn2, ref boneTransform.matrixColumn3);
				}
				theMdlFileData.theBoneTransforms.Add(boneTransform);
			}
		}
	}

	private void ReadEvents(SourceMdlSequenceDesc06 aSequence)
	{
		if (aSequence.eventCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aSequence.eventOffset, SeekOrigin.Begin);
			aSequence.theEvents = new List<SourceMdlEvent06>();
			int num = aSequence.eventCount - 1;
			for (int eventIndex = 0; eventIndex <= num; eventIndex++)
			{
				SourceMdlEvent06 anEvent = new SourceMdlEvent06();
				anEvent.frameIndex = theInputFileReader.ReadInt16();
				anEvent.eventType = theInputFileReader.ReadInt16();
				aSequence.theEvents.Add(anEvent);
			}
		}
	}

	private void ReadPivots(SourceMdlSequenceDesc06 aSequence)
	{
		if (aSequence.pivotCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aSequence.pivotOffset, SeekOrigin.Begin);
			aSequence.thePivots = new List<SourceMdlPivot06>();
			int num = aSequence.pivotCount - 1;
			for (int pivotIndex = 0; pivotIndex <= num; pivotIndex++)
			{
				SourceMdlPivot06 aPivot = new SourceMdlPivot06();
				aPivot.point.x = theInputFileReader.ReadSingle();
				aPivot.point.y = theInputFileReader.ReadSingle();
				aPivot.point.z = theInputFileReader.ReadSingle();
				aPivot.pivotStart = theInputFileReader.ReadInt32();
				aPivot.pivotEnd = theInputFileReader.ReadInt32();
				aSequence.thePivots.Add(aPivot);
			}
		}
	}

	private void ReadModels(SourceMdlBodyPart06 aBodyPart)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(aBodyPart.modelOffset, SeekOrigin.Begin);
			aBodyPart.theModels = new List<SourceMdlModel06>();
			int num = aBodyPart.modelCount - 1;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				SourceMdlModel06 aModel = new SourceMdlModel06();
				aModel.name = theInputFileReader.ReadChars(64);
				aModel.theName = new string(aModel.name).Trim(new char[1]);
				aModel.type = theInputFileReader.ReadInt32();
				aModel.unknown01 = theInputFileReader.ReadInt32();
				aModel.unused01 = theInputFileReader.ReadInt32();
				aModel.meshCount = theInputFileReader.ReadInt32();
				aModel.meshOffset = theInputFileReader.ReadInt32();
				aModel.vertexCount = theInputFileReader.ReadInt32();
				aModel.vertexBoneInfoOffset = theInputFileReader.ReadInt32();
				aModel.normalCount = theInputFileReader.ReadInt32();
				aModel.normalBoneInfoOffset = theInputFileReader.ReadInt32();
				aModel.unused02 = theInputFileReader.ReadInt32();
				aModel.modelDataOffset = theInputFileReader.ReadInt32();
				aBodyPart.theModels.Add(aModel);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadModelVertexBoneInfos(aModel);
				ReadModelNormalBoneInfos(aModel);
				ReadModelData(aModel);
				ReadMeshes(aModel);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadModelVertexBoneInfos(SourceMdlModel06 aModel)
	{
		if (aModel.vertexCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aModel.vertexBoneInfoOffset, SeekOrigin.Begin);
			aModel.theVertexBoneInfos = new List<int>();
			int num = aModel.vertexCount - 1;
			for (int vertexBoneInfoIndex = 0; vertexBoneInfoIndex <= num; vertexBoneInfoIndex++)
			{
				int vertexBoneInfo = theInputFileReader.ReadByte();
				aModel.theVertexBoneInfos.Add(vertexBoneInfo);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadModelNormalBoneInfos(SourceMdlModel06 aModel)
	{
		if (aModel.normalCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aModel.normalBoneInfoOffset, SeekOrigin.Begin);
			aModel.theNormalBoneInfos = new List<int>();
			int num = aModel.normalCount - 1;
			for (int normalBoneInfoIndex = 0; normalBoneInfoIndex <= num; normalBoneInfoIndex++)
			{
				int normalBoneInfo = theInputFileReader.ReadByte();
				aModel.theNormalBoneInfos.Add(normalBoneInfo);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadModelData(SourceMdlModel06 aModel)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(aModel.modelDataOffset, SeekOrigin.Begin);
			int num = theMdlFileData.sequenceCount - 1;
			for (int sequenceIndex = 0; sequenceIndex <= num; sequenceIndex++)
			{
				SourceMdlModelData06 aModelData = new SourceMdlModelData06();
				aModelData.unknown01 = theInputFileReader.ReadInt32();
				aModelData.unknown02 = theInputFileReader.ReadInt32();
				aModelData.unknown03 = theInputFileReader.ReadInt32();
				aModelData.vertexCount = theInputFileReader.ReadInt32();
				aModelData.vertexOffset = theInputFileReader.ReadInt32();
				aModelData.normalCount = theInputFileReader.ReadInt32();
				aModelData.normalOffset = theInputFileReader.ReadInt32();
				aModel.theModelDatas.Add(aModelData);
			}
			long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
			ReadModelVertexes(aModel.theModelDatas[0]);
			ReadModelNormals(aModel.theModelDatas[0]);
			theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
		}
	}

	private void ReadModelVertexes(SourceMdlModelData06 aModelData)
	{
		if (aModelData.vertexCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aModelData.vertexOffset, SeekOrigin.Begin);
			aModelData.theVertexes = new List<SourceVector>();
			int num = aModelData.vertexCount - 1;
			for (int vertexIndex = 0; vertexIndex <= num; vertexIndex++)
			{
				SourceVector vertex = new SourceVector();
				vertex.x = theInputFileReader.ReadSingle();
				vertex.y = theInputFileReader.ReadSingle();
				vertex.z = theInputFileReader.ReadSingle();
				aModelData.theVertexes.Add(vertex);
			}
		}
	}

	private void ReadModelNormals(SourceMdlModelData06 aModelData)
	{
		if (aModelData.normalCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aModelData.normalOffset, SeekOrigin.Begin);
			aModelData.theNormals = new List<SourceVector>();
			int num = aModelData.normalCount - 1;
			for (int normalIndex = 0; normalIndex <= num; normalIndex++)
			{
				SourceVector normal = new SourceVector();
				normal.x = theInputFileReader.ReadSingle();
				normal.y = theInputFileReader.ReadSingle();
				normal.z = theInputFileReader.ReadSingle();
				aModelData.theNormals.Add(normal);
			}
		}
	}

	private void ReadMeshes(SourceMdlModel06 aModel)
	{
		if (aModel.meshCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aModel.meshOffset, SeekOrigin.Begin);
			aModel.theMeshes = new List<SourceMdlMesh06>();
			int num = aModel.meshCount - 1;
			for (int meshIndex = 0; meshIndex <= num; meshIndex++)
			{
				SourceMdlMesh06 aMesh = new SourceMdlMesh06();
				aMesh.faceCount = theInputFileReader.ReadInt32();
				aMesh.faceOffset = theInputFileReader.ReadInt32();
				aMesh.skinref = theInputFileReader.ReadInt32();
				aMesh.normalCount = theInputFileReader.ReadInt32();
				aMesh.normalOffset = theInputFileReader.ReadInt32();
				aModel.theMeshes.Add(aMesh);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadFaces(aMesh);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadFaces(SourceMdlMesh06 aMesh)
	{
		if (aMesh.faceCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aMesh.faceOffset, SeekOrigin.Begin);
			aMesh.theVertexAndNormalIndexes = new List<SourceMdlTriangleVertex06>();
			int num = aMesh.faceCount * 3 - 1;
			for (int faceIndex = 0; faceIndex <= num; faceIndex++)
			{
				SourceMdlTriangleVertex06 vertexAndNormalIndexInfo = new SourceMdlTriangleVertex06();
				vertexAndNormalIndexInfo.vertexIndex = theInputFileReader.ReadUInt16();
				vertexAndNormalIndexInfo.normalIndex = theInputFileReader.ReadUInt16();
				vertexAndNormalIndexInfo.s = theInputFileReader.ReadInt16();
				vertexAndNormalIndexInfo.t = theInputFileReader.ReadInt16();
				aMesh.theVertexAndNormalIndexes.Add(vertexAndNormalIndexInfo);
			}
		}
	}

	private void ReadTextureData(SourceMdlTexture06 aTexture)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(aTexture.dataOffset, SeekOrigin.Begin);
			if (aTexture.width == 0 || aTexture.height == 0 ||
				(ulong)aTexture.width * aTexture.height + 768 + aTexture.dataOffset > (ulong)theInputFileReader.BaseStream.Length)
				throw new InvalidDataException("Invalid texture dimensions or data offset.");
			aTexture.theData = new List<byte>((int)(aTexture.width * aTexture.height));
			long num = unchecked((long)checked(aTexture.width * aTexture.height)) + 768L - 1;
			for (long byteIndex = 0L; byteIndex <= num; byteIndex++)
			{
				byte data = theInputFileReader.ReadByte();
				aTexture.theData.Add(data);
			}
		}
	}

	private void ReadAnimationBonePositions(SourceMdlAnimation06 anAnimation)
	{
		if (anAnimation.bonePositionCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(anAnimation.bonePositionOffset, SeekOrigin.Begin);
			anAnimation.theRawBonePositions = new List<SourceMdlBonePosition06>();
			int num = anAnimation.bonePositionCount - 1;
			for (int bonePositionIndex = 0; bonePositionIndex <= num; bonePositionIndex++)
			{
				SourceMdlBonePosition06 bonePosition = new SourceMdlBonePosition06();
				bonePosition.frameIndex = theInputFileReader.ReadInt32();
				bonePosition.position.x = theInputFileReader.ReadSingle();
				bonePosition.position.y = theInputFileReader.ReadSingle();
				bonePosition.position.z = theInputFileReader.ReadSingle();
				anAnimation.theRawBonePositions.Add(bonePosition);
			}
			int startFrameIndex = 0;
			int num2 = anAnimation.theRawBonePositions.Count - 1;
			for (int i = 0; i <= num2; i++)
			{
				SourceMdlBonePosition06 bonePosition2 = new SourceMdlBonePosition06();
				bonePosition2 = anAnimation.theRawBonePositions[i];
				int stopFrameIndex = ((i != anAnimation.theRawBonePositions.Count - 1) ? (anAnimation.theRawBonePositions[i + 1].frameIndex - 1) : (anAnimation.theBonePositionsAndRotations.Count - 1));
				int num3 = startFrameIndex;
				int num4 = stopFrameIndex;
				for (int frameIndex = num3; frameIndex <= num4; frameIndex++)
				{
					SourceBonePostionAndRotation06 bonePositionAndRotation = new SourceBonePostionAndRotation06();
					bonePositionAndRotation = anAnimation.theBonePositionsAndRotations[frameIndex];
					bonePositionAndRotation.position.x = bonePosition2.position.x;
					bonePositionAndRotation.position.y = bonePosition2.position.y;
					bonePositionAndRotation.position.z = bonePosition2.position.z;
				}
				startFrameIndex = stopFrameIndex + 1;
			}
		}
	}

	private void ReadAnimationBoneRotations(SourceMdlAnimation06 anAnimation)
	{
		if (anAnimation.boneRotationCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(anAnimation.boneRotationOffset, SeekOrigin.Begin);
			anAnimation.theRawBoneRotations = new List<SourceMdlBoneRotation06>();
			int num = anAnimation.boneRotationCount - 1;
			for (int boneRotationIndex = 0; boneRotationIndex <= num; boneRotationIndex++)
			{
				SourceMdlBoneRotation06 boneRotation = new SourceMdlBoneRotation06();
				boneRotation.frameIndex = theInputFileReader.ReadInt16();
				boneRotation.angle[0] = theInputFileReader.ReadInt16();
				boneRotation.angle[1] = theInputFileReader.ReadInt16();
				boneRotation.angle[2] = theInputFileReader.ReadInt16();
				anAnimation.theRawBoneRotations.Add(boneRotation);
			}
			int startFrameIndex = 0;
			int num2 = anAnimation.theRawBoneRotations.Count - 1;
			for (int i = 0; i <= num2; i++)
			{
				SourceMdlBoneRotation06 boneRotation2 = new SourceMdlBoneRotation06();
				boneRotation2 = anAnimation.theRawBoneRotations[i];
				int stopFrameIndex = ((i != anAnimation.theRawBoneRotations.Count - 1) ? (anAnimation.theRawBoneRotations[i + 1].frameIndex - 1) : (anAnimation.theBonePositionsAndRotations.Count - 1));
				int num3 = startFrameIndex;
				int num4 = stopFrameIndex;
				for (int frameIndex = num3; frameIndex <= num4; frameIndex++)
				{
					SourceBonePostionAndRotation06 bonePositionAndRotation = new SourceBonePostionAndRotation06();
					bonePositionAndRotation = anAnimation.theBonePositionsAndRotations[frameIndex];
					bonePositionAndRotation.rotation.x = (double)boneRotation2.angle[0] * 0.00017453292519943294;
					bonePositionAndRotation.rotation.y = (double)boneRotation2.angle[1] * 0.00017453292519943294;
					bonePositionAndRotation.rotation.z = (double)boneRotation2.angle[2] * 0.00017453292519943294;
				}
				startFrameIndex = stopFrameIndex + 1;
			}
		}
	}
}
