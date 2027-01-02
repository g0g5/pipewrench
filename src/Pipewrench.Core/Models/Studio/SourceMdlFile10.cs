#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFile10
{
	protected BinaryReader theInputFileReader;

	protected SourceMdlFileData10 theMdlFileData;

	public SourceMdlFile10(BinaryReader mdlFileReader, SourceMdlFileData10 mdlFileData)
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
		theMdlFileData.eyePosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.eyePosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.eyePosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.hullMinPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.hullMinPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.hullMinPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.hullMaxPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.hullMaxPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.hullMaxPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMinPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMinPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMinPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMaxPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMaxPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMaxPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.flags = theInputFileReader.ReadInt32();
		theMdlFileData.boneCount = theInputFileReader.ReadInt32();
		theMdlFileData.boneOffset = theInputFileReader.ReadInt32();
		theMdlFileData.boneControllerCount = theInputFileReader.ReadInt32();
		theMdlFileData.boneControllerOffset = theInputFileReader.ReadInt32();
		theMdlFileData.hitboxCount = theInputFileReader.ReadInt32();
		theMdlFileData.hitboxOffset = theInputFileReader.ReadInt32();
		theMdlFileData.sequenceCount = theInputFileReader.ReadInt32();
		theMdlFileData.sequenceOffset = theInputFileReader.ReadInt32();
		theMdlFileData.sequenceGroupCount = theInputFileReader.ReadInt32();
		theMdlFileData.sequenceGroupOffset = theInputFileReader.ReadInt32();
		theMdlFileData.textureCount = theInputFileReader.ReadInt32();
		theMdlFileData.textureOffset = theInputFileReader.ReadInt32();
		theMdlFileData.textureDataOffset = theInputFileReader.ReadInt32();
		theMdlFileData.skinReferenceCount = theInputFileReader.ReadInt32();
		theMdlFileData.skinFamilyCount = theInputFileReader.ReadInt32();
		theMdlFileData.skinOffset = theInputFileReader.ReadInt32();
		theMdlFileData.bodyPartCount = theInputFileReader.ReadInt32();
		theMdlFileData.bodyPartOffset = theInputFileReader.ReadInt32();
		theMdlFileData.attachmentCount = theInputFileReader.ReadInt32();
		theMdlFileData.attachmentOffset = theInputFileReader.ReadInt32();
		theMdlFileData.soundTable = theInputFileReader.ReadInt32();
		theMdlFileData.soundOffset = theInputFileReader.ReadInt32();
		theMdlFileData.soundGroups = theInputFileReader.ReadInt32();
		theMdlFileData.soundGroupOffset = theInputFileReader.ReadInt32();
		theMdlFileData.transitionCount = theInputFileReader.ReadInt32();
		theMdlFileData.transitionOffset = theInputFileReader.ReadInt32();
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
			theMdlFileData.theBones = new List<SourceMdlBone10>();
			int num = theMdlFileData.boneCount - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				SourceMdlBone10 aBone = new SourceMdlBone10();
				aBone.name = theInputFileReader.ReadChars(32);
				aBone.theName = new string(aBone.name);
				aBone.theName = StringClass.ConvertFromNullTerminatedOrFullLengthString(aBone.theName);
				aBone.parentBoneIndex = theInputFileReader.ReadInt32();
				aBone.flags = theInputFileReader.ReadInt32();
				int num2 = aBone.boneControllerIndex.Length - 1;
				for (int boneControllerIndexIndex = 0; boneControllerIndexIndex <= num2; boneControllerIndexIndex++)
				{
					aBone.boneControllerIndex[boneControllerIndexIndex] = theInputFileReader.ReadInt32();
				}
				aBone.position = new SourceVector();
				aBone.position.x = theInputFileReader.ReadSingle();
				aBone.position.y = theInputFileReader.ReadSingle();
				aBone.position.z = theInputFileReader.ReadSingle();
				aBone.rotation = new SourceVector();
				aBone.rotation.x = theInputFileReader.ReadSingle();
				aBone.rotation.y = theInputFileReader.ReadSingle();
				aBone.rotation.z = theInputFileReader.ReadSingle();
				aBone.positionScale = new SourceVector();
				aBone.positionScale.x = theInputFileReader.ReadSingle();
				aBone.positionScale.y = theInputFileReader.ReadSingle();
				aBone.positionScale.z = theInputFileReader.ReadSingle();
				aBone.rotationScale = new SourceVector();
				aBone.rotationScale.x = theInputFileReader.ReadSingle();
				aBone.rotationScale.y = theInputFileReader.ReadSingle();
				aBone.rotationScale.z = theInputFileReader.ReadSingle();
				theMdlFileData.theBones.Add(aBone);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadBoneControllers()
	{
		checked
		{
			if (theMdlFileData.boneControllerCount > 0)
			{
				theInputFileReader.BaseStream.Seek(theMdlFileData.boneControllerOffset, SeekOrigin.Begin);
				theMdlFileData.theBoneControllers = new List<SourceMdlBoneController10>();
				int num = theMdlFileData.boneControllerCount - 1;
				for (int boneControllerIndex = 0; boneControllerIndex <= num; boneControllerIndex++)
				{
					SourceMdlBoneController10 aBoneController = new SourceMdlBoneController10();
					aBoneController.boneIndex = theInputFileReader.ReadInt32();
					aBoneController.type = theInputFileReader.ReadInt32();
					aBoneController.startAngleDegrees = theInputFileReader.ReadSingle();
					aBoneController.endAngleDegrees = theInputFileReader.ReadSingle();
					aBoneController.restIndex = theInputFileReader.ReadInt32();
					aBoneController.index = theInputFileReader.ReadInt32();
					theMdlFileData.theBoneControllers.Add(aBoneController);
				}
				long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
			}
		}
	}

	public void ReadAttachments()
	{
		if (theMdlFileData.attachmentCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.attachmentOffset, SeekOrigin.Begin);
		theMdlFileData.theAttachments = new List<SourceMdlAttachment10>();
		checked
		{
			int num = theMdlFileData.attachmentCount - 1;
			for (int attachmentIndex = 0; attachmentIndex <= num; attachmentIndex++)
			{
				SourceMdlAttachment10 anAttachment = new SourceMdlAttachment10();
				anAttachment.name = theInputFileReader.ReadChars(32);
				anAttachment.theName = new string(anAttachment.name);
				anAttachment.theName = StringClass.ConvertFromNullTerminatedOrFullLengthString(anAttachment.theName);
				anAttachment.type = theInputFileReader.ReadInt32();
				anAttachment.boneIndex = theInputFileReader.ReadInt32();
				anAttachment.attachmentPoint = new SourceVector();
				anAttachment.attachmentPoint.x = theInputFileReader.ReadSingle();
				anAttachment.attachmentPoint.y = theInputFileReader.ReadSingle();
				anAttachment.attachmentPoint.z = theInputFileReader.ReadSingle();
				int x = 0;
				do
				{
					anAttachment.vectors[x] = new SourceVector();
					anAttachment.vectors[x].x = theInputFileReader.ReadSingle();
					anAttachment.vectors[x].y = theInputFileReader.ReadSingle();
					anAttachment.vectors[x].z = theInputFileReader.ReadSingle();
					x++;
				}
				while (x <= 2);
				theMdlFileData.theAttachments.Add(anAttachment);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadHitboxes()
	{
		checked
		{
			if (theMdlFileData.hitboxCount > 0)
			{
				theInputFileReader.BaseStream.Seek(theMdlFileData.hitboxOffset, SeekOrigin.Begin);
				theMdlFileData.theHitboxes = new List<SourceMdlHitbox10>();
				int num = theMdlFileData.hitboxCount - 1;
				for (int hitboxIndex = 0; hitboxIndex <= num; hitboxIndex++)
				{
					SourceMdlHitbox10 aHitbox = new SourceMdlHitbox10();
					aHitbox.boneIndex = theInputFileReader.ReadInt32();
					aHitbox.groupIndex = theInputFileReader.ReadInt32();
					aHitbox.boundingBoxMin.x = theInputFileReader.ReadSingle();
					aHitbox.boundingBoxMin.y = theInputFileReader.ReadSingle();
					aHitbox.boundingBoxMin.z = theInputFileReader.ReadSingle();
					aHitbox.boundingBoxMax.x = theInputFileReader.ReadSingle();
					aHitbox.boundingBoxMax.y = theInputFileReader.ReadSingle();
					aHitbox.boundingBoxMax.z = theInputFileReader.ReadSingle();
					theMdlFileData.theHitboxes.Add(aHitbox);
				}
				long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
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
			theMdlFileData.theSequences = new List<SourceMdlSequenceDesc10>();
			int num = theMdlFileData.sequenceCount - 1;
			for (int sequenceIndex = 0; sequenceIndex <= num; sequenceIndex++)
			{
				SourceMdlSequenceDesc10 aSequence = new SourceMdlSequenceDesc10();
				aSequence.name = theInputFileReader.ReadChars(32);
				aSequence.theName = new string(aSequence.name);
				aSequence.theName = StringClass.ConvertFromNullTerminatedOrFullLengthString(aSequence.theName);
				aSequence.fps = theInputFileReader.ReadSingle();
				aSequence.flags = theInputFileReader.ReadInt32();
				aSequence.activityId = theInputFileReader.ReadInt32();
				aSequence.activityWeight = theInputFileReader.ReadInt32();
				aSequence.eventCount = theInputFileReader.ReadInt32();
				aSequence.eventOffset = theInputFileReader.ReadInt32();
				aSequence.frameCount = theInputFileReader.ReadInt32();
				aSequence.pivotCount = theInputFileReader.ReadInt32();
				aSequence.pivotOffset = theInputFileReader.ReadInt32();
				aSequence.motiontype = theInputFileReader.ReadInt32();
				aSequence.motionbone = theInputFileReader.ReadInt32();
				aSequence.linearmovement.x = theInputFileReader.ReadSingle();
				aSequence.linearmovement.y = theInputFileReader.ReadSingle();
				aSequence.linearmovement.z = theInputFileReader.ReadSingle();
				aSequence.automoveposindex = theInputFileReader.ReadInt32();
				aSequence.automoveangleindex = theInputFileReader.ReadInt32();
				aSequence.bbMin.x = theInputFileReader.ReadSingle();
				aSequence.bbMin.y = theInputFileReader.ReadSingle();
				aSequence.bbMin.z = theInputFileReader.ReadSingle();
				aSequence.bbMax.x = theInputFileReader.ReadSingle();
				aSequence.bbMax.y = theInputFileReader.ReadSingle();
				aSequence.bbMax.z = theInputFileReader.ReadSingle();
				aSequence.blendCount = theInputFileReader.ReadInt32();
				if ((uint)aSequence.blendCount > theInputFileReader.BaseStream.Length)
					throw new InvalidDataException("Invalid animation blend count.");
				aSequence.theSmdRelativePathFileNames = new List<string>();
				int num2 = aSequence.blendCount - 1;
				for (int i = 0; i <= num2; i++)
				{
					aSequence.theSmdRelativePathFileNames.Add("");
				}
				aSequence.animOffset = theInputFileReader.ReadInt32();
				int num3 = aSequence.blendType.Length - 1;
				for (int x = 0; x <= num3; x++)
				{
					aSequence.blendType[x] = theInputFileReader.ReadInt32();
				}
				int num4 = aSequence.blendStart.Length - 1;
				for (int j = 0; j <= num4; j++)
				{
					aSequence.blendStart[j] = theInputFileReader.ReadSingle();
				}
				int num5 = aSequence.blendEnd.Length - 1;
				for (int k = 0; k <= num5; k++)
				{
					aSequence.blendEnd[k] = theInputFileReader.ReadSingle();
				}
				aSequence.blendParent = theInputFileReader.ReadInt32();
				aSequence.groupIndex = theInputFileReader.ReadInt32();
				aSequence.entryNodeIndex = theInputFileReader.ReadInt32();
				aSequence.exitNodeIndex = theInputFileReader.ReadInt32();
				aSequence.nodeFlags = theInputFileReader.ReadInt32();
				aSequence.nextSeq = theInputFileReader.ReadInt32();
				theMdlFileData.theSequences.Add(aSequence);
				long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				ReadEvents(aSequence);
				FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
				ReadPivots(aSequence);
				FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
			}
		}
	}

	public void ReadSequenceGroups()
	{
		if (theMdlFileData.sequenceGroupCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.sequenceGroupOffset, SeekOrigin.Begin);
			theMdlFileData.theSequenceGroupFileHeaders = new List<SourceMdlSequenceGroupFileHeader10>();
			theMdlFileData.theSequenceGroups = new List<SourceMdlSequenceGroup10>();
			int num = theMdlFileData.sequenceGroupCount - 1;
			for (int sequenceGroupIndex = 0; sequenceGroupIndex <= num; sequenceGroupIndex++)
			{
				SourceMdlSequenceGroupFileHeader10 aSequenceGroupFileHeader = new SourceMdlSequenceGroupFileHeader10();
				theMdlFileData.theSequenceGroupFileHeaders.Add(aSequenceGroupFileHeader);
				SourceMdlSequenceGroup10 aSequenceGroup = new SourceMdlSequenceGroup10();
				aSequenceGroup.name = theInputFileReader.ReadChars(32);
				aSequenceGroup.theName = new string(aSequenceGroup.name).Trim(new char[1]);
				aSequenceGroup.fileName = theInputFileReader.ReadChars(64);
				aSequenceGroup.theFileName = new string(aSequenceGroup.fileName).Trim(new char[1]);
				aSequenceGroup.cacheOffset = theInputFileReader.ReadInt32();
				aSequenceGroup.data = theInputFileReader.ReadInt32();
				theMdlFileData.theSequenceGroups.Add(aSequenceGroup);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadTransitions()
	{
		if (theMdlFileData.transitionCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.transitionOffset, SeekOrigin.Begin);
			theMdlFileData.theTransitions = new List<List<byte>>();
			int num = theMdlFileData.transitionCount - 1;
			for (int entryNodeIndex = 0; entryNodeIndex <= num; entryNodeIndex++)
			{
				List<byte> exitNodeTransitions = new List<byte>();
				int num2 = theMdlFileData.transitionCount - 1;
				for (int exitNodeIndex = 0; exitNodeIndex <= num2; exitNodeIndex++)
				{
					byte aTransitionValue = theInputFileReader.ReadByte();
					exitNodeTransitions.Add(aTransitionValue);
				}
				theMdlFileData.theTransitions.Add(exitNodeTransitions);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadAnimations(int sequenceGroupIndex)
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
				SourceMdlSequenceDesc10 aSequence = theMdlFileData.theSequences[sequenceIndex];
				long animationValuesEndInputFileStreamPosition = 0L;
				if (aSequence.groupIndex != sequenceGroupIndex)
				{
					continue;
				}
				// Group 0 follows the IDST header. External groups use the shorter IDSQ header.
				ModelIntegrity.Range(aSequence.animOffset, (long)aSequence.blendCount * theMdlFileData.theBones.Count,
					12, theMdlFileData.fileSize, minimumStart: sequenceGroupIndex == 0 ? 244 : 76);
				theInputFileReader.BaseStream.Seek(aSequence.animOffset, SeekOrigin.Begin);
				aSequence.theAnimations = new List<SourceMdlAnimation10>();
				int num2 = aSequence.blendCount - 1;
				long fileOffsetEnd;
				for (int blendIndex = 0; blendIndex <= num2; blendIndex++)
				{
					int num3 = theMdlFileData.theBones.Count - 1;
					for (int boneIndex = 0; boneIndex <= num3; boneIndex++)
					{
						long animationInputFileStreamPosition = theInputFileReader.BaseStream.Position;
						SourceMdlAnimation10 anAnimation = new SourceMdlAnimation10();
						int num4 = anAnimation.animationValueOffsets.Length - 1;
						for (int offsetIndex = 0; offsetIndex <= num4; offsetIndex++)
						{
							anAnimation.animationValueOffsets[offsetIndex] = theInputFileReader.ReadUInt16();
							if (anAnimation.animationValueOffsets[offsetIndex] > 0)
							{
								long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
								ReadAnimationValues(animationInputFileStreamPosition + anAnimation.animationValueOffsets[offsetIndex], aSequence.frameCount, anAnimation.theAnimationValues[offsetIndex]);
								animationValuesEndInputFileStreamPosition = theInputFileReader.BaseStream.Position;
								theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
							}
						}
						aSequence.theAnimations.Add(anAnimation);
						fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
					}
				}
				if (animationValuesEndInputFileStreamPosition > 0)
				{
					long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
					FileManager.Align(theInputFileReader, animationValuesEndInputFileStreamPosition - 1, 4);
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
				}
				fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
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
			long modelsEndInputFileStreamPosition = 0L;
			theMdlFileData.theBodyParts = new List<SourceMdlBodyPart10>();
			int num = theMdlFileData.bodyPartCount - 1;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				long bodyPartInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBodyPart10 aBodyPart = new SourceMdlBodyPart10();
				aBodyPart.name = theInputFileReader.ReadChars(64);
				aBodyPart.theName = new string(aBodyPart.name).Trim(new char[1]);
				aBodyPart.modelCount = theInputFileReader.ReadInt32();
				aBodyPart.@base = theInputFileReader.ReadInt32();
				aBodyPart.modelOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theBodyParts.Add(aBodyPart);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadModels(aBodyPart);
				if (bodyPartIndex == theMdlFileData.bodyPartCount - 1)
				{
					modelsEndInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			if (modelsEndInputFileStreamPosition > 0)
			{
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				FileManager.Align(theInputFileReader, modelsEndInputFileStreamPosition - 1, 4);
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
			theMdlFileData.theTextures = new List<SourceMdlTexture10>();
			int num = theMdlFileData.textureCount - 1;
			long fileOffsetEnd;
			for (int textureIndex = 0; textureIndex <= num; textureIndex++)
			{
				SourceMdlTexture10 aTexture = new SourceMdlTexture10();
				byte[] bytes = theInputFileReader.ReadBytes(64);
				aTexture.theFileName = CodePagesEncodingProvider.Instance.GetEncoding(0)!.GetString(bytes);
				aTexture.theFileName = aTexture.theFileName.Trim(new char[1]);
				aTexture.flags = theInputFileReader.ReadInt32();
				aTexture.width = theInputFileReader.ReadUInt32();
				aTexture.height = theInputFileReader.ReadUInt32();
				aTexture.dataOffset = theInputFileReader.ReadUInt32();
				theMdlFileData.theTextures.Add(aTexture);
				fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadTextureData(aTexture);
				fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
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
			theMdlFileData.theSkinFamilies = new List<List<short>>();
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
				theMdlFileData.theSkinFamilies.Add(aSkinFamily);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	public void ReadSequenceGroupMdlHeader()
	{
		theMdlFileData.id = theInputFileReader.ReadChars(4);
		theMdlFileData.theID = new string(theMdlFileData.id);
		theMdlFileData.version = theInputFileReader.ReadInt32();
		theMdlFileData.name = theInputFileReader.ReadChars(64);
		theMdlFileData.theModelName = new string(theMdlFileData.name).Trim(new char[1]);
		theMdlFileData.fileSize = theInputFileReader.ReadInt32();
		theMdlFileData.theActualFileSize = theInputFileReader.BaseStream.Length;
	}

	public void BuildBoneTransforms()
	{
		theMdlFileData.theBoneTransforms = new List<SourceBoneTransform10>();
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				SourceBoneTransform10 boneTransform = new SourceBoneTransform10();
				SourceMdlBone10 aBone = theMdlFileData.theBones[boneIndex];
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
					SourceBoneTransform10 parentBoneTransform = theMdlFileData.theBoneTransforms[parentBoneIndex];
					MathModule.R_ConcatTransforms(parentBoneTransform.matrixColumn0, parentBoneTransform.matrixColumn1, parentBoneTransform.matrixColumn2, parentBoneTransform.matrixColumn3, boneMatrixColumn0, boneMatrixColumn1, boneMatrixColumn2, boneMatrixColumn3, ref boneTransform.matrixColumn0, ref boneTransform.matrixColumn1, ref boneTransform.matrixColumn2, ref boneTransform.matrixColumn3);
				}
				theMdlFileData.theBoneTransforms.Add(boneTransform);
			}
		}
	}

	private void ReadEvents(SourceMdlSequenceDesc10 aSequence)
	{
		if (aSequence.eventCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aSequence.eventOffset, SeekOrigin.Begin);
			aSequence.theEvents = new List<SourceMdlEvent10>();
			int num = aSequence.eventCount - 1;
			for (int eventIndex = 0; eventIndex <= num; eventIndex++)
			{
				SourceMdlEvent10 anEvent = new SourceMdlEvent10();
				anEvent.frameIndex = theInputFileReader.ReadInt32();
				anEvent.eventIndex = theInputFileReader.ReadInt32();
				anEvent.eventType = theInputFileReader.ReadInt32();
				anEvent.options = theInputFileReader.ReadChars(64);
				anEvent.theOptions = new string(anEvent.options).Trim(new char[1]);
				aSequence.theEvents.Add(anEvent);
			}
		}
	}

	private void ReadPivots(SourceMdlSequenceDesc10 aSequence)
	{
		if (aSequence.pivotCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aSequence.pivotOffset, SeekOrigin.Begin);
			aSequence.thePivots = new List<SourceMdlPivot10>();
			int num = aSequence.pivotCount - 1;
			for (int pivotIndex = 0; pivotIndex <= num; pivotIndex++)
			{
				SourceMdlPivot10 aPivot = new SourceMdlPivot10();
				aPivot.point.x = theInputFileReader.ReadSingle();
				aPivot.point.y = theInputFileReader.ReadSingle();
				aPivot.point.z = theInputFileReader.ReadSingle();
				aPivot.pivotStart = theInputFileReader.ReadInt32();
				aPivot.pivotEnd = theInputFileReader.ReadInt32();
				aSequence.thePivots.Add(aPivot);
			}
		}
	}

	private void ReadAnimationValues(long animValuesInputFileStreamPosition, int frameCount, List<SourceMdlAnimationValue10> animValues)
	{
		theInputFileReader.BaseStream.Seek(animValuesInputFileStreamPosition, SeekOrigin.Begin);
		int frameCountRemainingToBeChecked = frameCount;
		checked
		{
			while (frameCountRemainingToBeChecked > 0)
			{
				SourceMdlAnimationValue10 animValue = new SourceMdlAnimationValue10();
				animValue.value = theInputFileReader.ReadInt16();
				byte currentTotal = animValue.total;
				if (currentTotal == 0 || animValue.valid == 0 || animValue.valid > currentTotal ||
					theInputFileReader.BaseStream.Position + animValue.valid * 2 > theMdlFileData.fileSize)
					throw new InvalidDataException("Invalid GoldSrc animation run.");
				frameCountRemainingToBeChecked -= currentTotal;
				animValues.Add(animValue);
				byte validCount = animValue.valid;
				int num = validCount;
				for (int i = 1; i <= num; i++)
				{
					SourceMdlAnimationValue10 animValue2 = new SourceMdlAnimationValue10();
					animValue2.value = theInputFileReader.ReadInt16();
					animValues.Add(animValue2);
				}
			}
		}
	}

	private void ReadModels(SourceMdlBodyPart10 aBodyPart)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(aBodyPart.modelOffset, SeekOrigin.Begin);
			aBodyPart.theModels = new List<SourceMdlModel10>();
			int num = aBodyPart.modelCount - 1;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				SourceMdlModel10 aModel = new SourceMdlModel10();
				aModel.name = theInputFileReader.ReadChars(64);
				aModel.theName = new string(aModel.name).Trim(new char[1]);
				aModel.type = theInputFileReader.ReadInt32();
				aModel.boundingRadius = theInputFileReader.ReadSingle();
				aModel.meshCount = theInputFileReader.ReadInt32();
				aModel.meshOffset = theInputFileReader.ReadInt32();
				aModel.vertexCount = theInputFileReader.ReadInt32();
				aModel.vertexBoneInfoOffset = theInputFileReader.ReadInt32();
				aModel.vertexOffset = theInputFileReader.ReadInt32();
				aModel.normalCount = theInputFileReader.ReadInt32();
				aModel.normalBoneInfoOffset = theInputFileReader.ReadInt32();
				aModel.normalOffset = theInputFileReader.ReadInt32();
				aModel.groupCount = theInputFileReader.ReadInt32();
				aModel.groupOffset = theInputFileReader.ReadInt32();
				aBodyPart.theModels.Add(aModel);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadModelVertexBoneInfos(aModel);
				ReadModelNormalBoneInfos(aModel);
				ReadModelVertexes(aModel);
				ReadModelNormals(aModel);
				ReadMeshes(aModel);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadModelVertexBoneInfos(SourceMdlModel10 aModel)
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

	private void ReadModelNormalBoneInfos(SourceMdlModel10 aModel)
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

	private void ReadModelVertexes(SourceMdlModel10 aModel)
	{
		if (aModel.vertexCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aModel.vertexOffset, SeekOrigin.Begin);
			aModel.theVertexes = new List<SourceVector>();
			int num = aModel.vertexCount - 1;
			for (int vertexIndex = 0; vertexIndex <= num; vertexIndex++)
			{
				SourceVector vertex = new SourceVector();
				vertex.x = theInputFileReader.ReadSingle();
				vertex.y = theInputFileReader.ReadSingle();
				vertex.z = theInputFileReader.ReadSingle();
				aModel.theVertexes.Add(vertex);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadModelNormals(SourceMdlModel10 aModel)
	{
		if (aModel.normalCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aModel.normalOffset, SeekOrigin.Begin);
			aModel.theNormals = new List<SourceVector>();
			int num = aModel.normalCount - 1;
			for (int normalIndex = 0; normalIndex <= num; normalIndex++)
			{
				SourceVector normal = new SourceVector();
				normal.x = theInputFileReader.ReadSingle();
				normal.y = theInputFileReader.ReadSingle();
				normal.z = theInputFileReader.ReadSingle();
				aModel.theNormals.Add(normal);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadMeshes(SourceMdlModel10 aModel)
	{
		if (aModel.meshCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aModel.meshOffset, SeekOrigin.Begin);
			aModel.theMeshes = new List<SourceMdlMesh10>();
			int num = aModel.meshCount - 1;
			long fileOffsetEnd = default;
			for (int meshIndex = 0; meshIndex <= num; meshIndex++)
			{
				SourceMdlMesh10 aMesh = new SourceMdlMesh10();
				aMesh.faceCount = theInputFileReader.ReadInt32();
				aMesh.faceOffset = theInputFileReader.ReadInt32();
				aMesh.skinref = theInputFileReader.ReadInt32();
				aMesh.normalCount = theInputFileReader.ReadInt32();
				aMesh.normalOffset = theInputFileReader.ReadInt32();
				aModel.theMeshes.Add(aMesh);
				fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadFaces(aMesh);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadFaces(SourceMdlMesh10 aMesh)
	{
		if (aMesh.faceCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(aMesh.faceOffset, SeekOrigin.Begin);
			aMesh.theStripsAndFans = new List<SourceMeshTriangleStripOrFan10>();
			while (true)
			{
				SourceMeshTriangleStripOrFan10 aStripOrFan = new SourceMeshTriangleStripOrFan10();
				short listCount = theInputFileReader.ReadInt16();
				if (listCount == 0)
				{
					break;
				}
				aStripOrFan.theVertexInfos = new List<SourceMdlVertexInfo10>();
				if (listCount < 0)
				{
					aStripOrFan.theFacesAreStoredAsTriangleStrips = false;
				}
				else
				{
					aStripOrFan.theFacesAreStoredAsTriangleStrips = true;
				}
				listCount = Math.Abs(listCount);
				int num = listCount - 1;
				for (int listIndex = 0; listIndex <= num; listIndex++)
				{
					SourceMdlVertexInfo10 vertexAndNormalIndexInfo = new SourceMdlVertexInfo10();
					vertexAndNormalIndexInfo.vertexIndex = theInputFileReader.ReadUInt16();
					vertexAndNormalIndexInfo.normalIndex = theInputFileReader.ReadUInt16();
					vertexAndNormalIndexInfo.s = theInputFileReader.ReadInt16();
					vertexAndNormalIndexInfo.t = theInputFileReader.ReadInt16();
					aStripOrFan.theVertexInfos.Add(vertexAndNormalIndexInfo);
				}
				aMesh.theStripsAndFans.Add(aStripOrFan);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadTextureData(SourceMdlTexture10 aTexture)
	{
		checked
		{
			long end = Math.Min(theMdlFileData.fileSize, theInputFileReader.BaseStream.Length);
			long available = end - aTexture.dataOffset - 768;
			ulong pixels = (ulong)aTexture.width * aTexture.height;
			if (theMdlFileData.textureDataOffset < 244 || aTexture.dataOffset < theMdlFileData.textureDataOffset ||
				available < 0 || pixels == 0 || pixels > (ulong)available)
				throw new InvalidDataException("GoldSrc pixels or palette outside the declared texture data.");
			theInputFileReader.BaseStream.Position = aTexture.dataOffset;
			int count = (int)pixels + 768;
			aTexture.theData = new List<byte>(count);
			for (int i = 0; i < count; i++) aTexture.theData.Add(theInputFileReader.ReadByte());
		}
	}
}
