#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFile31
{
	protected BinaryReader theInputFileReader;

	protected SourceMdlFileData31 theMdlFileData;

	public SourceMdlFile31(BinaryReader mdlFileReader, SourceMdlFileData31 mdlFileData)
	{
		theInputFileReader = mdlFileReader;
		theMdlFileData = mdlFileData;
	}

	public void ReadMdlHeader00(string logDescription)
	{
		theMdlFileData.id = theInputFileReader.ReadChars(4);
		theMdlFileData.theID = new string(theMdlFileData.id);
		theMdlFileData.version = theInputFileReader.ReadInt32();
		theMdlFileData.checksum = theInputFileReader.ReadInt32();
		theMdlFileData.name = theInputFileReader.ReadChars(theMdlFileData.name.Length);
		theMdlFileData.theModelName = new string(theMdlFileData.name).Trim(new char[1]);
		theMdlFileData.fileSize = theInputFileReader.ReadInt32();
		theMdlFileData.theActualFileSize = theInputFileReader.BaseStream.Length;
		if (Operators.CompareString(logDescription, "", TextCompare: false) != 0)
		{
		}
	}

	public void ReadMdlHeader01(string logDescription)
	{
		theMdlFileData.eyePosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.eyePosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.eyePosition.z = theInputFileReader.ReadSingle();
		if (theMdlFileData.version == 27)
		{
			theInputFileReader.ReadInt32();
		}
		theMdlFileData.illuminationPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.illuminationPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.illuminationPosition.z = theInputFileReader.ReadSingle();
		if (theMdlFileData.version == 27)
		{
			theInputFileReader.ReadInt32();
		}
		theMdlFileData.hullMinPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.hullMinPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.hullMinPosition.z = theInputFileReader.ReadSingle();
		if (theMdlFileData.version == 27)
		{
			theInputFileReader.ReadInt32();
		}
		theMdlFileData.hullMaxPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.hullMaxPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.hullMaxPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMinPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMinPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMinPosition.z = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMaxPosition.x = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMaxPosition.y = theInputFileReader.ReadSingle();
		theMdlFileData.viewBoundingBoxMaxPosition.z = theInputFileReader.ReadSingle();
		if (theMdlFileData.version == 27)
		{
			theInputFileReader.ReadInt32();
			theInputFileReader.ReadInt32();
			theInputFileReader.ReadInt32();
		}
		theMdlFileData.flags = theInputFileReader.ReadInt32();
		theMdlFileData.boneCount = theInputFileReader.ReadInt32();
		theMdlFileData.boneOffset = theInputFileReader.ReadInt32();
		theMdlFileData.boneControllerCount = theInputFileReader.ReadInt32();
		theMdlFileData.boneControllerOffset = theInputFileReader.ReadInt32();
		if (theMdlFileData.version >= 27 && theMdlFileData.version <= 30)
		{
			theMdlFileData.hitboxCount_MDL27to30 = theInputFileReader.ReadInt32();
			theMdlFileData.hitboxOffset_MDL27to30 = theInputFileReader.ReadInt32();
		}
		else
		{
			theMdlFileData.hitboxSetCount = theInputFileReader.ReadInt32();
			theMdlFileData.hitboxSetOffset = theInputFileReader.ReadInt32();
		}
		theMdlFileData.animationCount = theInputFileReader.ReadInt32();
		theMdlFileData.animationOffset = theInputFileReader.ReadInt32();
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
		checked
		{
			if (theMdlFileData.surfacePropOffset > 0)
			{
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theInputFileReader.BaseStream.Seek(theMdlFileData.surfacePropOffset, SeekOrigin.Begin);
				theMdlFileData.theSurfacePropName = FileManager.ReadNullTerminatedString(theInputFileReader);
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			else
			{
				theMdlFileData.theSurfacePropName = "";
			}
			if (theMdlFileData.bodyPartCount == 0 && theMdlFileData.localSequenceCount > 0)
			{
				theMdlFileData.theMdlFileOnlyHasAnimations = true;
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
			theMdlFileData.theBones = new List<SourceMdlBone31>();
			int num = theMdlFileData.boneCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long boneInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBone31 aBone = new SourceMdlBone31();
				aBone.nameOffset = theInputFileReader.ReadInt32();
				aBone.parentBoneIndex = theInputFileReader.ReadInt32();
				int num2 = aBone.boneControllerIndex.Length - 1;
				for (int j = 0; j <= num2; j++)
				{
					aBone.boneControllerIndex[j] = theInputFileReader.ReadInt32();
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
				aBone.poseToBoneColumn0 = new SourceVector();
				aBone.poseToBoneColumn1 = new SourceVector();
				aBone.poseToBoneColumn2 = new SourceVector();
				aBone.poseToBoneColumn3 = new SourceVector();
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
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadHitboxes_MDL27to30()
	{
		if (theMdlFileData.hitboxCount_MDL27to30 <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.hitboxOffset_MDL27to30, SeekOrigin.Begin);
			theMdlFileData.theHitboxes_MDL27to30 = new List<SourceMdlHitbox31>();
			int num = theMdlFileData.hitboxCount_MDL27to30 - 1;
			for (int j = 0; j <= num; j++)
			{
				long hitboxInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlHitbox31 aHitbox = new SourceMdlHitbox31();
				aHitbox.boneIndex = theInputFileReader.ReadInt32();
				aHitbox.groupIndex = theInputFileReader.ReadInt32();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadInt32();
					theInputFileReader.ReadInt32();
				}
				aHitbox.boundingBoxMin.x = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMin.y = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMin.z = theInputFileReader.ReadSingle();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadInt32();
				}
				aHitbox.boundingBoxMax.x = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.y = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.z = theInputFileReader.ReadSingle();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadInt32();
				}
				theMdlFileData.theHitboxes_MDL27to30.Add(aHitbox);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	public void ReadHitboxSets()
	{
		if (theMdlFileData.hitboxSetCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.hitboxSetOffset, SeekOrigin.Begin);
			theMdlFileData.theHitboxSets = new List<SourceMdlHitboxSet31>();
			int num = theMdlFileData.hitboxSetCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long hitboxSetInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlHitboxSet31 aHitboxSet = new SourceMdlHitboxSet31();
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
				ReadHitboxes(hitboxSetInputFileStreamPosition, aHitboxSet);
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
			theMdlFileData.theSequenceDescs = new List<SourceMdlSequenceDesc31>();
			int num = theMdlFileData.localSequenceCount - 1;
			long fileOffsetStart = default;
			for (int i = 0; i <= num; i++)
			{
				long seqInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				fileOffsetStart = theInputFileReader.BaseStream.Position;
				SourceMdlSequenceDesc31 aSeqDesc = new SourceMdlSequenceDesc31();
				aSeqDesc.nameOffset = theInputFileReader.ReadInt32();
				aSeqDesc.activityNameOffset = theInputFileReader.ReadInt32();
				aSeqDesc.flags = theInputFileReader.ReadInt32();
				aSeqDesc.activity = theInputFileReader.ReadInt32();
				aSeqDesc.activityWeight = theInputFileReader.ReadInt32();
				aSeqDesc.eventCount = theInputFileReader.ReadInt32();
				aSeqDesc.eventOffset = theInputFileReader.ReadInt32();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadInt32();
				}
				aSeqDesc.bbMin.x = theInputFileReader.ReadSingle();
				aSeqDesc.bbMin.y = theInputFileReader.ReadSingle();
				aSeqDesc.bbMin.z = theInputFileReader.ReadSingle();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadInt32();
				}
				aSeqDesc.bbMax.x = theInputFileReader.ReadSingle();
				aSeqDesc.bbMax.y = theInputFileReader.ReadSingle();
				aSeqDesc.bbMax.z = theInputFileReader.ReadSingle();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadInt32();
				}
				aSeqDesc.frameCount = theInputFileReader.ReadInt32();
				aSeqDesc.blendCount = theInputFileReader.ReadInt32();
				aSeqDesc.blendOffset = theInputFileReader.ReadInt32();
				aSeqDesc.sequenceGroup = theInputFileReader.ReadInt32();
				aSeqDesc.groupSize[0] = theInputFileReader.ReadInt32();
				aSeqDesc.groupSize[1] = theInputFileReader.ReadInt32();
				aSeqDesc.paramIndex[0] = theInputFileReader.ReadInt32();
				aSeqDesc.paramIndex[1] = theInputFileReader.ReadInt32();
				aSeqDesc.paramStart[0] = theInputFileReader.ReadSingle();
				aSeqDesc.paramStart[1] = theInputFileReader.ReadSingle();
				aSeqDesc.paramEnd[0] = theInputFileReader.ReadSingle();
				aSeqDesc.paramEnd[1] = theInputFileReader.ReadSingle();
				aSeqDesc.paramParent = theInputFileReader.ReadInt32();
				aSeqDesc.fadeInTime = theInputFileReader.ReadSingle();
				aSeqDesc.fadeOutTime = theInputFileReader.ReadSingle();
				aSeqDesc.entryNodeIndex = theInputFileReader.ReadInt32();
				aSeqDesc.exitNodeIndex = theInputFileReader.ReadInt32();
				aSeqDesc.nodeFlags = theInputFileReader.ReadInt32();
				aSeqDesc.entryPhase = theInputFileReader.ReadSingle();
				aSeqDesc.exitPhase = theInputFileReader.ReadSingle();
				aSeqDesc.lastFrame = theInputFileReader.ReadSingle();
				aSeqDesc.nextSeq = theInputFileReader.ReadInt32();
				aSeqDesc.pose = theInputFileReader.ReadInt32();
				aSeqDesc.ikRuleCount = theInputFileReader.ReadInt32();
				aSeqDesc.autoLayerCount = theInputFileReader.ReadInt32();
				aSeqDesc.autoLayerOffset = theInputFileReader.ReadInt32();
				aSeqDesc.weightOffset = theInputFileReader.ReadInt32();
				aSeqDesc.poseKeyOffset = theInputFileReader.ReadInt32();
				aSeqDesc.ikLockCount = theInputFileReader.ReadInt32();
				aSeqDesc.ikLockOffset = theInputFileReader.ReadInt32();
				aSeqDesc.keyValueOffset = theInputFileReader.ReadInt32();
				aSeqDesc.keyValueSize = theInputFileReader.ReadInt32();
				int num2 = aSeqDesc.unused.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aSeqDesc.unused[x] = theInputFileReader.ReadInt32();
				}
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition + 4052, SeekOrigin.Begin);
				}
				else if (theMdlFileData.version == 28)
				{
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition + 4044, SeekOrigin.Begin);
				}
				else if (theMdlFileData.version == 29 || theMdlFileData.version == 30)
				{
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition + 4056, SeekOrigin.Begin);
				}
				else
				{
					theInputFileReader.BaseStream.Seek(inputFileStreamPosition + 4060, SeekOrigin.Begin);
				}
				theMdlFileData.theSequenceDescs.Add(aSeqDesc);
				inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aSeqDesc.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.nameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aSeqDesc.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aSeqDesc.theName = "";
				}
				if (aSeqDesc.activityNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(seqInputFileStreamPosition + aSeqDesc.activityNameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aSeqDesc.theActivityName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aSeqDesc.theActivityName = "";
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
			theMdlFileData.theSequenceGroups = new List<SourceMdlSequenceGroup31>();
			int num = theMdlFileData.sequenceGroupCount - 1;
			for (int sequenceGroupIndex = 0; sequenceGroupIndex <= num; sequenceGroupIndex++)
			{
				long sequenceGroupInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlSequenceGroup31 aSequenceGroup = new SourceMdlSequenceGroup31();
				aSequenceGroup.nameOffset = theInputFileReader.ReadInt32();
				aSequenceGroup.fileNameOffset = theInputFileReader.ReadInt32();
				aSequenceGroup.cacheOffset = theInputFileReader.ReadInt32();
				aSequenceGroup.data = theInputFileReader.ReadInt32();
				theMdlFileData.theSequenceGroups.Add(aSequenceGroup);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aSequenceGroup.nameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(sequenceGroupInputFileStreamPosition + aSequenceGroup.nameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aSequenceGroup.theName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aSequenceGroup.theName = "";
				}
				if (aSequenceGroup.fileNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(sequenceGroupInputFileStreamPosition + aSequenceGroup.fileNameOffset, SeekOrigin.Begin);
					long fileOffsetStart2 = theInputFileReader.BaseStream.Position;
					aSequenceGroup.theFileName = FileManager.ReadNullTerminatedString(theInputFileReader);
					long fileOffsetEnd2 = theInputFileReader.BaseStream.Position - 1;
				}
				else
				{
					aSequenceGroup.theFileName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadLocalAnimationDescs()
	{
		if (theMdlFileData.animationCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(theMdlFileData.animationOffset, SeekOrigin.Begin);
			theMdlFileData.theAnimationDescs = new List<SourceMdlAnimationDesc31>();
			int num = theMdlFileData.animationCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long animationDescInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAnimationDesc31 anAnimationDesc = new SourceMdlAnimationDesc31();
				anAnimationDesc.nameOffset = theInputFileReader.ReadInt32();
				anAnimationDesc.fps = theInputFileReader.ReadSingle();
				anAnimationDesc.flags = theInputFileReader.ReadInt32();
				anAnimationDesc.frameCount = theInputFileReader.ReadInt32();
				anAnimationDesc.movementCount = theInputFileReader.ReadInt32();
				anAnimationDesc.movementOffset = theInputFileReader.ReadInt32();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadInt32();
					theInputFileReader.ReadInt32();
				}
				anAnimationDesc.bbMin.x = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMin.y = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMin.z = theInputFileReader.ReadSingle();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadInt32();
				}
				anAnimationDesc.bbMax.x = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMax.y = theInputFileReader.ReadSingle();
				anAnimationDesc.bbMax.z = theInputFileReader.ReadSingle();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadInt32();
				}
				anAnimationDesc.animOffset = theInputFileReader.ReadInt32();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadInt32();
					theInputFileReader.ReadInt32();
					theInputFileReader.ReadInt32();
				}
				else if (theMdlFileData.version == 31)
				{
					anAnimationDesc.ikRuleCount = theInputFileReader.ReadInt32();
					anAnimationDesc.ikRuleOffset = theInputFileReader.ReadInt32();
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
				ReadMdlMovements(animationDescInputFileStreamPosition, anAnimationDesc);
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
			theMdlFileData.theBodyParts = new List<SourceMdlBodyPart31>();
			int num = theMdlFileData.bodyPartCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long bodyPartInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlBodyPart31 aBodyPart = new SourceMdlBodyPart31();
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

	public void ReadTextures()
	{
		if (theMdlFileData.textureCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.textureOffset, SeekOrigin.Begin);
		theMdlFileData.theTextures = new List<SourceMdlTexture31>();
		checked
		{
			int num = theMdlFileData.textureCount - 1;
			for (int i = 0; i <= num; i++)
			{
				long textureInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlTexture31 aTexture = new SourceMdlTexture31();
				aTexture.fileNameOffset = theInputFileReader.ReadInt32();
				aTexture.flags = theInputFileReader.ReadInt32();
				aTexture.width = theInputFileReader.ReadSingle();
				aTexture.height = theInputFileReader.ReadSingle();
				aTexture.worldUnitsPerU = theInputFileReader.ReadSingle();
				aTexture.worldUnitsPerV = theInputFileReader.ReadSingle();
				int num2 = aTexture.unknown.Length - 1;
				for (int x = 0; x <= num2; x++)
				{
					aTexture.unknown[x] = theInputFileReader.ReadInt32();
				}
				theMdlFileData.theTextures.Add(aTexture);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				if (aTexture.fileNameOffset != 0)
				{
					theInputFileReader.BaseStream.Seek(textureInputFileStreamPosition + aTexture.fileNameOffset, SeekOrigin.Begin);
					aTexture.thePathFileName = FileManager.ReadNullTerminatedString(theInputFileReader);
					aTexture.thePathFileName = FileManager.GetNormalizedPathFileName(aTexture.thePathFileName);
				}
				else
				{
					aTexture.thePathFileName = "";
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadTexturePaths()
	{
		if (theMdlFileData.texturePathCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.texturePathOffset, SeekOrigin.Begin);
		theMdlFileData.theTexturePaths = new List<string>();
		checked
		{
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
			long fileOffsetEnd3 = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd3, 4);
		}
	}

	public void ReadSkinFamilies()
	{
		if (theMdlFileData.skinFamilyCount <= 0 || theMdlFileData.skinReferenceCount <= 0)
		{
			return;
		}
		theInputFileReader.BaseStream.Seek(theMdlFileData.skinOffset, SeekOrigin.Begin);
		theMdlFileData.theSkinFamilies = new List<List<short>>();
		checked
		{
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
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadHitboxes(long hitboxSetInputFileStreamPosition, SourceMdlHitboxSet31 aHitboxSet)
	{
		if (aHitboxSet.hitboxCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(hitboxSetInputFileStreamPosition + aHitboxSet.hitboxOffset, SeekOrigin.Begin);
			aHitboxSet.theHitboxes = new List<SourceMdlHitbox31>();
			int num = aHitboxSet.hitboxCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long hitboxInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlHitbox31 aHitbox = new SourceMdlHitbox31();
				aHitbox.boneIndex = theInputFileReader.ReadInt32();
				aHitbox.groupIndex = theInputFileReader.ReadInt32();
				aHitbox.boundingBoxMin.x = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMin.y = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMin.z = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.x = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.y = theInputFileReader.ReadSingle();
				aHitbox.boundingBoxMax.z = theInputFileReader.ReadSingle();
				aHitboxSet.theHitboxes.Add(aHitbox);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadAnimations(long animationDescInputFileStreamPosition, SourceMdlAnimationDesc31 anAnimationDesc)
	{
		if (anAnimationDesc.animOffset <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(animationDescInputFileStreamPosition + anAnimationDesc.animOffset, SeekOrigin.Begin);
			anAnimationDesc.theAnimations = new List<SourceMdlAnimation31>();
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				long animationInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlAnimation31 anAnimation = new SourceMdlAnimation31();
				anAnimation.unknown = theInputFileReader.ReadSingle();
				anAnimation.theOffsets[0] = theInputFileReader.ReadInt32();
				anAnimation.theOffsets[1] = theInputFileReader.ReadInt32();
				anAnimation.theOffsets[2] = theInputFileReader.ReadInt32();
				anAnimation.theOffsets[3] = theInputFileReader.ReadInt32();
				anAnimation.theOffsets[4] = theInputFileReader.ReadInt32();
				anAnimation.theOffsets[5] = theInputFileReader.ReadInt32();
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

	private void ReadMdlMovements(long animInputFileStreamPosition, SourceMdlAnimationDesc31 anAnimationDesc)
	{
		if (anAnimationDesc.movementCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(animInputFileStreamPosition + anAnimationDesc.movementOffset, SeekOrigin.Begin);
			anAnimationDesc.theMovements = new List<SourceMdlMovement>();
			int num = anAnimationDesc.movementCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long movementInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlMovement aMovement = new SourceMdlMovement();
				aMovement.endframeIndex = theInputFileReader.ReadInt32();
				aMovement.motionFlags = theInputFileReader.ReadInt32();
				aMovement.v0 = theInputFileReader.ReadSingle();
				aMovement.v1 = theInputFileReader.ReadSingle();
				aMovement.angle = theInputFileReader.ReadSingle();
				aMovement.vector = new SourceVector();
				aMovement.vector.x = theInputFileReader.ReadSingle();
				aMovement.vector.y = theInputFileReader.ReadSingle();
				aMovement.vector.z = theInputFileReader.ReadSingle();
				aMovement.position = new SourceVector();
				aMovement.position.x = theInputFileReader.ReadSingle();
				aMovement.position.y = theInputFileReader.ReadSingle();
				aMovement.position.z = theInputFileReader.ReadSingle();
				anAnimationDesc.theMovements.Add(aMovement);
			}
			long fileOffsetEnd = theInputFileReader.BaseStream.Position - 1;
			FileManager.Align(theInputFileReader, fileOffsetEnd, 4);
		}
	}

	private void ReadModels(long bodyPartInputFileStreamPosition, SourceMdlBodyPart31 aBodyPart)
	{
		if (aBodyPart.modelCount <= 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(bodyPartInputFileStreamPosition + aBodyPart.modelOffset, SeekOrigin.Begin);
			aBodyPart.theModels = new List<SourceMdlModel31>();
			int num = aBodyPart.modelCount - 1;
			for (int j = 0; j <= num; j++)
			{
				long modelInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlModel31 aModel = new SourceMdlModel31();
				aModel.name = theInputFileReader.ReadChars(aModel.name.Length);
				aModel.theName = new string(aModel.name).Trim(new char[1]);
				aModel.type = theInputFileReader.ReadInt32();
				aModel.boundingRadius = theInputFileReader.ReadSingle();
				aModel.meshCount = theInputFileReader.ReadInt32();
				aModel.meshOffset = theInputFileReader.ReadInt32();
				aModel.vertexCount = theInputFileReader.ReadInt32();
				aModel.vertexOffset = theInputFileReader.ReadInt32();
				if (theMdlFileData.version >= 27 && theMdlFileData.version <= 30)
				{
					aModel.normalOffset_MDL27to30 = theInputFileReader.ReadInt32();
				}
				aModel.tangentOffset = theInputFileReader.ReadInt32();
				if (theMdlFileData.version >= 27 && theMdlFileData.version <= 30)
				{
					aModel.texCoordOffset_MDL27to30 = theInputFileReader.ReadInt32();
					aModel.boneWeightsOffset_MDL27to30 = theInputFileReader.ReadInt32();
				}
				aModel.attachmentCount = theInputFileReader.ReadInt32();
				aModel.attachmentOffset = theInputFileReader.ReadInt32();
				aModel.eyeballCount = theInputFileReader.ReadInt32();
				aModel.eyeballOffset = theInputFileReader.ReadInt32();
				aBodyPart.theModels.Add(aModel);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				ReadMeshes(modelInputFileStreamPosition, aModel);
				ReadVertexes(modelInputFileStreamPosition, aModel);
				ReadTangents(modelInputFileStreamPosition, aModel);
				if (theMdlFileData.version >= 27 && theMdlFileData.version <= 30)
				{
					ReadBoneWeights(modelInputFileStreamPosition, aModel);
					ReadNormals(modelInputFileStreamPosition, aModel);
					ReadTexCoords(modelInputFileStreamPosition, aModel);
				}
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadMeshes(long modelInputFileStreamPosition, SourceMdlModel31 aModel)
	{
		if (aModel.meshCount <= 0 || aModel.meshOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.meshOffset, SeekOrigin.Begin);
			aModel.theMeshes = new List<SourceMdlMesh31>();
			int num = aModel.meshCount - 1;
			for (int meshIndex = 0; meshIndex <= num; meshIndex++)
			{
				long meshInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlMesh31 aMesh = new SourceMdlMesh31();
				aMesh.materialIndex = theInputFileReader.ReadInt32();
				aMesh.modelOffset = theInputFileReader.ReadInt32();
				aMesh.vertexCount = theInputFileReader.ReadInt32();
				aMesh.vertexIndexStart = theInputFileReader.ReadInt32();
				aMesh.flexCount = theInputFileReader.ReadInt32();
				aMesh.flexOffset = theInputFileReader.ReadInt32();
				aMesh.materialType = theInputFileReader.ReadInt32();
				aMesh.materialParam = theInputFileReader.ReadInt32();
				aMesh.id = theInputFileReader.ReadInt32();
				aMesh.center.x = theInputFileReader.ReadSingle();
				aMesh.center.y = theInputFileReader.ReadSingle();
				aMesh.center.z = theInputFileReader.ReadSingle();
				if (theMdlFileData.version == 27)
				{
					int num2 = aMesh.unused_MDL27.Length - 1;
					for (int x = 0; x <= num2; x++)
					{
						aMesh.unused_MDL27[x] = theInputFileReader.ReadInt32();
					}
				}
				else
				{
					int num3 = aMesh.unused.Length - 1;
					for (int i = 0; i <= num3; i++)
					{
						aMesh.unused[i] = theInputFileReader.ReadInt32();
					}
				}
				aModel.theMeshes.Add(aMesh);
				long inputFileStreamPosition = theInputFileReader.BaseStream.Position;
				theInputFileReader.BaseStream.Seek(inputFileStreamPosition, SeekOrigin.Begin);
			}
		}
	}

	private void ReadVertexes(long modelInputFileStreamPosition, SourceMdlModel31 aModel)
	{
		if (aModel.vertexCount <= 0 || aModel.vertexOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.vertexOffset, SeekOrigin.Begin);
			aModel.theVertexes = new List<SourceMdlVertex31>();
			int num = aModel.vertexCount - 1;
			for (int vertexIndex = 0; vertexIndex <= num; vertexIndex++)
			{
				long vertexInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceMdlVertex31 aVertex = new SourceMdlVertex31();
				if (theMdlFileData.version >= 31)
				{
					aVertex.boneWeight.weight[0] = theInputFileReader.ReadSingle();
					aVertex.boneWeight.weight[1] = theInputFileReader.ReadSingle();
					aVertex.boneWeight.weight[2] = theInputFileReader.ReadSingle();
					aVertex.boneWeight.weight[3] = theInputFileReader.ReadSingle();
					aVertex.boneWeight.bone[0] = theInputFileReader.ReadInt16();
					aVertex.boneWeight.bone[1] = theInputFileReader.ReadInt16();
					aVertex.boneWeight.bone[2] = theInputFileReader.ReadInt16();
					aVertex.boneWeight.bone[3] = theInputFileReader.ReadInt16();
					aVertex.boneWeight.boneCount = theInputFileReader.ReadInt16();
					aVertex.boneWeight.material = theInputFileReader.ReadInt16();
					aVertex.boneWeight.firstRef = theInputFileReader.ReadInt16();
					aVertex.boneWeight.lastRef = theInputFileReader.ReadInt16();
				}
				aVertex.position.x = theInputFileReader.ReadSingle();
				aVertex.position.y = theInputFileReader.ReadSingle();
				aVertex.position.z = theInputFileReader.ReadSingle();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadSingle();
				}
				else if (theMdlFileData.version >= 31)
				{
					aVertex.normal.x = theInputFileReader.ReadSingle();
					aVertex.normal.y = theInputFileReader.ReadSingle();
					aVertex.normal.z = theInputFileReader.ReadSingle();
					aVertex.texCoordX = theInputFileReader.ReadSingle();
					aVertex.texCoordY = theInputFileReader.ReadSingle();
				}
				aModel.theVertexes.Add(aVertex);
			}
		}
	}

	private void ReadTangents(long modelInputFileStreamPosition, SourceMdlModel31 aModel)
	{
		if (aModel.vertexCount <= 0 || aModel.tangentOffset == 0)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.tangentOffset, SeekOrigin.Begin);
			aModel.theTangents = new List<SourceVector4D>();
			int num = aModel.vertexCount - 1;
			for (int vertexIndex = 0; vertexIndex <= num; vertexIndex++)
			{
				long vertexInputFileStreamPosition = theInputFileReader.BaseStream.Position;
				SourceVector4D aTangent = new SourceVector4D();
				aTangent.x = theInputFileReader.ReadSingle();
				aTangent.y = theInputFileReader.ReadSingle();
				aTangent.z = theInputFileReader.ReadSingle();
				aTangent.w = theInputFileReader.ReadSingle();
				aModel.theTangents.Add(aTangent);
			}
		}
	}

	private void ReadBoneWeights(long modelInputFileStreamPosition, SourceMdlModel31 aModel)
	{
		if (aModel.vertexCount <= 0 || aModel.boneWeightsOffset_MDL27to30 == 0 || aModel.theVertexes == null)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.boneWeightsOffset_MDL27to30, SeekOrigin.Begin);
			foreach (SourceMdlVertex31 aVertex in aModel.theVertexes)
			{
				SourceMdlBoneWeight31 aBoneWeight = new SourceMdlBoneWeight31();
				aVertex.boneWeight.bone[0] = theInputFileReader.ReadInt32();
				aVertex.boneWeight.bone[1] = theInputFileReader.ReadInt32();
				aVertex.boneWeight.bone[2] = theInputFileReader.ReadInt32();
				aVertex.boneWeight.bone[3] = theInputFileReader.ReadInt32();
				aVertex.boneWeight.weight[0] = theInputFileReader.ReadSingle();
				aVertex.boneWeight.weight[1] = theInputFileReader.ReadSingle();
				aVertex.boneWeight.weight[2] = theInputFileReader.ReadSingle();
				aVertex.boneWeight.weight[3] = theInputFileReader.ReadSingle();
				aVertex.boneWeight.boneCount = theInputFileReader.ReadInt16();
				aVertex.boneWeight.material = theInputFileReader.ReadInt16();
				aVertex.boneWeight.firstRef = theInputFileReader.ReadInt16();
				aVertex.boneWeight.lastRef = theInputFileReader.ReadInt16();
			}
		}
	}

	private void ReadNormals(long modelInputFileStreamPosition, SourceMdlModel31 aModel)
	{
		if (aModel.vertexCount <= 0 || aModel.normalOffset_MDL27to30 == 0 || aModel.theVertexes == null)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.normalOffset_MDL27to30, SeekOrigin.Begin);
			foreach (SourceMdlVertex31 aVertex in aModel.theVertexes)
			{
				aVertex.normal.x = theInputFileReader.ReadSingle();
				aVertex.normal.y = theInputFileReader.ReadSingle();
				aVertex.normal.z = theInputFileReader.ReadSingle();
				if (theMdlFileData.version == 27)
				{
					theInputFileReader.ReadSingle();
				}
			}
		}
	}

	private void ReadTexCoords(long modelInputFileStreamPosition, SourceMdlModel31 aModel)
	{
		if (aModel.vertexCount <= 0 || aModel.texCoordOffset_MDL27to30 == 0 || aModel.theVertexes == null)
		{
			return;
		}
		checked
		{
			theInputFileReader.BaseStream.Seek(modelInputFileStreamPosition + aModel.texCoordOffset_MDL27to30, SeekOrigin.Begin);
			foreach (SourceMdlVertex31 aVertex in aModel.theVertexes)
			{
				aVertex.texCoordX = theInputFileReader.ReadSingle();
				aVertex.texCoordY = theInputFileReader.ReadSingle();
			}
		}
	}
}
