#nullable disable
using System;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceSmdFile06
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData06 theMdlFileData;

	public SourceSmdFile06(StreamWriter outputFileStream, SourceMdlFileData06 mdlFileData)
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

	public void WriteSkeletonSection()
	{
		string line = "";
		SourceVector position = new SourceVector();
		SourceVector rotation = new SourceVector();
		line = "skeleton";
		theOutputFileStreamWriter.WriteLine(line);
		line = ((!StudioDefaults.DecompileStricterFormatIsChecked) ? "  time 0" : "time 0");
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				SourceMdlBone06 aBone = theMdlFileData.theBones[boneIndex];
				if (aBone.parentBoneIndex == -1)
				{
					position.x = aBone.position.y;
					position.y = 0.0 - aBone.position.x;
					position.z = aBone.position.z;
					rotation.x = aBone.rotation.x;
					rotation.y = aBone.rotation.y;
					rotation.z = aBone.rotation.z + MathModule.DegreesToRadians(-90.0);
				}
				else
				{
					position.x = aBone.position.x;
					position.y = aBone.position.y;
					position.z = aBone.position.z;
					rotation.x = aBone.rotation.x;
					rotation.y = aBone.rotation.y;
					rotation.z = aBone.rotation.z;
				}
				line = "    ";
				line += boneIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				line += position.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += position.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += position.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += rotation.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += rotation.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += rotation.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteSkeletonSectionForAnimation(SourceMdlSequenceDesc06 aSequenceDesc, int blendIndex)
	{
		string line = "";
		SourceVector position = new SourceVector();
		SourceVector rotation = new SourceVector();
		line = "skeleton";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = aSequenceDesc.frameCount - 1;
			for (int frameIndex = 0; frameIndex <= num; frameIndex++)
			{
				line = ((!StudioDefaults.DecompileStricterFormatIsChecked) ? "  time " : "time ");
				line += Conversions.ToString(frameIndex);
				theOutputFileStreamWriter.WriteLine(line);
				int num2 = theMdlFileData.theBones.Count - 1;
				for (int boneIndex = 0; boneIndex <= num2; boneIndex++)
				{
					SourceMdlBone06 aBone = theMdlFileData.theBones[boneIndex];
					SourceMdlAnimation06 anAnimation = aSequenceDesc.theAnimations[boneIndex];
					if (aBone.parentBoneIndex == -1)
					{
						position.x = anAnimation.theBonePositionsAndRotations[frameIndex].position.x;
						position.y = anAnimation.theBonePositionsAndRotations[frameIndex].position.y;
						position.z = anAnimation.theBonePositionsAndRotations[frameIndex].position.z;
						double scale = (double)frameIndex / (double)(aSequenceDesc.frameCount - 1);
						if ((aSequenceDesc.motiontype & SourceModule10.STUDIO_LX) == SourceModule10.STUDIO_LX)
						{
							position.x += scale * aSequenceDesc.linearmovement.x;
						}
						if ((aSequenceDesc.motiontype & SourceModule10.STUDIO_LY) == SourceModule10.STUDIO_LY)
						{
							position.y += scale * aSequenceDesc.linearmovement.y;
						}
						if ((aSequenceDesc.motiontype & SourceModule10.STUDIO_LZ) == SourceModule10.STUDIO_LZ)
						{
							position.z += scale * aSequenceDesc.linearmovement.z;
						}
						double tempValue = position.x;
						position.x = position.y;
						position.y = 0.0 - tempValue;
						rotation.x = anAnimation.theBonePositionsAndRotations[frameIndex].rotation.x;
						rotation.y = anAnimation.theBonePositionsAndRotations[frameIndex].rotation.y;
						rotation.z = anAnimation.theBonePositionsAndRotations[frameIndex].rotation.z + MathModule.DegreesToRadians(-90.0);
					}
					else
					{
						position.x = anAnimation.theBonePositionsAndRotations[frameIndex].position.x;
						position.y = anAnimation.theBonePositionsAndRotations[frameIndex].position.y;
						position.z = anAnimation.theBonePositionsAndRotations[frameIndex].position.z;
						rotation.x = anAnimation.theBonePositionsAndRotations[frameIndex].rotation.x;
						rotation.y = anAnimation.theBonePositionsAndRotations[frameIndex].rotation.y;
						rotation.z = anAnimation.theBonePositionsAndRotations[frameIndex].rotation.z;
					}
					line = "    ";
					line += boneIndex.ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					line += position.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += position.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += position.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += rotation.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += rotation.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += rotation.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteTrianglesSection(SourceMdlModel06 aBodyModel)
	{
		string line = "";
		string materialLine = "";
		string vertex1Line = "";
		string vertex2Line = "";
		string vertex3Line = "";
		line = "triangles";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			{
				if (aBodyModel.theMeshes != null)
				{
					int num = aBodyModel.theMeshes.Count - 1;
					for (int meshIndex = 0; meshIndex <= num; meshIndex++)
					{
						SourceMdlMesh06 aMesh = aBodyModel.theMeshes[meshIndex];
						int materialIndex = aMesh.skinref;
						SourceMdlTexture06 aTexture = theMdlFileData.theTextures[materialIndex];
						string materialName = aTexture.theFileName;
						if (aMesh.theVertexAndNormalIndexes == null)
						{
							continue;
						}
						int num2 = aMesh.theVertexAndNormalIndexes.Count - 3;
						for (int groupIndex = 0; groupIndex <= num2; groupIndex += 3)
						{
							materialLine = materialName;
							vertex1Line = GetVertexLine(aBodyModel, aMesh.theVertexAndNormalIndexes[groupIndex + 2], aTexture);
							vertex2Line = GetVertexLine(aBodyModel, aMesh.theVertexAndNormalIndexes[groupIndex + 1], aTexture);
							vertex3Line = GetVertexLine(aBodyModel, aMesh.theVertexAndNormalIndexes[groupIndex], aTexture);
							if (vertex1Line.StartsWith("// ") || vertex2Line.StartsWith("// ") || vertex3Line.StartsWith("// "))
							{
								materialLine = "// " + materialLine;
								if (!vertex1Line.StartsWith("// "))
								{
									vertex1Line = "// " + vertex1Line;
								}
								if (!vertex2Line.StartsWith("// "))
								{
									vertex2Line = "// " + vertex2Line;
								}
								if (!vertex3Line.StartsWith("// "))
								{
									vertex3Line = "// " + vertex3Line;
								}
							}
							theOutputFileStreamWriter.WriteLine(materialLine);
							theOutputFileStreamWriter.WriteLine(vertex1Line);
							theOutputFileStreamWriter.WriteLine(vertex2Line);
							theOutputFileStreamWriter.WriteLine(vertex3Line);
						}
					}
				}
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private string GetVertexLine(SourceMdlModel06 aBodyModel, SourceMdlTriangleVertex06 aStripGroup, SourceMdlTexture06 aTexture)
	{
		SourceVector vecin = new SourceVector();
		SourceVector position = new SourceVector();
		SourceVector normal = new SourceVector();
		string line = "";
		try
		{
			int boneIndex = aBodyModel.theVertexBoneInfos[aStripGroup.vertexIndex];
			SourceBoneTransform06 boneTransform = theMdlFileData.theBoneTransforms[boneIndex];
			MathModule.VectorCopy(aBodyModel.theModelDatas[0].theVertexes[aStripGroup.vertexIndex], ref vecin);
			SourceVector rawPosition = MathModule.VectorTransform(vecin, boneTransform.matrixColumn0, boneTransform.matrixColumn1, boneTransform.matrixColumn2, boneTransform.matrixColumn3);
			position.x = rawPosition.y;
			position.y = 0.0 - rawPosition.x;
			position.z = rawPosition.z;
			MathModule.VectorCopy(aBodyModel.theModelDatas[0].theNormals[aStripGroup.normalIndex], ref vecin);
			SourceVector rawNormal = MathModule.VectorRotate(vecin, boneTransform.matrixColumn0, boneTransform.matrixColumn1, boneTransform.matrixColumn2, boneTransform.matrixColumn3);
			MathModule.VectorNormalize(ref rawNormal);
			normal.x = rawNormal.y;
			normal.y = 0.0 - rawNormal.x;
			normal.z = rawNormal.z;
			double texCoordX = (double)aStripGroup.s / (double)aTexture.width;
			double texCoordY = 1.0 - (double)aStripGroup.t / (double)aTexture.height;
			line = "  ";
			line += boneIndex.ToString(StudioDefaults.InternalNumberFormat);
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
			line += " ";
			line += texCoordX.ToString("0.000000", StudioDefaults.InternalNumberFormat);
			line += " ";
			line += texCoordY.ToString("0.000000", StudioDefaults.InternalNumberFormat);
		}
		catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
		{
			line = "// " + line;
		}
		return line;
	}
}
