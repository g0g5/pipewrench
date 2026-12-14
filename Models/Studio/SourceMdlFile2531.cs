#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFile2531
{
	protected BinaryReader theInputFileReader;

	protected SourceMdlFileData2531 theMdlFileData;

	public SourceMdlFile2531(BinaryReader mdlFileReader, SourceMdlFileData2531 mdlFileData)
	{
		theInputFileReader = mdlFileReader;
		theMdlFileData = mdlFileData;
	}

	public void ReadMdlHeader()
	{
		theMdlFileData.id = theInputFileReader.ReadChars(theMdlFileData.id.Length);
		theMdlFileData.theID = new string(theMdlFileData.id);
		theMdlFileData.version = theInputFileReader.ReadInt32();
		theMdlFileData.checksum = theInputFileReader.ReadInt32();
		theMdlFileData.name = theInputFileReader.ReadChars(theMdlFileData.name.Length);
		theMdlFileData.theModelName = new string(theMdlFileData.name).Trim(new char[1]);
		theMdlFileData.fileSize = theInputFileReader.ReadInt32();
		theMdlFileData.theActualFileSize = theInputFileReader.BaseStream.Length;
		theMdlFileData.eyePosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.eyePosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.eyePosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.illuminationPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.illuminationPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.illuminationPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.unknown01 = theInputFileReader.ReadSingle();
		theMdlFileData.unknown02 = theInputFileReader.ReadSingle();
		theMdlFileData.unknown03 = theInputFileReader.ReadSingle();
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
		theMdlFileData.unknown04 = theInputFileReader.ReadInt32();
		theMdlFileData.unknown05 = theInputFileReader.ReadInt32();
		theMdlFileData.boneCount = theInputFileReader.ReadInt32();
		theMdlFileData.boneOffset = theInputFileReader.ReadInt32();
		theMdlFileData.boneControllerCount = theInputFileReader.ReadInt32();
		theMdlFileData.boneControllerOffset = theInputFileReader.ReadInt32();
		theMdlFileData.hitBoxSetCount = theInputFileReader.ReadInt32();
		theMdlFileData.hitBoxSetOffset = theInputFileReader.ReadInt32();
		theMdlFileData.localAnimationCount = theInputFileReader.ReadInt32();
		theMdlFileData.localAnimationOffset = theInputFileReader.ReadInt32();
		theMdlFileData.localSequenceCount = theInputFileReader.ReadInt32();
		theMdlFileData.localSequenceOffset = theInputFileReader.ReadInt32();
		theMdlFileData.sequencesIndexedFlag = theInputFileReader.ReadInt32();
		theMdlFileData.sequenceGroupCount = theInputFileReader.ReadInt32();
		theMdlFileData.sequenceGroupOffset = theInputFileReader.ReadInt32();
		theMdlFileData.textureCount = theInputFileReader.ReadInt32();
		theMdlFileData.textureOffset = theInputFileReader.ReadInt32();
		theMdlFileData.texturePathCount = theInputFileReader.ReadInt32();
		theMdlFileData.texturePathOffset = theInputFileReader.ReadInt32();
		theMdlFileData.skinReferenceCount = theInputFileReader.ReadInt32();
		theMdlFileData.skinFamilyCount = theInputFileReader.ReadInt32();
		theMdlFileData.skinOffset = theInputFileReader.ReadInt32();
		theMdlFileData.bodyPartCount = theInputFileReader.ReadInt32();
		theMdlFileData.bodyPartOffset = theInputFileReader.ReadInt32();
		theMdlFileData.localAttachmentCount = theInputFileReader.ReadInt32();
		theMdlFileData.localAttachmentOffset = theInputFileReader.ReadInt32();
		theMdlFileData.transitionCount = theInputFileReader.ReadInt32();
		theMdlFileData.transitionOffset = theInputFileReader.ReadInt32();
		theMdlFileData.flexDescCount = theInputFileReader.ReadInt32();
		theMdlFileData.flexDescOffset = theInputFileReader.ReadInt32();
		theMdlFileData.flexControllerCount = theInputFileReader.ReadInt32();
		theMdlFileData.flexControllerOffset = theInputFileReader.ReadInt32();
		theMdlFileData.flexRuleCount = theInputFileReader.ReadInt32();
		theMdlFileData.flexRuleOffset = theInputFileReader.ReadInt32();
		theMdlFileData.ikChainCount = theInputFileReader.ReadInt32();
		theMdlFileData.ikChainOffset = theInputFileReader.ReadInt32();
		theMdlFileData.mouthCount = theInputFileReader.ReadInt32();
		theMdlFileData.mouthOffset = theInputFileReader.ReadInt32();
		theMdlFileData.localPoseParamaterCount = theInputFileReader.ReadInt32();
		theMdlFileData.localPoseParameterOffset = theInputFileReader.ReadInt32();
		theMdlFileData.surfacePropOffset = theInputFileReader.ReadInt32();
		theMdlFileData.unknownCount = theInputFileReader.ReadInt32();
		theMdlFileData.unknownOffset = theInputFileReader.ReadInt32();
		theMdlFileData.includeModelCount = theInputFileReader.ReadInt32();
		theMdlFileData.includeModelOffset = theInputFileReader.ReadInt32();
		theMdlFileData.unknown06 = theInputFileReader.ReadInt32();
		theMdlFileData.unknown07 = theInputFileReader.ReadInt32();
		theMdlFileData.unknown08 = theInputFileReader.ReadInt32();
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
			theMdlFileData.theBones = new List<SourceMdlBone2531>();
			int num = theMdlFileData.boneCount - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				long boneInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBone2531 aBone = new SourceMdlBone2531();
				aBone.nameOffset = theInputFileReader.ReadInt32();
				aBone.parentBoneIndex = theInputFileReader.ReadInt32();
				int num2 = aBone.boneControllerIndex.Length - 1;
				for (int boneControllerIndexIndex = 0; boneControllerIndexIndex <= num2; boneControllerIndexIndex++)
				{
					aBone.boneControllerIndex[boneControllerIndexIndex] = theInputFileReader.ReadInt32();
				}
				aBone.position.x = theInputFileReader.ReadSingle();
				aBone.position.y = theInputFileReader.ReadSingle();
				aBone.position.z = theInputFileReader.ReadSingle();
				aBone.rotation.x = theInputFileReader.ReadSingle();
				aBone.rotation.y = theInputFileReader.ReadSingle();
				aBone.rotation.z = theInputFileReader.ReadSingle();
				aBone.rotation.w = theInputFileReader.ReadSingle();
				aBone.positionScale.x = theInputFileReader.ReadSingle();
				aBone.positionScale.y = theInputFileReader.ReadSingle();
				aBone.positionScale.z = theInputFileReader.ReadSingle();
				aBone.rotationScale.x = theInputFileReader.ReadSingle();
				aBone.rotationScale.y = theInputFileReader.ReadSingle();
				aBone.rotationScale.z = theInputFileReader.ReadSingle();
				aBone.rotationScale.w = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn0.x = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn1.x = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn2.x = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn3.x = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn0.y = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn1.y = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn2.y = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn3.y = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn0.z = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn1.z = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn2.z = theInputFileReader.ReadSingle();
				aBone.poseToBoneColumn3.z = theInputFileReader.ReadSingle();
				aBone.flags = theInputFileReader.ReadInt32();
				aBone.proceduralRuleType = theInputFileReader.ReadInt32();
				aBone.proceduralRuleOffset = theInputFileReader.ReadInt32();
				aBone.physicsBoneIndex = theInputFileReader.ReadInt32();
				aBone.surfacePropNameOffset = theInputFileReader.ReadInt32();
				aBone.contents = theInputFileReader.ReadInt32();
				theMdlFileData.theBones.Add(aBone);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aBone.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(boneInputFileStreamPosition + aBone.nameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aBone.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else if (aBone.theName == null)
				{
					aBone.theName = "";
				}
				theMdlFileData.theBoneNameToBoneIndexMap.Add(aBone.theName, boneIndex);
				if (aBone.proceduralRuleOffset != 0)
				{
					if (aBone.proceduralRuleType == 1)
					{
						ReadAxisInterpBone(boneInputFileStreamPosition, aBone);
					}
					else if (aBone.proceduralRuleType == 2)
					{
						theMdlFileData.theProceduralBonesCommandIsUsed = true;
						ReadQuatInterpBone(boneInputFileStreamPosition, aBone);
					}
					else if (aBone.proceduralRuleType == 5)
					{
					}
				}
				if (aBone.surfacePropNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(boneInputFileStreamPosition + aBone.surfacePropNameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aBone.theSurfacePropName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aBone.theSurfacePropName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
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
			theMdlFileData.theBoneControllers = new List<SourceMdlBoneController2531>();
			int num = theMdlFileData.boneControllerCount - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlBoneController2531 aBoneController = new SourceMdlBoneController2531();
				aBoneController.boneIndex = theInputFileReader.ReadInt32();
				aBoneController.type = theInputFileReader.ReadInt32();
				aBoneController.startAngleDegrees = theInputFileReader.ReadSingle();
				aBoneController.endAngleDegrees = theInputFileReader.ReadSingle();
				aBoneController.restIndex = theInputFileReader.ReadInt32();
				aBoneController.inputField = theInputFileReader.ReadInt32();
				int num2 = aBoneController.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aBoneController.unused[x] = theInputFileReader.ReadInt32();
				}
				theMdlFileData.theBoneControllers.Add(aBoneController);
			}
		}
	}

	public void ReadAttachments()
	{
		if (theMdlFileData.localAttachmentCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.localAttachmentOffset, SeekOrigin.Begin);
			theMdlFileData.theAttachments = new List<SourceMdlAttachment2531>();
			int num = theMdlFileData.localAttachmentCount - 1;
			for (int attachmentIndex = 0; attachmentIndex <= num; attachmentIndex++)
			{
				long attachmentInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAttachment2531 anAttachment = new SourceMdlAttachment2531();
				anAttachment.nameOffset = theInputFileReader.ReadInt32();
				anAttachment.type = theInputFileReader.ReadInt32();
				anAttachment.boneIndex = theInputFileReader.ReadInt32();
				anAttachment.cXX = theInputFileReader.ReadSingle();
				anAttachment.unused01 = theInputFileReader.ReadSingle();
				anAttachment.unused02 = theInputFileReader.ReadSingle();
				anAttachment.posX = theInputFileReader.ReadSingle();
				anAttachment.cYX = theInputFileReader.ReadSingle();
				anAttachment.unused03 = theInputFileReader.ReadSingle();
				anAttachment.unused04 = theInputFileReader.ReadSingle();
				anAttachment.posY = theInputFileReader.ReadSingle();
				anAttachment.cZX = theInputFileReader.ReadSingle();
				anAttachment.cZY = theInputFileReader.ReadSingle();
				anAttachment.cZZ = theInputFileReader.ReadSingle();
				anAttachment.posZ = theInputFileReader.ReadSingle();
				theMdlFileData.theAttachments.Add(anAttachment);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anAttachment.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(attachmentInputFileStreamPosition + anAttachment.nameOffset, SeekOrigin.Begin);
					anAttachment.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else if (anAttachment.theName == null)
				{
					anAttachment.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadHitboxSets()
	{
		if (theMdlFileData.hitBoxSetCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.hitBoxSetOffset, SeekOrigin.Begin);
			theMdlFileData.theHitboxSets = new List<SourceMdlHitboxSet2531>();
			int num = theMdlFileData.hitBoxSetCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long hitboxSetInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlHitboxSet2531 aHitboxSet = new SourceMdlHitboxSet2531();
				aHitboxSet.nameOffset = theInputFileReader.ReadInt32();
				aHitboxSet.hitboxCount = theInputFileReader.ReadInt32();
				aHitboxSet.hitboxOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theHitboxSets.Add(aHitboxSet);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aHitboxSet.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(hitboxSetInputFileStreamPosition + aHitboxSet.nameOffset, SeekOrigin.Begin);
					aHitboxSet.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					aHitboxSet.theName = "";
				}
				ReadHitboxes(hitboxSetInputFileStreamPosition + aHitboxSet.hitboxOffset, aHitboxSet);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadSequences()
	{
		if (theMdlFileData.localSequenceCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.localSequenceOffset, SeekOrigin.Begin);
			theMdlFileData.theSequences = new List<SourceMdlSequenceDesc2531>();
			int num = theMdlFileData.localSequenceCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long seqInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlSequenceDesc2531 aSequence = new SourceMdlSequenceDesc2531();
				aSequence.nameOffset = theInputFileReader.ReadInt32();
				aSequence.activityNameOffset = theInputFileReader.ReadInt32();
				aSequence.flags = theInputFileReader.ReadInt32();
				aSequence.activityId = theInputFileReader.ReadInt32();
				aSequence.activityWeight = theInputFileReader.ReadInt32();
				aSequence.eventCount = theInputFileReader.ReadInt32();
				aSequence.eventOffset = theInputFileReader.ReadInt32();
				aSequence.bbMin.x = theInputFileReader.ReadSingle();
				aSequence.bbMin.y = theInputFileReader.ReadSingle();
				aSequence.bbMin.z = theInputFileReader.ReadSingle();
				aSequence.bbMax.x = theInputFileReader.ReadSingle();
				aSequence.bbMax.y = theInputFileReader.ReadSingle();
				aSequence.bbMax.z = theInputFileReader.ReadSingle();
				aSequence.blendCount = theInputFileReader.ReadInt32();
				if ((uint)aSequence.blendCount > theInputFileReader.BaseStream.Length)
					throw new InvalidDataException("Invalid animation blend count.");
				int num2 = SourceModule2531.MAXSTUDIOBLENDS - 1;
				for (int rowIndex = 0; rowIndex <= num2; rowIndex++)
				{
					int num3 = SourceModule2531.MAXSTUDIOBLENDS - 1;
					for (int columnIndex = 0; columnIndex <= num3; columnIndex++)
					{
						aSequence.anim[rowIndex][columnIndex] = theInputFileReader.ReadInt16();
					}
				}
				aSequence.movementIndex = theInputFileReader.ReadInt32();
				aSequence.groupSize[0] = theInputFileReader.ReadInt32();
				aSequence.groupSize[1] = theInputFileReader.ReadInt32();
				aSequence.paramIndex[0] = theInputFileReader.ReadInt32();
				aSequence.paramIndex[1] = theInputFileReader.ReadInt32();
				aSequence.paramStart[0] = theInputFileReader.ReadSingle();
				aSequence.paramStart[1] = theInputFileReader.ReadSingle();
				aSequence.paramEnd[0] = theInputFileReader.ReadSingle();
				aSequence.paramEnd[1] = theInputFileReader.ReadSingle();
				aSequence.paramParent = theInputFileReader.ReadInt32();
				aSequence.sequenceGroup = theInputFileReader.ReadInt32();
				aSequence.test = theInputFileReader.ReadSingle();
				aSequence.fadeInTime = theInputFileReader.ReadSingle();
				aSequence.fadeOutTime = theInputFileReader.ReadSingle();
				aSequence.localEntryNodeIndex = theInputFileReader.ReadInt32();
				aSequence.localExitNodeIndex = theInputFileReader.ReadInt32();
				aSequence.nodeFlags = theInputFileReader.ReadInt32();
				aSequence.entryPhase = theInputFileReader.ReadSingle();
				aSequence.exitPhase = theInputFileReader.ReadSingle();
				aSequence.lastFrame = theInputFileReader.ReadSingle();
				aSequence.nextSeq = theInputFileReader.ReadInt32();
				aSequence.pose = theInputFileReader.ReadInt32();
				aSequence.ikRuleCount = theInputFileReader.ReadInt32();
				aSequence.autoLayerCount = theInputFileReader.ReadInt32();
				aSequence.autoLayerOffset = theInputFileReader.ReadInt32();
				aSequence.unknown01 = theInputFileReader.ReadInt32();
				int num4 = aSequence.test02.Length - 1;
				for (int x = 0; x <= num4; x++)
				{
					aSequence.test02[x] = theInputFileReader.ReadSingle();
				}
				aSequence.test03 = theInputFileReader.ReadInt32();
				aSequence.ikLockCount = theInputFileReader.ReadInt32();
				aSequence.ikLockOffset = theInputFileReader.ReadInt32();
				aSequence.keyValueSize = theInputFileReader.ReadInt32();
				aSequence.keyValueOffset = theInputFileReader.ReadInt32();
				aSequence.unknown02 = theInputFileReader.ReadSingle();
				aSequence.unknown03 = theInputFileReader.ReadSingle();
				int num5 = aSequence.unknown04.Length - 1;
				for (int j = 0; j <= num5; j++)
				{
					aSequence.unknown04[j] = theInputFileReader.ReadInt32();
				}
				int num6 = aSequence.unknown05.Length - 1;
				for (int k = 0; k <= num6; k++)
				{
					aSequence.unknown05[k] = theInputFileReader.ReadSingle();
				}
				theMdlFileData.theSequences.Add(aSequence);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aSequence.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSequence.nameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aSequence.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aSequence.theName = "";
				}
				if (aSequence.activityNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSequence.activityNameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aSequence.theActivityName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aSequence.theActivityName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadLocalAnimationDescs()
	{
		if (theMdlFileData.localAnimationCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.localAnimationOffset, SeekOrigin.Begin);
			theMdlFileData.theAnimationDescs = new List<SourceMdlAnimationDesc2531>();
			int num = theMdlFileData.localAnimationCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long animationDescInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAnimationDesc2531 anAnimationDesc = new SourceMdlAnimationDesc2531();
				anAnimationDesc.nameOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.fps = theInputFileReader.ReadSingle();
				anAnimationDesc.flags = theInputFileReader.ReadInt32();
				anAnimationDesc.frameCount = theInputFileReader.ReadInt32();
				anAnimationDesc.movementCount = theInputFileReader.ReadInt32();
				anAnimationDesc.movementOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.bbMin.x = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMin.y = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMin.z = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMax.x = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMax.y = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMax.z = theInputFileReader.ReadSingle();
				anAnimationDesc.animOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.ikRuleCount = theInputFileReader.ReadInt32();
				anAnimationDesc.ikRuleOffset = theInputFileReader.ReadInt32();
				int num2 = anAnimationDesc.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					anAnimationDesc.unused[x] = theInputFileReader.ReadInt32();
				}
				theMdlFileData.theAnimationDescs.Add(anAnimationDesc);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anAnimationDesc.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(animationDescInputFileStreamPosition + anAnimationDesc.nameOffset, SeekOrigin.Begin);
					anAnimationDesc.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					if (Operators.CompareString(Conversions.ToString(anAnimationDesc.theName[0]), "@", TextCompare: false) == 0)
					{
						anAnimationDesc.theName = anAnimationDesc.theName.Remove(0, 1);
					}
				}
				else
				{
					anAnimationDesc.theName = "";
				}
				ReadAnimations(animationDescInputFileStreamPosition, anAnimationDesc);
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
			theMdlFileData.theTextures = new List<SourceMdlTexture2531>();
			int num = theMdlFileData.textureCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long textureInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlTexture2531 aTexture = new SourceMdlTexture2531();
				aTexture.fileNameOffset = theInputFileReader.ReadInt32();
				aTexture.flags = theInputFileReader.ReadInt32();
				aTexture.width = theInputFileReader.ReadSingle();
				aTexture.height = theInputFileReader.ReadSingle();
				aTexture.unknown = theInputFileReader.ReadSingle();
				theMdlFileData.theTextures.Add(aTexture);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aTexture.fileNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(textureInputFileStreamPosition + aTexture.fileNameOffset, SeekOrigin.Begin);
					aTexture.theFileName = FileManager.ReadNullTerminatedString(theInputFileReader);
					aTexture.theFileName = FileManager.GetNormalizedPathFileName(aTexture.theFileName);
				}
				else
				{
					aTexture.theFileName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadTexturePaths()
	{
		if (theMdlFileData.texturePathCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.texturePathOffset, SeekOrigin.Begin);
			theMdlFileData.theTexturePaths = new List<string>();
			int num = theMdlFileData.texturePathCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long texturePathInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				int texturePathOffset = theInputFileReader.ReadInt32();
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				string aTexturePath;
				if (texturePathOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(texturePathOffset, SeekOrigin.Begin);
					aTexturePath = FileManager.ReadNullTerminatedString(theInputFileReader);
					aTexturePath = FileManager.GetNormalizedPathFileName(aTexturePath);
				}
				else
				{
					aTexturePath = "";
				}
				theMdlFileData.theTexturePaths.Add(aTexturePath);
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
			theMdlFileData.theSkinFamilies = new List<List<short>>();
			int num = theMdlFileData.skinFamilyCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long skinFamilyInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				List<short> aSkinFamily = new List<short>();
				int num2 = theMdlFileData.skinReferenceCount - 1;
				for (int j = 0; j <= num2; j++)
				{
					short aSkinRef = theInputFileReader.ReadInt16();
					aSkinFamily.Add(aSkinRef);
				}
				theMdlFileData.theSkinFamilies.Add(aSkinFamily);
			}
		}
	}

	public void ReadIncludeModels()
	{
		if (theMdlFileData.includeModelCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.includeModelOffset, SeekOrigin.Begin);
			theMdlFileData.theIncludeModels = new List<SourceMdlIncludeModel2531>();
			int num = theMdlFileData.includeModelCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long includeModelInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlIncludeModel2531 anIncludeModel = new SourceMdlIncludeModel2531();
				anIncludeModel.fileNameOffset = theInputFileReader.ReadInt32();
				int num2 = anIncludeModel.unknown.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					anIncludeModel.unknown[x] = theInputFileReader.ReadInt32();
				}
				theMdlFileData.theIncludeModels.Add(anIncludeModel);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anIncludeModel.fileNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(includeModelInputFileStreamPosition + anIncludeModel.fileNameOffset, SeekOrigin.Begin);
					anIncludeModel.theFileName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					anIncludeModel.theFileName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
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
			theMdlFileData.theBodyParts = new List<SourceMdlBodyPart2531>();
			int num = theMdlFileData.bodyPartCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long bodyPartInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBodyPart2531 aBodyPart = new SourceMdlBodyPart2531();
				aBodyPart.nameOffset = theInputFileReader.ReadInt32();
				aBodyPart.modelCount = theInputFileReader.ReadInt32();
				aBodyPart.@base = theInputFileReader.ReadInt32();
				aBodyPart.modelOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theBodyParts.Add(aBodyPart);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aBodyPart.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(bodyPartInputFileStreamPosition + aBodyPart.nameOffset, SeekOrigin.Begin);
					aBodyPart.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					aBodyPart.theName = "";
				}
				ReadModels(bodyPartInputFileStreamPosition, aBodyPart);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadFlexDescs()
	{
		if (theMdlFileData.flexDescCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.flexDescOffset, SeekOrigin.Begin);
		theMdlFileData.theFlexDescs = new List<SourceMdlFlexDesc>();
		checked
		{
			int num = theMdlFileData.flexDescCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long flexDescInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlFlexDesc aFlexDesc = new SourceMdlFlexDesc();
				aFlexDesc.nameOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theFlexDescs.Add(aFlexDesc);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aFlexDesc.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(flexDescInputFileStreamPosition + aFlexDesc.nameOffset, SeekOrigin.Begin);
					aFlexDesc.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					aFlexDesc.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadFlexControllers()
	{
		if (theMdlFileData.flexControllerCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.flexControllerOffset, SeekOrigin.Begin);
		theMdlFileData.theFlexControllers = new List<SourceMdlFlexController>();
		checked
		{
			int num = theMdlFileData.flexControllerCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long flexControllerInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlFlexController aFlexController = new SourceMdlFlexController();
				aFlexController.typeOffset = theInputFileReader.ReadInt32();
				aFlexController.nameOffset = theInputFileReader.ReadInt32();
				aFlexController.localToGlobal = theInputFileReader.ReadInt32();
				aFlexController.min = theInputFileReader.ReadSingle();
				aFlexController.max = theInputFileReader.ReadSingle();
				theMdlFileData.theFlexControllers.Add(aFlexController);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aFlexController.typeOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(flexControllerInputFileStreamPosition + aFlexController.typeOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aFlexController.theType = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aFlexController.theType = "";
				}
				if (aFlexController.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(flexControllerInputFileStreamPosition + aFlexController.nameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aFlexController.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aFlexController.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			if (theMdlFileData.theFlexControllers.Count > 0)
			{
				theMdlFileData.theModelCommandIsUsed = true;
			}
		}
	}

	public void ReadFlexRules()
	{
		if (theMdlFileData.flexRuleCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.flexRuleOffset, SeekOrigin.Begin);
		theMdlFileData.theFlexRules = new List<SourceMdlFlexRule>();
		checked
		{
			int num = theMdlFileData.flexRuleCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long flexRuleInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlFlexRule aFlexRule = new SourceMdlFlexRule();
				aFlexRule.flexIndex = theInputFileReader.ReadInt32();
				aFlexRule.opCount = theInputFileReader.ReadInt32();
				aFlexRule.opOffset = theInputFileReader.ReadInt32();
				theMdlFileData.theFlexRules.Add(aFlexRule);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theMdlFileData.theFlexDescs[aFlexRule.flexIndex].theDescIsUsedByFlexRule = true;
				if (aFlexRule.opCount > 0 && aFlexRule.opOffset != 0)
				{
					ReadFlexOps(flexRuleInputFileStreamPosition, aFlexRule);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			if (theMdlFileData.theFlexRules.Count > 0)
			{
				theMdlFileData.theModelCommandIsUsed = true;
			}
		}
	}

	public void ReadPoseParamDescs()
	{
		if (theMdlFileData.localPoseParamaterCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.localPoseParameterOffset, SeekOrigin.Begin);
			theMdlFileData.thePoseParamDescs = new List<SourceMdlPoseParamDesc2531>();
			int num = theMdlFileData.localPoseParamaterCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long poseInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlPoseParamDesc2531 aPoseParamDesc = new SourceMdlPoseParamDesc2531();
				aPoseParamDesc.nameOffset = theInputFileReader.ReadInt32();
				aPoseParamDesc.flags = theInputFileReader.ReadInt32();
				aPoseParamDesc.startingValue = theInputFileReader.ReadSingle();
				aPoseParamDesc.endingValue = theInputFileReader.ReadSingle();
				aPoseParamDesc.loopingRange = theInputFileReader.ReadSingle();
				theMdlFileData.thePoseParamDescs.Add(aPoseParamDesc);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aPoseParamDesc.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(poseInputFileStreamPosition + aPoseParamDesc.nameOffset, SeekOrigin.Begin);
					aPoseParamDesc.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					aPoseParamDesc.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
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
			theMdlFileData.theSequenceGroups = new List<SourceMdlSequenceGroup2531>();
			int num = theMdlFileData.sequenceGroupCount - 1;
			for (int sequenceGroupIndex = 0; sequenceGroupIndex <= num; sequenceGroupIndex++)
			{
				SourceMdlSequenceGroup2531 aSequenceGroup = new SourceMdlSequenceGroup2531();
				int num2 = aSequenceGroup.unknown.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aSequenceGroup.unknown[x] = theInputFileReader.ReadInt32();
				}
				theMdlFileData.theSequenceGroups.Add(aSequenceGroup);
			}
		}
	}

	public void ReadSurfaceProp()
	{
		if (theMdlFileData.surfacePropOffset > 0)
		{
			try
			{
				theInputFileReader.BaseStream.Seek(theMdlFileData.surfacePropOffset, SeekOrigin.Begin);
				theMdlFileData.theSurfacePropName = FileManager.ReadNullTerminatedString(theInputFileReader);
				return;
			}
			catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
			{
				return;
			}
		}
		theMdlFileData.theSurfacePropName = "";
	}

	public void CreateFlexFrameList()
	{
		theMdlFileData.theFlexFrames = new List<FlexFrame2531>();
		FlexFrame2531 aFlexFrame = new FlexFrame2531();
		theMdlFileData.theFlexFrames.Add(aFlexFrame);
		if (theMdlFileData.theFlexDescs == null || theMdlFileData.theFlexDescs.Count <= 0)
		{
			return;
		}
		List<List<FlexFrame2531>> flexDescToFlexFrames = new List<List<FlexFrame2531>>();
		checked
		{
			int num = theMdlFileData.theFlexDescs.Count - 1;
			for (int x = 0; x <= num; x++)
			{
				List<FlexFrame2531> flexFrameList = new List<FlexFrame2531>();
				flexDescToFlexFrames.Add(flexFrameList);
			}
			int num2 = theMdlFileData.theBodyParts.Count - 1;
			for (int bodyPartIndex = 0; bodyPartIndex <= num2; bodyPartIndex++)
			{
				SourceMdlBodyPart2531 aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
				if (aBodyPart.theModels == null || aBodyPart.theModels.Count <= 0)
				{
					continue;
				}
				int num3 = aBodyPart.theModels.Count - 1;
				for (int modelIndex = 0; modelIndex <= num3; modelIndex++)
				{
					SourceMdlModel2531 aModel = aBodyPart.theModels[modelIndex];
					if (aModel.theMeshes == null || aModel.theMeshes.Count <= 0)
					{
						continue;
					}
					int num4 = aModel.theMeshes.Count - 1;
					for (int meshIndex = 0; meshIndex <= num4; meshIndex++)
					{
						SourceMdlMesh2531 aMesh = aModel.theMeshes[meshIndex];
						int meshVertexIndexStart = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].theMeshes[meshIndex].vertexIndexStart;
						if (aMesh.theFlexes == null || aMesh.theFlexes.Count <= 0)
						{
							continue;
						}
						int num5 = aMesh.theFlexes.Count - 1;
						for (int flexIndex = 0; flexIndex <= num5; flexIndex++)
						{
							SourceMdlFlex2531 aFlex = aMesh.theFlexes[flexIndex];
							aFlexFrame = null;
							if (flexDescToFlexFrames[aFlex.flexDescIndex] != null)
							{
								int num6 = flexDescToFlexFrames[aFlex.flexDescIndex].Count - 1;
								for (int i = 0; i <= num6; i++)
								{
									FlexFrame2531 searchedFlexFrame = flexDescToFlexFrames[aFlex.flexDescIndex][i];
									if (searchedFlexFrame.flexes[0].target0 == aFlex.target0 && searchedFlexFrame.flexes[0].target1 == aFlex.target1 && searchedFlexFrame.flexes[0].target2 == aFlex.target2 && searchedFlexFrame.flexes[0].target3 == aFlex.target3)
									{
										aFlexFrame = searchedFlexFrame;
										break;
									}
								}
							}
							if (aFlexFrame == null)
							{
								aFlexFrame = new FlexFrame2531();
								theMdlFileData.theFlexFrames.Add(aFlexFrame);
								aFlexFrame.bodyAndMeshVertexIndexStarts = new List<int>();
								aFlexFrame.flexes = new List<SourceMdlFlex2531>();
								aFlexFrame.flexName = theMdlFileData.theFlexDescs[aFlex.flexDescIndex].theName;
								aFlexFrame.flexDescription = aFlexFrame.flexName;
								aFlexFrame.flexHasPartner = false;
								theMdlFileData.theFlexDescs[aFlex.flexDescIndex].theDescIsUsedByFlex = true;
								flexDescToFlexFrames[aFlex.flexDescIndex].Add(aFlexFrame);
							}
							aFlexFrame.bodyAndMeshVertexIndexStarts.Add(meshVertexIndexStart);
							aFlexFrame.flexes.Add(aFlex);
						}
					}
				}
			}
		}
	}

	private void ReadAxisInterpBone(long boneInputFileStreamPosition, SourceMdlBone2531 aBone)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(boneInputFileStreamPosition + aBone.proceduralRuleOffset, SeekOrigin.Begin);
			long axisInterpBoneInputFileStreamPosition = theInputFileReader.BaseStream.Position;
			aBone.theAxisInterpBone = new SourceMdlAxisInterpBone2531();
			aBone.theAxisInterpBone.controlBoneIndex = theInputFileReader.ReadInt32();
			aBone.theAxisInterpBone.axis = theInputFileReader.ReadInt32();
			int num = aBone.theAxisInterpBone.pos.Length - 1;
			for (int x = 0; x <= num; x++)
			{
				aBone.theAxisInterpBone.pos[x].x = theInputFileReader.ReadSingle();
				aBone.theAxisInterpBone.pos[x].y = theInputFileReader.ReadSingle();
				aBone.theAxisInterpBone.pos[x].z = theInputFileReader.ReadSingle();
			}
			int num2 = aBone.theAxisInterpBone.quat.Length - 1;
			for (int i = 0; i <= num2; i++)
			{
				aBone.theAxisInterpBone.quat[i].x = theInputFileReader.ReadSingle();
				aBone.theAxisInterpBone.quat[i].y = theInputFileReader.ReadSingle();
				aBone.theAxisInterpBone.quat[i].z = theInputFileReader.ReadSingle();
				aBone.theAxisInterpBone.quat[i].z = theInputFileReader.ReadSingle();
			}
		}
	}

	private void ReadQuatInterpBone(long boneInputFileStreamPosition, SourceMdlBone2531 aBone)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(boneInputFileStreamPosition + aBone.proceduralRuleOffset, SeekOrigin.Begin);
			long quatInterpBoneInputFileStreamPosition = theInputFileReader.BaseStream.Position;
			aBone.theQuatInterpBone = new SourceMdlQuatInterpBone2531();
			aBone.theQuatInterpBone.controlBoneIndex = theInputFileReader.ReadInt32();
			aBone.theQuatInterpBone.triggerCount = theInputFileReader.ReadInt32();
			aBone.theQuatInterpBone.triggerOffset = theInputFileReader.ReadInt32();
			long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
			if (aBone.theQuatInterpBone.triggerCount > 0 && aBone.theQuatInterpBone.triggerOffset != 0)
			{
				ReadTriggers(quatInterpBoneInputFileStreamPosition, aBone.theQuatInterpBone);
			}
			theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
		}
	}

	private void ReadTriggers(long quatInterpBoneInputFileStreamPosition, SourceMdlQuatInterpBone2531 aQuatInterpBone)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(quatInterpBoneInputFileStreamPosition + aQuatInterpBone.triggerOffset, SeekOrigin.Begin);
			aQuatInterpBone.theTriggers = new List<SourceMdlQuatInterpInfo2531>();
			int num = aQuatInterpBone.triggerCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlQuatInterpInfo2531 aTrigger = new SourceMdlQuatInterpInfo2531();
				aTrigger.inverseToleranceAngle = theInputFileReader.ReadSingle();
				aTrigger.trigger.x = theInputFileReader.ReadSingle();
				aTrigger.trigger.y = theInputFileReader.ReadSingle();
				aTrigger.trigger.z = theInputFileReader.ReadSingle();
				aTrigger.trigger.w = theInputFileReader.ReadSingle();
				aTrigger.pos.x = theInputFileReader.ReadSingle();
				aTrigger.pos.y = theInputFileReader.ReadSingle();
				aTrigger.pos.z = theInputFileReader.ReadSingle();
				aTrigger.quat.x = theInputFileReader.ReadSingle();
				aTrigger.quat.y = theInputFileReader.ReadSingle();
				aTrigger.quat.z = theInputFileReader.ReadSingle();
				aTrigger.quat.w = theInputFileReader.ReadSingle();
				aQuatInterpBone.theTriggers.Add(aTrigger);
			}
		}
	}

	private void ReadHitboxes(long hitboxOffsetInputFileStreamPosition, SourceMdlHitboxSet2531 aHitboxSet)
	{
		if (aHitboxSet.hitboxCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(hitboxOffsetInputFileStreamPosition, SeekOrigin.Begin);
			aHitboxSet.theHitboxes = new List<SourceMdlHitbox2531>();
			int num = aHitboxSet.hitboxCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlHitbox2531 aHitbox = new SourceMdlHitbox2531();
				aHitbox.boneIndex = theInputFileReader.ReadInt32();
				aHitbox.groupIndex = theInputFileReader.ReadInt32();
				aHitbox.boundingBoxMin.x = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMin.y = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMin.z = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.x = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.y = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.z = theInputFileReader.ReadSingle();
				aHitboxSet.theHitboxes.Add(aHitbox);
			}
		}
	}

	private void ReadModels(long bodyPartInputFileStreamPosition, SourceMdlBodyPart2531 aBodyPart)
	{
		if (aBodyPart.modelCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(bodyPartInputFileStreamPosition + aBodyPart.modelOffset, SeekOrigin.Begin);
			aBodyPart.theModels = new List<SourceMdlModel2531>();
			int num = aBodyPart.modelCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long modelInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlModel2531 aModel = new SourceMdlModel2531();
				aModel.name = theInputFileReader.ReadChars(aModel.name.Length);
				aModel.theName = new string(aModel.name).Trim(new char[1]);
				aModel.type = theInputFileReader.ReadInt32();
				aModel.boundingRadius = theInputFileReader.ReadSingle();
				aModel.meshCount = theInputFileReader.ReadInt32();
				aModel.meshOffset = theInputFileReader.ReadInt32();
				aModel.vertexCount = theInputFileReader.ReadInt32();
				aModel.vertexOffset = theInputFileReader.ReadInt32();
				aModel.tangentOffset = theInputFileReader.ReadInt32();
				aModel.vertexListType = theInputFileReader.ReadInt32();
				int num2 = aModel.unknown01.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aModel.unknown01[x] = theInputFileReader.ReadSingle();
				}
				int num3 = aModel.unknown02.Length - 1;
				for (int i = 0; i <= num3; i++)
				{
					aModel.unknown02[i] = theInputFileReader.ReadSingle();
				}
				aModel.attachmentCount = theInputFileReader.ReadInt32();
				aModel.attachmentOffset = theInputFileReader.ReadInt32();
				aModel.eyeballCount = theInputFileReader.ReadInt32();
				aModel.eyeballOffset = theInputFileReader.ReadInt32();
				int num4 = aModel.unknown03.Length - 1;
				for (int k = 0; k <= num4; k++)
				{
					aModel.unknown03[k] = theInputFileReader.ReadInt32();
				}
				aModel.unknown01Count = theInputFileReader.ReadInt32();
				aModel.unknown01Offset = theInputFileReader.ReadInt32();
				aModel.unknown02Count = theInputFileReader.ReadInt32();
				aModel.unknown02Offset = theInputFileReader.ReadInt32();
				aBodyPart.theModels.Add(aModel);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadEyeballs(modelInputFileStreamPosition, aModel);
				ReadMeshes(modelInputFileStreamPosition, aModel);
				if (aModel.vertexListType == 0)
				{
					ReadVertexesType0(modelInputFileStreamPosition, aModel);
				}
				else if (aModel.vertexListType == 1)
				{
					ReadVertexesType1(modelInputFileStreamPosition, aModel);
				}
				else
				{
					ReadVertexesType2(modelInputFileStreamPosition, aModel);
				}
				ReadTangents(modelInputFileStreamPosition, aModel);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadEyeballs(long modelInputFileStreamPosition, SourceMdlModel2531 aModel)
	{
		if (aModel.eyeballCount <= 0 || aModel.eyeballOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.eyeballOffset, SeekOrigin.Begin);
			aModel.theEyeballs = new List<SourceMdlEyeball2531>();
			int num = aModel.eyeballCount - 1;
			for (int k = 0; k <= num; k++)
			{
				long eyeballInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlEyeball2531 anEyeball = new SourceMdlEyeball2531();
				anEyeball.nameOffset = theInputFileReader.ReadInt32();
				anEyeball.boneIndex = theInputFileReader.ReadInt32();
				anEyeball.org.x = theInputFileReader.ReadSingle();
				anEyeball.org.y = theInputFileReader.ReadSingle();
				anEyeball.org.z = theInputFileReader.ReadSingle();
				anEyeball.zOffset = theInputFileReader.ReadSingle();
				anEyeball.radius = theInputFileReader.ReadSingle();
				anEyeball.up.x = theInputFileReader.ReadSingle();
				anEyeball.up.y = theInputFileReader.ReadSingle();
				anEyeball.up.z = theInputFileReader.ReadSingle();
				anEyeball.forward.x = theInputFileReader.ReadSingle();
				anEyeball.forward.y = theInputFileReader.ReadSingle();
				anEyeball.forward.z = theInputFileReader.ReadSingle();
				anEyeball.texture = theInputFileReader.ReadInt32();
				anEyeball.iris_material = theInputFileReader.ReadInt32();
				anEyeball.iris_scale = theInputFileReader.ReadSingle();
				anEyeball.glint_material = theInputFileReader.ReadInt32();
				anEyeball.upperFlexDesc[0] = theInputFileReader.ReadInt32();
				anEyeball.upperFlexDesc[1] = theInputFileReader.ReadInt32();
				anEyeball.upperFlexDesc[2] = theInputFileReader.ReadInt32();
				anEyeball.lowerFlexDesc[0] = theInputFileReader.ReadInt32();
				anEyeball.lowerFlexDesc[1] = theInputFileReader.ReadInt32();
				anEyeball.lowerFlexDesc[2] = theInputFileReader.ReadInt32();
				anEyeball.upperTarget[0] = theInputFileReader.ReadSingle();
				anEyeball.upperTarget[1] = theInputFileReader.ReadSingle();
				anEyeball.upperTarget[2] = theInputFileReader.ReadSingle();
				anEyeball.lowerTarget[0] = theInputFileReader.ReadSingle();
				anEyeball.lowerTarget[1] = theInputFileReader.ReadSingle();
				anEyeball.lowerTarget[2] = theInputFileReader.ReadSingle();
				anEyeball.upperLidFlexDesc = theInputFileReader.ReadInt32();
				anEyeball.lowerLidFlexDesc = theInputFileReader.ReadInt32();
				anEyeball.minPitch = theInputFileReader.ReadSingle();
				anEyeball.maxPitch = theInputFileReader.ReadSingle();
				anEyeball.minYaw = theInputFileReader.ReadSingle();
				anEyeball.maxYaw = theInputFileReader.ReadSingle();
				aModel.theEyeballs.Add(anEyeball);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anEyeball.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(eyeballInputFileStreamPosition + anEyeball.nameOffset, SeekOrigin.Begin);
					anEyeball.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
				}
				else
				{
					anEyeball.theName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadMeshes(long modelInputFileStreamPosition, SourceMdlModel2531 aModel)
	{
		if (aModel.meshCount <= 0 || aModel.meshOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.meshOffset, SeekOrigin.Begin);
			aModel.theMeshes = new List<SourceMdlMesh2531>();
			int num = aModel.meshCount - 1;
			long fileOffsetEnd;
			for (int meshIndex = 0; meshIndex <= num; meshIndex++)
			{
				long meshInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlMesh2531 aMesh = new SourceMdlMesh2531();
				aMesh.materialIndex = theInputFileReader.ReadInt32();
				aMesh.modelOffset = theInputFileReader.ReadInt32();
				aMesh.vertexCount = theInputFileReader.ReadInt32();
				aMesh.vertexIndexStart = theInputFileReader.ReadInt32();
				aMesh.flexCount = theInputFileReader.ReadInt32();
				aMesh.flexOffset = theInputFileReader.ReadInt32();
				SourceMdlMeshVertexData meshVertexData = new SourceMdlMeshVertexData();
				meshVertexData.modelVertexDataP = theInputFileReader.ReadInt32();
				int num2 = SourceConstants.MAX_NUM_LODS - 1;
				for (int x = 0; x <= num2; x++)
				{
					meshVertexData.lodVertexCount[x] = theInputFileReader.ReadInt32();
				}
				aMesh.vertexData = meshVertexData;
				aModel.theMeshes.Add(aMesh);
				fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aMesh.flexCount > 0 && aMesh.flexOffset != 0)
				{
					ReadFlexes(meshInputFileStreamPosition, aMesh);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
		}
	}

	private void ReadFlexes(long meshInputFileStreamPosition, SourceMdlMesh2531 aMesh)
	{
		aMesh.theFlexes = new List<SourceMdlFlex2531>();
		checked
		{
			theInputFileReader.BaseStream.Seek(meshInputFileStreamPosition + aMesh.flexOffset, SeekOrigin.Begin);
			int num = aMesh.flexCount - 1;
			for (int k = 0; k <= num; k++)
			{
				long flexInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlFlex2531 aFlex = new SourceMdlFlex2531();
				aFlex.flexDescIndex = theInputFileReader.ReadInt32();
				aFlex.target0 = theInputFileReader.ReadSingle();
				aFlex.target1 = theInputFileReader.ReadSingle();
				aFlex.target2 = theInputFileReader.ReadSingle();
				aFlex.target3 = theInputFileReader.ReadSingle();
				aFlex.vertCount = theInputFileReader.ReadInt32();
				aFlex.vertOffset = theInputFileReader.ReadInt32();
				aFlex.unknown = theInputFileReader.ReadInt32();
				aMesh.theFlexes.Add(aFlex);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aFlex.vertCount > 0 && aFlex.vertOffset != 0)
				{
					ReadVertAnims(flexInputFileStreamPosition, aFlex);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private int SortVertAnims(SourceMdlVertAnim2531 x, SourceMdlVertAnim2531 y)
	{
		return x.index.CompareTo(y.index);
	}

	private void ReadVertAnims(long flexInputFileStreamPosition, SourceMdlFlex2531 aFlex)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(flexInputFileStreamPosition + aFlex.vertOffset, SeekOrigin.Begin);
			aFlex.theVertAnims = new List<SourceMdlVertAnim2531>();
			int num = aFlex.vertCount - 1;
			for (int k = 0; k <= num; k++)
			{
				long eyeballInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlVertAnim2531 aVertAnim = new SourceMdlVertAnim2531();
				aVertAnim.index = theInputFileReader.ReadUInt16();
				aVertAnim.deltaX = theInputFileReader.ReadInt16();
				aVertAnim.deltaY = theInputFileReader.ReadInt16();
				aVertAnim.deltaZ = theInputFileReader.ReadInt16();
				aFlex.theVertAnims.Add(aVertAnim);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadFlexOps(long flexRuleInputFileStreamPosition, SourceMdlFlexRule aFlexRule)
	{
		checked
		{
			theInputFileReader.BaseStream.Seek(flexRuleInputFileStreamPosition + aFlexRule.opOffset, SeekOrigin.Begin);
			aFlexRule.theFlexOps = new List<SourceMdlFlexOp>();
			int num = aFlexRule.opCount - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlFlexOp aFlexOp = new SourceMdlFlexOp();
				aFlexOp.op = theInputFileReader.ReadInt32();
				if (aFlexOp.op == 1)
				{
					aFlexOp.value = theInputFileReader.ReadSingle();
				}
				else
				{
					aFlexOp.index = theInputFileReader.ReadInt32();
					if (aFlexOp.op == 3)
					{
						theMdlFileData.theFlexDescs[aFlexOp.index].theDescIsUsedByFlexRule = true;
					}
				}
				aFlexRule.theFlexOps.Add(aFlexOp);
			}
		}
	}

	private void ReadVertexesType0(long modelInputFileStreamPosition, SourceMdlModel2531 aModel)
	{
		if (aModel.vertexCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.vertexOffset, SeekOrigin.Begin);
			aModel.theVertexesType0 = new List<SourceMdlType0Vertex2531>();
			int num = aModel.vertexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlType0Vertex2531 aVertex = new SourceMdlType0Vertex2531();
				int num2 = aVertex.weight.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aVertex.weight[x] = theInputFileReader.ReadByte();
				}
				aVertex.unknown1 = theInputFileReader.ReadByte();
				int num3 = aVertex.boneIndex.Length - 1;
				for (int i = 0; i <= num3; i++)
				{
					aVertex.boneIndex[i] = theInputFileReader.ReadInt16();
				}
				aVertex.unknown2 = theInputFileReader.ReadInt16();
				aVertex.position.x = theInputFileReader.ReadSingle();
				aVertex.position.y = theInputFileReader.ReadSingle();
				aVertex.position.z = theInputFileReader.ReadSingle();
				aVertex.normal.x = theInputFileReader.ReadSingle();
				aVertex.normal.y = theInputFileReader.ReadSingle();
				aVertex.normal.z = theInputFileReader.ReadSingle();
				aVertex.texCoordU = theInputFileReader.ReadSingle();
				aVertex.texCoordV = theInputFileReader.ReadSingle();
				aModel.theVertexesType0.Add(aVertex);
			}
		}
	}

	private void ReadVertexesType1(long modelInputFileStreamPosition, SourceMdlModel2531 aModel)
	{
		if (aModel.vertexCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.vertexOffset, SeekOrigin.Begin);
			aModel.theVertexesType1 = new List<SourceMdlType1Vertex2531>();
			int num = aModel.vertexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long hitboxInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlType1Vertex2531 aVertex = new SourceMdlType1Vertex2531();
				aVertex.positionX = theInputFileReader.ReadUInt16();
				aVertex.positionY = theInputFileReader.ReadUInt16();
				aVertex.positionZ = theInputFileReader.ReadUInt16();
				aVertex.normalX = theInputFileReader.ReadByte();
				aVertex.normalY = theInputFileReader.ReadByte();
				aVertex.normalZ = theInputFileReader.ReadByte();
				aVertex.texCoordU = theInputFileReader.ReadByte();
				theInputFileReader.ReadByte();
				aVertex.texCoordV = theInputFileReader.ReadByte();
				aModel.theVertexesType1.Add(aVertex);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theInputFileReader.BaseStream.Seek(hitboxInputFileStreamPosition, SeekOrigin.Begin);
				int num2 = aVertex.unknown.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aVertex.unknown[x] = theInputFileReader.ReadByte();
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadVertexesType2(long modelInputFileStreamPosition, SourceMdlModel2531 aModel)
	{
		if (aModel.vertexCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.vertexOffset, SeekOrigin.Begin);
			aModel.theVertexesType2 = new List<SourceMdlType2Vertex2531>();
			int num = aModel.vertexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlType2Vertex2531 aVertex = new SourceMdlType2Vertex2531();
				aVertex.positionX = theInputFileReader.ReadByte();
				aVertex.positionY = theInputFileReader.ReadByte();
				aVertex.positionZ = theInputFileReader.ReadByte();
				aVertex.normalX = theInputFileReader.ReadByte();
				aVertex.normalY = theInputFileReader.ReadByte();
				aVertex.texCoordU = theInputFileReader.ReadByte();
				aVertex.normalZ = theInputFileReader.ReadByte();
				aVertex.texCoordV = theInputFileReader.ReadByte();
				aModel.theVertexesType2.Add(aVertex);
			}
		}
	}

	private void ReadTangents(long modelInputFileStreamPosition, SourceMdlModel2531 aModel)
	{
		if (aModel.vertexCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.tangentOffset, SeekOrigin.Begin);
			aModel.theTangents = new List<SourceMdlTangent2531>();
			int num = aModel.vertexCount - 1;
			for (int j = 0; j <= num; j++)
			{
				SourceMdlTangent2531 aTangent = new SourceMdlTangent2531();
				aTangent.x = theInputFileReader.ReadSingle();
				aTangent.y = theInputFileReader.ReadSingle();
				aTangent.z = theInputFileReader.ReadSingle();
				aTangent.w = theInputFileReader.ReadSingle();
				aModel.theTangents.Add(aTangent);
			}
		}
	}

	private void ReadAnimations(long animationDescInputFileStreamPosition, SourceMdlAnimationDesc2531 anAnimationDesc)
	{
		if (theMdlFileData.boneCount <= 0 || anAnimationDesc.animOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(animationDescInputFileStreamPosition + anAnimationDesc.animOffset, SeekOrigin.Begin);
			anAnimationDesc.theAnimations = new List<SourceMdlAnimation2531>();
			int num = theMdlFileData.boneCount - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				long animationInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAnimation2531 anAnimation = new SourceMdlAnimation2531();
				anAnimation.unknown = theInputFileReader.ReadSingle();
				anAnimation.theOffsets[0] = theInputFileReader.ReadInt32();
				anAnimation.theOffsets[1] = theInputFileReader.ReadInt32();
				anAnimation.theOffsets[2] = theInputFileReader.ReadInt32();
				anAnimation.theOffsets[3] = theInputFileReader.ReadInt32();
				anAnimation.theOffsets[4] = theInputFileReader.ReadInt32();
				anAnimation.theOffsets[5] = theInputFileReader.ReadInt32();
				anAnimation.theOffsets[6] = theInputFileReader.ReadInt32();
				anAnimationDesc.theAnimations.Add(anAnimation);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (anAnimation.theOffsets[0] > 0)
				{
					ReadAnimationValues(animationInputFileStreamPosition + anAnimation.theOffsets[0], anAnimationDesc.frameCount, anAnimation.thePositionAnimationXValues, "anAnimation.thePositionAnimationXValues");
				}
				if (anAnimation.theOffsets[1] > 0)
				{
					ReadAnimationValues(animationInputFileStreamPosition + anAnimation.theOffsets[1], anAnimationDesc.frameCount, anAnimation.thePositionAnimationYValues, "anAnimation.thePositionAnimationYValues");
				}
				if (anAnimation.theOffsets[2] > 0)
				{
					ReadAnimationValues(animationInputFileStreamPosition + anAnimation.theOffsets[2], anAnimationDesc.frameCount, anAnimation.thePositionAnimationZValues, "anAnimation.thePositionAnimationZValues");
				}
				if (anAnimation.theOffsets[3] > 0)
				{
					ReadAnimationValues(animationInputFileStreamPosition + anAnimation.theOffsets[3], anAnimationDesc.frameCount, anAnimation.theRotationAnimationXValues, "anAnimation.theRotationAnimationXValues");
				}
				if (anAnimation.theOffsets[4] > 0)
				{
					ReadAnimationValues(animationInputFileStreamPosition + anAnimation.theOffsets[4], anAnimationDesc.frameCount, anAnimation.theRotationAnimationYValues, "anAnimation.theRotationAnimationYValues");
				}
				if (anAnimation.theOffsets[5] > 0)
				{
					ReadAnimationValues(animationInputFileStreamPosition + anAnimation.theOffsets[5], anAnimationDesc.frameCount, anAnimation.theRotationAnimationZValues, "anAnimation.theRotationAnimationZValues");
				}
				if (anAnimation.theOffsets[6] > 0)
				{
					ReadAnimationValues(animationInputFileStreamPosition + anAnimation.theOffsets[6], anAnimationDesc.frameCount, anAnimation.theRotationAnimationWValues, "anAnimation.theRotationAnimationWValues");
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadAnimationValues(long animationValuesInputFileStreamPosition, int frameCount, List<SourceMdlAnimationValue2531> animationValues, string debugDescription)
	{
		SourceMdlAnimationValue2531 anAnimationValue = default;
		checked
		{
			theInputFileReader.BaseStream.Seek(animationValuesInputFileStreamPosition, SeekOrigin.Begin);
			int frameCountRemainingToBeChecked = frameCount;
			while (frameCountRemainingToBeChecked > 0)
			{
				anAnimationValue.value = theInputFileReader.ReadInt16();
				byte currentTotal = anAnimationValue.total;
				if (currentTotal == 0)
				{
					break;
				}
				frameCountRemainingToBeChecked -= currentTotal;
				animationValues.Add(anAnimationValue);
				byte validCount = anAnimationValue.valid;
				int num = validCount;
				for (int i = 1; i <= num; i++)
				{
					anAnimationValue.value = theInputFileReader.ReadInt16();
					animationValues.Add(anAnimationValue);
				}
			}
		}
	}

	private double GetSplit(SourceMdlFlex2531 aFlex, int meshVertexIndexStart)
	{
		return 1.0;
	}
}
