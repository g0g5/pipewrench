#nullable disable
using System;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceVtaFile2531
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData2531 theMdlFileData;

	public SourceVtaFile2531(StreamWriter outputFileStream, SourceMdlFileData2531 mdlFileData)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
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
			int num = theMdlFileData.theFlexFrames.Count - 1;
			for (int flexTimeIndex = 1; flexTimeIndex <= num; flexTimeIndex++)
			{
				FlexFrame2531 aFlexFrame = theMdlFileData.theFlexFrames[flexTimeIndex];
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
				SourceMdlModel2531 aBodyModel = theMdlFileData.theBodyParts[0].theModels[0];
				int vertexCount;
				if (aBodyModel.vertexListType != 0)
				{
					vertexCount = ((aBodyModel.vertexListType == 1) ? aBodyModel.theVertexesType1.Count : ((aBodyModel.vertexListType == 2) ? aBodyModel.theVertexesType2.Count : 0));
				}
				else
				{
					vertexCount = aBodyModel.theVertexesType0.Count;
				}
				SourceVector position = new SourceVector();
				SourceVector normal = new SourceVector();
				int num = vertexCount - 1;
				for (int vertexIndex = 0; vertexIndex <= num; vertexIndex++)
				{
					unchecked
					{
						if (aBodyModel.vertexListType == 0)
						{
							position.x = aBodyModel.theVertexesType0[vertexIndex].position.x;
							position.y = aBodyModel.theVertexesType0[vertexIndex].position.y;
							position.z = aBodyModel.theVertexesType0[vertexIndex].position.z;
							normal.x = aBodyModel.theVertexesType0[vertexIndex].normal.x;
							normal.y = aBodyModel.theVertexesType0[vertexIndex].normal.y;
							normal.z = aBodyModel.theVertexesType0[vertexIndex].normal.z;
						}
						else if (aBodyModel.vertexListType == 1)
						{
							position.x = (double)(int)aBodyModel.theVertexesType1[vertexIndex].positionX / 65535.0 * theMdlFileData.hullMinPosition.y;
							position.y = (double)(int)aBodyModel.theVertexesType1[vertexIndex].positionY / 65535.0 * theMdlFileData.hullMinPosition.z;
							position.z = (double)(int)aBodyModel.theVertexesType1[vertexIndex].positionZ / 65535.0 * theMdlFileData.hullMinPosition.x;
							normal.x = (double)(int)aBodyModel.theVertexesType1[vertexIndex].normalX / 65535.0 * theMdlFileData.hullMaxPosition.x;
							normal.y = (double)(int)aBodyModel.theVertexesType1[vertexIndex].normalY / 65535.0 * theMdlFileData.hullMaxPosition.y;
							normal.z = (double)(int)aBodyModel.theVertexesType1[vertexIndex].normalZ / 65535.0 * theMdlFileData.hullMaxPosition.z;
						}
						else if (aBodyModel.vertexListType == 2)
						{
							position.x = (double)(int)aBodyModel.theVertexesType2[vertexIndex].positionX / 255.0 * theMdlFileData.hullMinPosition.y;
							position.y = (double)(int)aBodyModel.theVertexesType2[vertexIndex].positionY / 255.0 * theMdlFileData.hullMinPosition.z;
							position.z = (double)(int)aBodyModel.theVertexesType2[vertexIndex].positionZ / 255.0 * theMdlFileData.hullMinPosition.x;
							normal.x = (double)(int)aBodyModel.theVertexesType2[vertexIndex].normalX / 255.0 * theMdlFileData.hullMaxPosition.x;
							normal.y = (double)(int)aBodyModel.theVertexesType2[vertexIndex].normalY / 255.0 * theMdlFileData.hullMaxPosition.y;
							normal.z = (double)(int)aBodyModel.theVertexesType2[vertexIndex].normalZ / 255.0 * theMdlFileData.hullMaxPosition.z;
						}
						line = "    ";
						line += vertexIndex.ToString(StudioDefaults.InternalNumberFormat);
						line += " ";
						line += position.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += position.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += position.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += normal.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += normal.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
						line += " ";
						line += normal.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
						theOutputFileStreamWriter.WriteLine(line);
					}
				}
			}
			{
				int timeIndex = 1;
				int num2 = theMdlFileData.theFlexFrames.Count - 1;
				for (int flexTimeIndex = 1; flexTimeIndex <= num2; flexTimeIndex++)
				{
					FlexFrame2531 aFlexFrame = theMdlFileData.theFlexFrames[flexTimeIndex];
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
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void WriteVertexAnimLines(SourceMdlFlex2531 aFlex, int bodyAndMeshVertexIndexStart)
	{
		SourceVector position = new SourceVector();
		SourceVector normal = new SourceVector();
		checked
		{
			SourceMdlModel2531 aBodyModel = theMdlFileData.theBodyParts[0].theModels[0];
			int num = aFlex.theVertAnims.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				SourceMdlVertAnim2531 aVertAnim = aFlex.theVertAnims[i];
				int vertexIndex = aVertAnim.index + bodyAndMeshVertexIndexStart;
				unchecked
				{
					if (aBodyModel.vertexListType == 0)
					{
						position.x = aBodyModel.theVertexesType0[vertexIndex].position.x;
						position.y = aBodyModel.theVertexesType0[vertexIndex].position.y;
						position.z = aBodyModel.theVertexesType0[vertexIndex].position.z;
						normal.x = aBodyModel.theVertexesType0[vertexIndex].normal.x;
						normal.y = aBodyModel.theVertexesType0[vertexIndex].normal.y;
						normal.z = aBodyModel.theVertexesType0[vertexIndex].normal.z;
					}
					else if (aBodyModel.vertexListType == 1)
					{
						position.x = (double)(int)aBodyModel.theVertexesType1[vertexIndex].positionX / 65535.0 * theMdlFileData.hullMinPosition.y;
						position.y = (double)(int)aBodyModel.theVertexesType1[vertexIndex].positionY / 65535.0 * theMdlFileData.hullMinPosition.z;
						position.z = (double)(int)aBodyModel.theVertexesType1[vertexIndex].positionZ / 65535.0 * theMdlFileData.hullMinPosition.x;
						normal.x = (double)(int)aBodyModel.theVertexesType1[vertexIndex].normalX / 65535.0 * theMdlFileData.hullMaxPosition.x;
						normal.y = (double)(int)aBodyModel.theVertexesType1[vertexIndex].normalY / 65535.0 * theMdlFileData.hullMaxPosition.y;
						normal.z = (double)(int)aBodyModel.theVertexesType1[vertexIndex].normalZ / 65535.0 * theMdlFileData.hullMaxPosition.z;
					}
					else if (aBodyModel.vertexListType == 2)
					{
						position.x = (double)(int)aBodyModel.theVertexesType2[vertexIndex].positionX / 255.0 * theMdlFileData.hullMinPosition.y;
						position.y = (double)(int)aBodyModel.theVertexesType2[vertexIndex].positionY / 255.0 * theMdlFileData.hullMinPosition.z;
						position.z = (double)(int)aBodyModel.theVertexesType2[vertexIndex].positionZ / 255.0 * theMdlFileData.hullMinPosition.x;
						normal.x = (double)(int)aBodyModel.theVertexesType2[vertexIndex].normalX / 255.0 * theMdlFileData.hullMaxPosition.x;
						normal.y = (double)(int)aBodyModel.theVertexesType2[vertexIndex].normalY / 255.0 * theMdlFileData.hullMaxPosition.y;
						normal.z = (double)(int)aBodyModel.theVertexesType2[vertexIndex].normalZ / 255.0 * theMdlFileData.hullMaxPosition.z;
					}
					position.x -= (double)aVertAnim.deltaX / 327670.0;
					position.y -= (double)aVertAnim.deltaY / 327670.0;
					position.z -= (double)aVertAnim.deltaZ / 327670.0;
					string line = "    ";
					line += vertexIndex.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					line += position.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += position.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += position.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += normal.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += normal.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += normal.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
		}
	}
}
