#nullable disable
using System;
using System.IO;

namespace Pipewrench.Assets.Studio;

internal abstract partial class SourceModel
{
	protected int theVersion;

	protected string theName;

	protected SourceMdlFileDataBase theMdlFileDataGeneric;

	protected SourceFileData theAniFileDataGeneric;

	protected SourcePhyFileData thePhyFileDataGeneric;

	protected BinaryReader theInputFileReader;

	protected StreamWriter theOutputFileTextWriter;

	protected string theQcPathFileName;

	public string ID => theMdlFileDataGeneric.theID;

	public int Version => theVersion;

	public string Name => theName;

	public virtual bool HasMeshData => false;

	public virtual bool HasLodMeshData => false;

	public virtual bool HasPhysicsMeshData => false;

	public virtual bool HasProceduralBonesData => false;

	public virtual bool HasBoneAnimationData => false;

	public virtual bool HasVertexAnimationData => false;

	public virtual bool HasTextureFileData => false;

	protected SourceModel(string mdlPathFileName, int mdlVersion)
	{
		theName = Path.GetFileNameWithoutExtension(mdlPathFileName);
		theVersion = mdlVersion;
	}

	public virtual void WriteQcFile(string qcPathFileName)
	{
		theQcPathFileName = qcPathFileName;
		Render(qcPathFileName, WriteQcFile);
	}

	public virtual void WriteReferenceMeshFiles(string modelOutputPath)
	{
	}

	public virtual void WriteLodMeshFiles(string modelOutputPath)
	{
	}

	public virtual void WriteMeshSmdFile(string smdPathFileName, int lodIndex, SourceVtxModel07 aVtxModel, SourceMdlModel aModel, int bodyPartVertexIndexStart)
	{
		Render(smdPathFileName, () =>
		{
			WriteMeshSmdFile(lodIndex, aVtxModel, aModel, bodyPartVertexIndexStart);
		});
	}

	public virtual void WritePhysicsMeshSmdFile(string modelOutputPath)
	{
	}

	public virtual void WriteBoneAnimationSmdFiles(string modelOutputPath)
	{
	}

	public virtual void WriteVertexAnimationVtaFiles(string modelOutputPath)
	{
	}

	public virtual void WriteBoneAnimationSmdFile(string smdPathFileName, SourceMdlSequenceDescBase aSequenceDesc, SourceMdlAnimationDescBase anAnimationDesc)
	{
		Render(smdPathFileName, () =>
		{
			WriteBoneAnimationSmdFile(aSequenceDesc, anAnimationDesc);
		});
	}

	public virtual void WriteVertexAnimationVtaFile(string vtaPathFileName, SourceMdlBodyPart bodyPart)
	{
		Render(vtaPathFileName, () =>
		{
			WriteVertexAnimationVtaFile(bodyPart);
		});
	}

	public virtual void WriteVrdFile(string vrdPathFileName)
	{
	}

	public virtual void WriteTextureFiles(string modelOutputPath)
	{
		return;
	}

	protected virtual void ReadAniFile_Internal()
	{
	}

	protected virtual void ReadMdlFile_Internal()
	{
	}

	protected virtual void ReadPhyFile_Internal()
	{
	}

	protected virtual void ReadSequenceGroupMdlFile(int sequenceGroupIndex)
	{
	}

	protected virtual void ReadTextureMdlFile_Internal()
	{
	}

	protected virtual void ReadVtxFile_Internal()
	{
	}

	protected virtual void ReadVvdFile_Internal()
	{
	}

	protected virtual void WriteQcFile()
	{
	}

	protected virtual void WriteMeshSmdFile(int lodIndex, SourceVtxModel07 aVtxModel, SourceMdlModel aModel, int bodyPartVertexIndexStart)
	{
	}

	protected virtual void WritePhysicsMeshSmdFile()
	{
	}

	protected virtual void WriteBoneAnimationSmdFile(SourceMdlSequenceDescBase aSequenceDesc, SourceMdlAnimationDescBase anAnimationDesc)
	{
	}

	protected virtual void WriteVertexAnimationVtaFile(SourceMdlBodyPart bodyPart)
	{
	}

	protected virtual void WriteVrdFile()
	{
	}

	protected virtual void WriteTextureFile()
	{
	}

	protected virtual void ReadMdlFileHeader_Internal()
	{
	}
}
