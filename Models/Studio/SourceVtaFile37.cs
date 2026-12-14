#nullable disable
using System;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceVtaFile37
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData37 theMdlFileData;

	private SourceMdlBodyPart37 theBodyPart;

	public SourceVtaFile37(StreamWriter outputFileStream, SourceMdlFileData37 mdlFileData, SourceMdlBodyPart37 bodyPart)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
		theBodyPart = bodyPart;
	}

	public void WriteHeaderComment()
	{
		Common.WriteHeaderComment(theOutputFileStreamWriter);
	}

	public void WriteHeaderSection()
	{
		string line = "";
		line = "version 1";
		theOutputFileStreamWriter.WriteLine(line);
	}

	public void WriteNodesSection()
	{
		string line = "";
		line = "nodes";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				string name = theMdlFileData.theBones[boneIndex].theName;
				line = "  ";
				line += boneIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " \"";
				line += name;
				line += "\" ";
				line += theMdlFileData.theBones[boneIndex].parentBoneIndex.ToString(StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteSkeletonSectionForVertexAnimation()
	{
		string line = "";
		line = "skeleton";
		theOutputFileStreamWriter.WriteLine(line);
		line = ((!StudioDefaults.DecompileStricterFormatIsChecked) ? "  time 0 # basis shape key" : "time 0 # basis shape key");
		theOutputFileStreamWriter.WriteLine(line);
		int timeIndex = 1;
		checked
		{
			int num = theBodyPart.theFlexFrames.Count - 1;
			for (int flexTimeIndex = 1; flexTimeIndex <= num; flexTimeIndex++)
			{
				FlexFrame37 aFlexFrame = theBodyPart.theFlexFrames[flexTimeIndex];
				line = ((!StudioDefaults.DecompileStricterFormatIsChecked) ? "  time " : "time ");
				line += timeIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " # ";
				line += aFlexFrame.flexDescription;
				theOutputFileStreamWriter.WriteLine(line);
				timeIndex++;
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteVertexAnimationSection()
	{
		string line = "";
		line = "vertexanimation";
		theOutputFileStreamWriter.WriteLine(line);
		line = ((!StudioDefaults.DecompileStricterFormatIsChecked) ? "  time 0 # basis shape key" : "time 0 # basis shape key");
		theOutputFileStreamWriter.WriteLine(line);
		int beginVertexIndex = 0;
		int endVertexIndex = 0;
		int bodyVertexCount = 0;
		checked
		{
			int num = theMdlFileData.theBodyParts.Count - 1;
			for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
			{
				SourceMdlBodyPart37 aBodyPart = theMdlFileData.theBodyParts[bodyPartIndex];
				if (theBodyPart == aBodyPart)
				{
					beginVertexIndex = bodyVertexCount;
					endVertexIndex = bodyVertexCount;
				}
				if (aBodyPart.theModels != null && aBodyPart.theModels.Count > 0)
				{
					int num2 = aBodyPart.theModels.Count - 1;
					for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
					{
						SourceMdlModel37 aModel = aBodyPart.theModels[modelIndex];
						bodyVertexCount += aModel.vertexCount;
					}
				}
				if (theBodyPart == aBodyPart)
				{
					endVertexIndex = bodyVertexCount - 1;
				}
			}
			{
				int num3 = theMdlFileData.theVertexes.Count - 1;
				for (int vertexIndex = 0; vertexIndex <= num3; vertexIndex++)
				{
					SourceMdlVertex37 aVertex = theMdlFileData.theVertexes[vertexIndex];
					line = "    ";
					line += vertexIndex.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.position.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.position.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.position.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.normal.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.normal.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.normal.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			int timeIndex = 1;
			int num4 = theBodyPart.theFlexFrames.Count - 1;
			for (int flexTimeIndex = 1; flexTimeIndex <= num4; flexTimeIndex++)
			{
				FlexFrame37 aFlexFrame = theBodyPart.theFlexFrames[flexTimeIndex];
				line = ((!StudioDefaults.DecompileStricterFormatIsChecked) ? "  time " : "time ");
				line += timeIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " # ";
				line += aFlexFrame.flexDescription;
				theOutputFileStreamWriter.WriteLine(line);
				int num5 = aFlexFrame.flexes.Count - 1;
				for (int x = 0; x <= num5; x++)
				{
					WriteVertexAnimLines(aFlexFrame.flexes[x], aFlexFrame.bodyAndMeshVertexIndexStarts[x]);
				}
				timeIndex++;
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void WriteVertexAnimLines(SourceMdlFlex37 aFlex, int bodyAndMeshVertexIndexStart)
	{
		checked
		{
			int num = aFlex.theVertAnims.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlVertAnim37 aVertAnim = aFlex.theVertAnims[i];
				int vertexIndex = aVertAnim.index + bodyAndMeshVertexIndexStart;
				SourceMdlVertex37 aVertex = theMdlFileData.theVertexes[vertexIndex];
				double positionX = aVertex.position.x + aVertAnim.delta.x;
				double positionY = aVertex.position.y + aVertAnim.delta.y;
				double positionZ = aVertex.position.z + aVertAnim.delta.z;
				double normalX = aVertex.normal.x + aVertAnim.nDelta.x;
				double normalY = aVertex.normal.y + aVertAnim.nDelta.y;
				double normalZ = aVertex.normal.z + aVertAnim.nDelta.z;
				string line = "    ";
				line += vertexIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				line += positionX.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += positionY.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += positionZ.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += normalX.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += normalY.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += normalZ.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
		}
	}
}
