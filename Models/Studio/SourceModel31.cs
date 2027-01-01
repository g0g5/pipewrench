#nullable disable
using System;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceModel31 : SourceModel2531
{
	private SourceMdlFileData31 theMdlFileData;

	protected override void Bind(StudioModel model)
	{
		theMdlFileData = (SourceMdlFileData31)model.Mdl;
		theVtxFileData = (SourceVtxFileData06)model.Vtx;
	}

	private SourceVtxFileData06 theVtxFileData;

	public override bool HasMeshData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 } && theVtxFileData != null;

	public override bool HasLodMeshData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 } && theVtxFileData is { lodCount: > 1 };

	public override bool HasPhysicsMeshData => thePhyFileDataGeneric != null && thePhyFileDataGeneric.theSourcePhyCollisionDatas != null && !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 };

	public override bool HasProceduralBonesData => false;

	public override bool HasBoneAnimationData => theMdlFileData.theAnimationDescs is { Count: > 0 };

	public override bool HasVertexAnimationData => false;

	public SourceModel31(string mdlPathFileName, int mdlVersion)
		: base(mdlPathFileName, mdlVersion)
	{
	}

	public override void WriteReferenceMeshFiles(string modelOutputPath)
	{
		WriteMeshSmdFiles(modelOutputPath, 0, 0);
	}

	public override void WriteLodMeshFiles(string modelOutputPath)
	{
		WriteMeshSmdFiles(modelOutputPath, 1, checked(theVtxFileData.lodCount - 1));
	}

	public override void WriteBoneAnimationSmdFiles(string modelOutputPath)
	{
		checked
		{
			int num = theMdlFileData.theAnimationDescs.Count - 1;
			for (int anAnimDescIndex = 0; anAnimDescIndex <= num; anAnimDescIndex++)
			{
				SourceMdlAnimationDesc31 anAnimationDesc = theMdlFileData.theAnimationDescs[anAnimDescIndex];
				anAnimationDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(anAnimationDesc.theSmdRelativePathFileName, Name, anAnimationDesc.theName);
				string smdPathFileName = Path.Combine(modelOutputPath, anAnimationDesc.theSmdRelativePathFileName);
				WriteBoneAnimationSmdFile(smdPathFileName, null, anAnimationDesc);
			}
		}
	}

	public void WriteMeshSmdFile(string smdPathFileName, int lodIndex, SourceVtxModel06 aVtxModel, SourceMdlModel31 aModel, int bodyPartVertexIndexStart)
	{
		Render(smdPathFileName, () =>
		{
			SourceSmdFile31 smdFile = new SourceSmdFile31(theOutputFileTextWriter, theMdlFileData);
			smdFile.WriteHeaderComment();
			smdFile.WriteHeaderSection();
			smdFile.WriteNodesSection(lodIndex);
			smdFile.WriteSkeletonSection(lodIndex);
			smdFile.WriteTrianglesSection(lodIndex, aVtxModel, aModel, bodyPartVertexIndexStart);
		});
	}

	protected override void WriteQcFile()
	{
		SourceQcFile31 qcFile = new SourceQcFile31(theOutputFileTextWriter, theQcPathFileName, theMdlFileData, theVtxFileData, thePhyFileDataGeneric, theName);
		qcFile.WriteHeaderComment();
		qcFile.WriteModelNameCommand();
		qcFile.WriteStaticPropCommand();
		qcFile.WriteBodyGroupCommand();
		qcFile.WriteGroup("lod", qcFile.WriteGroupLod, includeLineIsCommented: false, includeLineIsIndented: false);
		qcFile.WriteSurfacePropCommand();
		qcFile.WriteIllumPositionCommand();
		qcFile.WriteEyePositionCommand();
		qcFile.WriteCdMaterialsCommand();
		qcFile.WriteTextureGroupCommand();
		if (StudioDefaults.DecompileDebugInfoFilesIsChecked)
		{
			qcFile.WriteTextureFileNameComments();
		}
		qcFile.WriteGroup("box", qcFile.WriteGroupBox, includeLineIsCommented: true, includeLineIsIndented: false);
		qcFile.WriteGroup("animation", qcFile.WriteGroupAnimation, includeLineIsCommented: false, includeLineIsIndented: false);
		qcFile.WriteGroup("collision", qcFile.WriteGroupCollision, includeLineIsCommented: false, includeLineIsIndented: false);
	}

	protected override void WriteMeshSmdFiles(string modelOutputPath, int lodStartIndex, int lodStopIndex)
	{
		int bodyPartVertexIndexStart = 0;
		checked
		{
			if (theVtxFileData.theVtxBodyParts != null && theMdlFileData.theBodyParts != null)
			{
				int num = theVtxFileData.theVtxBodyParts.Count - 1;
				for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
				{
					SourceVtxBodyPart06 aBodyPart = theVtxFileData.theVtxBodyParts[bodyPartIndex];
					if (aBodyPart.theVtxModels == null)
					{
						continue;
					}
					int num2 = aBodyPart.theVtxModels.Count - 1;
					for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
					{
						SourceVtxModel06 aVtxModel = aBodyPart.theVtxModels[modelIndex];
						if (aVtxModel.theVtxModelLods == null)
						{
							continue;
						}
						SourceMdlModel31 aBodyModel = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex];
						if (aBodyModel.name[0] == '\0' && aVtxModel.theVtxModelLods[0].theVtxMeshes == null)
						{
							continue;
						}
						for (int lodIndex = lodStartIndex; lodIndex <= lodStopIndex && lodIndex < aVtxModel.theVtxModelLods.Count; lodIndex++)
						{
							string bodyModelName = theMdlFileData.theSequenceGroups[0].theFileName;
							if (string.IsNullOrEmpty(bodyModelName) || FileManager.FilePathHasInvalidChars(bodyModelName))
							{
								bodyModelName = new string(theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].name);
							}
							aBodyModel.theSmdFileNames[lodIndex] = SourceFileNamesModule.CreateBodyGroupSmdFileName(aBodyModel.theSmdFileNames[lodIndex], bodyPartIndex, modelIndex, lodIndex, theName, bodyModelName);
							string smdPathFileName = Path.Combine(modelOutputPath, aBodyModel.theSmdFileNames[lodIndex]);
							WriteMeshSmdFile(smdPathFileName, lodIndex, aVtxModel, aBodyModel, bodyPartVertexIndexStart);
						}
						bodyPartVertexIndexStart += aBodyModel.vertexCount;
					}
				}
			}
		}
	}

	protected override void WritePhysicsMeshSmdFile()
	{
		SourceSmdFile31 physicsMeshSmdFile = new SourceSmdFile31(theOutputFileTextWriter, theMdlFileData, thePhyFileDataGeneric);
		physicsMeshSmdFile.WriteHeaderComment();
		physicsMeshSmdFile.WriteHeaderSection();
		physicsMeshSmdFile.WriteNodesSection(-1);
		physicsMeshSmdFile.WriteSkeletonSection(-1);
		physicsMeshSmdFile.WriteTrianglesSectionForPhysics();
	}

	protected override void WriteBoneAnimationSmdFile(SourceMdlSequenceDescBase aSequenceDesc, SourceMdlAnimationDescBase anAnimationDesc)
	{
		SourceSmdFile31 smdFile = new SourceSmdFile31(theOutputFileTextWriter, theMdlFileData);
		smdFile.WriteHeaderComment();
		smdFile.WriteHeaderSection();
		smdFile.WriteNodesSection(-1);
		smdFile.WriteSkeletonSectionForAnimation(aSequenceDesc, anAnimationDesc);
	}
}
