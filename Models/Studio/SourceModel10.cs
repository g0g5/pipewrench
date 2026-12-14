#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceModel10 : SourceModel06
{
	private SourceMdlFileData10 theMdlFileData;

	internal override bool ContainsMesh => theMdlFileData.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true;

	private List<SourceMdlFileData10> theSequenceGroupMdlFileDatas10;

	private SourceMdlFileData10 theTextureMdlFileData10;

	private bool theExternalTexturesAreUsed;

	public override bool HasMeshData => theMdlFileData.theBones is { Count: > 0 };

	public override bool HasBoneAnimationData => theMdlFileData.theSequences is { Count: > 0 };

	public override bool HasTextureFileData => theMdlFileData.textureCount > 0 || theTextureMdlFileData10 != null;

	public SourceModel10(string mdlPathFileName, int mdlVersion)
		: base(mdlPathFileName, mdlVersion)
	{
		theExternalTexturesAreUsed = false;
	}

	public override void WriteReferenceMeshFiles(string modelOutputPath)
	{
		checked
		{
			if (theMdlFileData.theBodyParts != null)
			{
				int num = theMdlFileData.theBodyParts.Count - 1;
				for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
				{
					SourceMdlBodyPart10 aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
					if (aBodyPart.theModels == null)
					{
						continue;
					}
					int num2 = aBodyPart.theModels.Count - 1;
					for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
					{
						SourceMdlModel10 aBodyModel = aBodyPart.theModels[modelIndex];
						if (Operators.CompareString(aBodyModel.theName, "blank", TextCompare: false) != 0)
						{
							aBodyModel.theSmdFileName = SourceFileNamesModule.CreateBodyGroupSmdFileName(aBodyModel.theSmdFileName, bodyPartIndex, modelIndex, 0, theName, aBodyModel.theName);
							string smdPathFileName = Path.Combine(modelOutputPath, aBodyModel.theSmdFileName);
							WriteMeshSmdFile(smdPathFileName, aBodyModel);
						}
					}
				}
			}
		}
	}

	public override void WriteBoneAnimationSmdFiles(string modelOutputPath)
	{
		checked
		{
			int num = theMdlFileData.theSequences.Count - 1;
			for (int aSequenceIndex = 0; aSequenceIndex <= num; aSequenceIndex++)
			{
				SourceMdlSequenceDesc10 aSequenceDesc = theMdlFileData.theSequences[aSequenceIndex];
				int num2 = aSequenceDesc.blendCount - 1;
				for (int blendIndex = 0; blendIndex <= num2; blendIndex++)
				{
					if (aSequenceDesc.blendCount == 1)
					{
						aSequenceDesc.theSmdRelativePathFileNames[blendIndex] = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(aSequenceDesc.theSmdRelativePathFileNames[blendIndex], theName, aSequenceDesc.theName, -1);
					}
					else
					{
						aSequenceDesc.theSmdRelativePathFileNames[blendIndex] = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(aSequenceDesc.theSmdRelativePathFileNames[blendIndex], theName, aSequenceDesc.theName, blendIndex);
					}
					string smdPathFileName = Path.Combine(modelOutputPath, aSequenceDesc.theSmdRelativePathFileNames[blendIndex]);
					WriteBoneAnimationSmdFile(smdPathFileName, aSequenceDesc, blendIndex);
				}
			}
		}
	}

	public override void WriteTextureFiles(string modelOutputPath)
	{
		List<SourceMdlTexture10> aTextureList;
		if (theMdlFileData.theTextures is { Count: > 0 })
		{
			aTextureList = theMdlFileData.theTextures;
		}
		else
		{
			if (theTextureMdlFileData10 == null)
			{
				return;
			}
			aTextureList = theTextureMdlFileData10.theTextures;
		}
		checked
		{
			int num = aTextureList.Count - 1;
			for (int textureIndex = 0; textureIndex <= num; textureIndex++)
			{
				SourceMdlTexture10 aTexture = aTextureList[textureIndex];
				string texturePathFileName = Path.Combine(modelOutputPath, aTexture.theFileName);
				BitmapFile aBitmap = new BitmapFile(aTexture.width, aTexture.height, aTexture.theData);
				WriteOutput(texturePathFileName, aBitmap.Write);
			}
		}
	}

	public void WriteBoneAnimationSmdFile(string smdPathFileName, SourceMdlSequenceDesc10 aSequence, int blendIndex)
	{
		Render(smdPathFileName, () =>
		{
			SourceSmdFile10 smdFile = new SourceSmdFile10(theOutputFileTextWriter, theMdlFileData);
			smdFile.WriteHeaderSection();
			smdFile.WriteNodesSection();
			smdFile.WriteSkeletonSectionForAnimation(aSequence, blendIndex);
		});
	}

	protected override void ReadMdlFileHeader_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData10();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceMdlFile10 mdlFile = new SourceMdlFile10(theInputFileReader, theMdlFileData);
		mdlFile.ReadMdlHeader();
	}

	protected override void ReadMdlFile_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData10();
			theMdlFileDataGeneric = theMdlFileData;
		}
		theMdlFileData.theFileName = theName;
		SourceMdlFile10 mdlFile = new SourceMdlFile10(theInputFileReader, theMdlFileData);
		mdlFile.ReadMdlHeader();
		mdlFile.ReadBones();
		mdlFile.ReadBoneControllers();
		mdlFile.ReadAttachments();
		mdlFile.ReadHitboxes();
		mdlFile.ReadSequences();
		mdlFile.ReadSequenceGroups();
		mdlFile.ReadTransitions();
		mdlFile.ReadAnimations(0);
		mdlFile.ReadBodyParts();
		mdlFile.ReadTextures();
		mdlFile.ReadSkins();
		if (theMdlFileData.theBones != null) mdlFile.BuildBoneTransforms();
	}

	protected override void ReadSequenceGroupMdlFile(int sequenceGroupIndex)
	{
		if (theSequenceGroupMdlFileDatas10 == null)
		{
			theSequenceGroupMdlFileDatas10 = new List<SourceMdlFileData10>();
		}
		SourceMdlFileData10 aSequenceGroupMdlFileData10 = new SourceMdlFileData10();
		aSequenceGroupMdlFileData10.theBones = theMdlFileData.theBones;
		aSequenceGroupMdlFileData10.theSequences = theMdlFileData.theSequences;
		SourceMdlFile10 sequenceGroupMdlFile = new SourceMdlFile10(theInputFileReader, aSequenceGroupMdlFileData10);
		sequenceGroupMdlFile.ReadSequenceGroupMdlHeader();
		theMdlFileData.theSequenceGroupFileHeaders[sequenceGroupIndex].theActualFileSize = aSequenceGroupMdlFileData10.theActualFileSize;
		sequenceGroupMdlFile.ReadAnimations(sequenceGroupIndex);
		theSequenceGroupMdlFileDatas10.Add(aSequenceGroupMdlFileData10);
	}

	protected override void ReadTextureMdlFile_Internal()
	{
		if (theTextureMdlFileData10 == null)
		{
			theTextureMdlFileData10 = new SourceMdlFileData10();
		}
		SourceMdlFile10 textureMdlFile = new SourceMdlFile10(theInputFileReader, theTextureMdlFileData10);
		textureMdlFile.ReadMdlHeader();
		if (theTextureMdlFileData10.textureCount <= 0)
			throw new InvalidDataException("External texture MDL has no textures.");
		textureMdlFile.ReadTextures();
		textureMdlFile.ReadSkins();
		if (theMdlFileData.theTextures == null)
		{
			theExternalTexturesAreUsed = true;
		}
	}

	protected override void WriteQcFile()
	{
		if (theExternalTexturesAreUsed)
		{
			theMdlFileData.skinReferenceCount = theTextureMdlFileData10.skinReferenceCount;
			theMdlFileData.skinFamilyCount = theTextureMdlFileData10.skinFamilyCount;
			theMdlFileData.theSkinFamilies = theTextureMdlFileData10.theSkinFamilies;
			theMdlFileData.theTextures = theTextureMdlFileData10.theTextures;
		}
		SourceQcFile10 qcFile = new SourceQcFile10(theOutputFileTextWriter, theQcPathFileName, theMdlFileData, theName);
		qcFile.WriteHeaderComment();
		qcFile.WriteModelNameCommand();
		qcFile.WriteCDCommand();
		qcFile.WriteCDTextureCommand();
		qcFile.WriteClipToTexturesCommand();
		qcFile.WriteScaleCommand();
		qcFile.WriteBodyGroupCommand();
		qcFile.WriteFlagsCommand();
		qcFile.WriteEyePositionCommand();
		qcFile.WriteExternalTexturesCommand();
		qcFile.WriteTextureGroupCommand();
		qcFile.WriteTexRenderMode();
		qcFile.WriteAttachmentCommand();
		qcFile.WriteCBoxCommand();
		qcFile.WriteBBoxCommand();
		qcFile.WriteHBoxCommands();
		qcFile.WriteControllerCommand();
		qcFile.WriteSequenceGroupSizeCommand();
		qcFile.WriteSequenceCommands();
		if (theExternalTexturesAreUsed)
		{
			theMdlFileData.skinReferenceCount = 0;
			theMdlFileData.skinFamilyCount = 0;
			theMdlFileData.theSkinFamilies = null;
			theMdlFileData.theTextures = null;
		}
	}

	protected void WriteMeshSmdFile(string smdPathFileName, SourceMdlModel10 aModel)
	{
		Render(smdPathFileName, () =>
		{
			WriteMeshSmdFile(aModel);
		});
	}

	protected void WriteMeshSmdFile(SourceMdlModel10 aModel)
	{
		if (theExternalTexturesAreUsed)
		{
			theMdlFileData.theTextures = theTextureMdlFileData10.theTextures;
		}
		SourceSmdFile10 smdFile = new SourceSmdFile10(theOutputFileTextWriter, theMdlFileData);
		smdFile.WriteHeaderSection();
		smdFile.WriteNodesSection();
		smdFile.WriteSkeletonSection();
		smdFile.WriteTrianglesSection(aModel);
		if (theExternalTexturesAreUsed)
		{
			theMdlFileData.theTextures = null;
		}
	}
}
