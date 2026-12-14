#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceModel06 : SourceModel
{
	private SourceMdlFileData06 theMdlFileData;

	internal override bool ContainsMesh => theMdlFileData.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true;

	public override bool HasMeshData => theMdlFileData.theBones is { Count: > 0 };

	public override bool HasBoneAnimationData => theMdlFileData.theSequences is { Count: > 0 };

	public override bool HasTextureFileData => theMdlFileData.theTextures is { Count: > 0 };

	public SourceModel06(string mdlPathFileName, int mdlVersion)
		: base(mdlPathFileName, mdlVersion)
	{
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
					SourceMdlBodyPart06 aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
					if (aBodyPart.theModels == null)
					{
						continue;
					}
					int num2 = aBodyPart.theModels.Count - 1;
					for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
					{
						SourceMdlModel06 aBodyModel = aBodyPart.theModels[modelIndex];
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
				SourceMdlSequenceDesc06 aSequenceDesc = theMdlFileData.theSequences[aSequenceIndex];
				int num2 = aSequenceDesc.blendCount - 1;
				for (int blendIndex = 0; blendIndex <= num2; blendIndex++)
				{
					if (aSequenceDesc.blendCount == 1)
					{
						aSequenceDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(aSequenceDesc.theSmdRelativePathFileName, theName, aSequenceDesc.theName, -1);
					}
					else
					{
						aSequenceDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(aSequenceDesc.theSmdRelativePathFileName, theName, aSequenceDesc.theName, blendIndex);
					}
					string smdPathFileName = Path.Combine(modelOutputPath, aSequenceDesc.theSmdRelativePathFileName);
					WriteBoneAnimationSmdFile(smdPathFileName, aSequenceDesc, blendIndex);
				}
			}
		}
	}

	public override void WriteTextureFiles(string modelOutputPath)
	{
		checked
		{
			if (theMdlFileData.theTextures is { Count: > 0 })
			{
				List<SourceMdlTexture06> aTextureList = theMdlFileData.theTextures;
				int num = aTextureList.Count - 1;
				for (int textureIndex = 0; textureIndex <= num; textureIndex++)
				{
					SourceMdlTexture06 aTexture = aTextureList[textureIndex];
					string texturePathFileName = Path.Combine(modelOutputPath, aTexture.theFileName);
					BitmapFile aBitmap = new BitmapFile(aTexture.width, aTexture.height, aTexture.theData);
					WriteOutput(texturePathFileName, aBitmap.Write);
				}
			}
			return;
		}
	}

	protected override void ReadMdlFileHeader_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData06();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceMdlFile06 mdlFile = new SourceMdlFile06(theInputFileReader, theMdlFileData);
		mdlFile.ReadMdlHeader();
	}

	protected override void ReadMdlFile_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData06();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceMdlFile06 mdlFile = new SourceMdlFile06(theInputFileReader, theMdlFileData);
		mdlFile.ReadMdlHeader();
		mdlFile.ReadBones();
		mdlFile.ReadBoneControllers();
		mdlFile.ReadSequences();
		mdlFile.ReadAnimations();
		mdlFile.ReadBodyParts();
		mdlFile.ReadTextures();
		mdlFile.ReadSkins();
		if (HasBoneAnimationData) mdlFile.GetBoneDataFromFirstSequenceFirstFrame();
		if (theMdlFileData.theBones != null) mdlFile.BuildBoneTransforms();
	}

	protected override void WriteQcFile()
	{
		SourceQcFile06 qcFile = new SourceQcFile06(theOutputFileTextWriter, theQcPathFileName, theMdlFileData, theName);
		qcFile.WriteHeaderComment();
		qcFile.WriteModelNameCommand();
		qcFile.WriteBodyGroupCommand();
		qcFile.WriteControllerCommand();
		qcFile.WriteSequenceCommands();
	}

	protected void WriteMeshSmdFile(string smdPathFileName, SourceMdlModel06 aModel)
	{
		Render(smdPathFileName, () =>
		{
			WriteMeshSmdFile(aModel);
		});
	}

	protected void WriteMeshSmdFile(SourceMdlModel06 aModel)
	{
		bool externalTexturesAreUsed = false;
		SourceSmdFile06 smdFile = new SourceSmdFile06(theOutputFileTextWriter, theMdlFileData);
		smdFile.WriteHeaderComment();
		smdFile.WriteHeaderSection();
		smdFile.WriteNodesSection();
		smdFile.WriteSkeletonSection();
		smdFile.WriteTrianglesSection(aModel);
		if (externalTexturesAreUsed)
		{
			theMdlFileData.theTextures = null;
		}
	}

	public void WriteBoneAnimationSmdFile(string smdPathFileName, SourceMdlSequenceDesc06 aSequence, int blendIndex)
	{
		Render(smdPathFileName, () =>
		{
			SourceSmdFile06 smdFile = new SourceSmdFile06(theOutputFileTextWriter, theMdlFileData);
			smdFile.WriteHeaderComment();
			smdFile.WriteHeaderSection();
			smdFile.WriteNodesSection();
			smdFile.WriteSkeletonSectionForAnimation(aSequence, blendIndex);
		});
	}
}
