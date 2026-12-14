#nullable disable
using System;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceVtaFile49
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData49 theMdlFileData;

	private SourceVvdFileData04 theVvdFileData;

	private SourceMdlBodyPart theBodyPart;

	public SourceVtaFile49(StreamWriter outputFileStream, SourceMdlFileData49 mdlFileData, SourceVvdFileData04 vvdFileData, SourceMdlBodyPart bodyPart)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
		theVvdFileData = vvdFileData;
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
				FlexFrame aFlexFrame = theBodyPart.theFlexFrames[flexTimeIndex];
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
		checked
		{
			{
				int num = theVvdFileData.theVertexes.Count - 1;
				for (int vertexIndex = 0; vertexIndex <= num; vertexIndex++)
				{
					SourceVertex aVertex = ((theVvdFileData.fixupCount != 0) ? theVvdFileData.theFixedVertexesByLod[0][vertexIndex] : theVvdFileData.theVertexes[vertexIndex]);
					line = "    ";
					line += vertexIndex.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.positionX.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.positionY.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.positionZ.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.normalX.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.normalY.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.normalZ.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			int timeIndex = 1;
			int num2 = theBodyPart.theFlexFrames.Count - 1;
			for (int flexTimeIndex = 1; flexTimeIndex <= num2; flexTimeIndex++)
			{
				FlexFrame aFlexFrame = theBodyPart.theFlexFrames[flexTimeIndex];
				line = ((!StudioDefaults.DecompileStricterFormatIsChecked) ? "  time " : "time ");
				line += timeIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " # ";
				line += aFlexFrame.flexDescription;
				theOutputFileStreamWriter.WriteLine(line);
				int num3 = aFlexFrame.flexes.Count - 1;
				for (int x = 0; x <= num3; x++)
				{
					WriteVertexAnimLines(aFlexFrame.flexes[x], aFlexFrame.bodyAndMeshVertexIndexStarts[x]);
				}
				timeIndex++;
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void WriteVertexAnimLines(SourceMdlFlex aFlex, int bodyAndMeshVertexIndexStart)
	{
		checked
		{
			int num = aFlex.theVertAnims.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlVertAnim aVertAnim = aFlex.theVertAnims[i];
				int vertexIndex = aVertAnim.index + bodyAndMeshVertexIndexStart;
				SourceVertex aVertex = ((theVvdFileData.fixupCount != 0) ? theVvdFileData.theFixedVertexesByLod[0][vertexIndex] : theVvdFileData.theVertexes[vertexIndex]);
				double positionX = aVertex.positionX + aVertAnim.get_flDelta(0).TheFloatValue;
				double positionY = aVertex.positionY + aVertAnim.get_flDelta(1).TheFloatValue;
				double positionZ = aVertex.positionZ + aVertAnim.get_flDelta(2).TheFloatValue;
				double normalX = aVertex.normalX + aVertAnim.get_flNDelta(0).TheFloatValue;
				double normalY = aVertex.normalY + aVertAnim.get_flNDelta(1).TheFloatValue;
				double normalZ = aVertex.normalZ + aVertAnim.get_flNDelta(2).TheFloatValue;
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
