#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceSmdFile10
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData10 theMdlFileData;

	private SortedList<int, AnimationFrameLine> theAnimationFrameLines;

	public SourceSmdFile10(StreamWriter outputFileStream, SourceMdlFileData10 mdlFileData)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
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
		line = "skeleton";
		theOutputFileStreamWriter.WriteLine(line);
		line = ((!StudioDefaults.DecompileStricterFormatIsChecked) ? "  time 0" : "time 0");
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				line = "    ";
				line += boneIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				line += theMdlFileData.theBones[boneIndex].position.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += theMdlFileData.theBones[boneIndex].position.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += theMdlFileData.theBones[boneIndex].position.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += theMdlFileData.theBones[boneIndex].rotation.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += theMdlFileData.theBones[boneIndex].rotation.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += theMdlFileData.theBones[boneIndex].rotation.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteSkeletonSectionForAnimation(SourceMdlSequenceDesc10 aSequenceDesc, int blendIndex)
	{
		string line = "";
		SourceVector position = new SourceVector();
		SourceVector rotation = new SourceVector();
		line = "skeleton";
		theOutputFileStreamWriter.WriteLine(line);
		theAnimationFrameLines = new SortedList<int, AnimationFrameLine>();
		checked
		{
			int num = aSequenceDesc.frameCount - 1;
			for (int frameIndex = 0; frameIndex <= num; frameIndex++)
			{
				theAnimationFrameLines.Clear();
				CalcAnimation(aSequenceDesc, blendIndex, frameIndex);
				line = ((!StudioDefaults.DecompileStricterFormatIsChecked) ? "  time " : "time ");
				line += Conversions.ToString(frameIndex);
				theOutputFileStreamWriter.WriteLine(line);
				int num2 = theAnimationFrameLines.Count - 1;
				for (int i = 0; i <= num2; i++)
				{
					int boneIndex = theAnimationFrameLines.Keys[i];
					AnimationFrameLine aFrameLine = theAnimationFrameLines.Values[i];
					position.x = aFrameLine.position.x;
					position.y = aFrameLine.position.y;
					position.z = aFrameLine.position.z;
					if (theMdlFileData.theBones[boneIndex].parentBoneIndex == -1)
					{
						if (aSequenceDesc.frameCount > 1)
						{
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
						}
						double tempValue = position.x;
						position.x = position.y;
						position.y = 0.0 - tempValue;
					}
					rotation.x = aFrameLine.rotation.x;
					rotation.y = aFrameLine.rotation.y;
					if (theMdlFileData.theBones[boneIndex].parentBoneIndex == -1)
					{
						rotation.z = aFrameLine.rotation.z + MathModule.DegreesToRadians(-90.0);
					}
					else
					{
						rotation.z = aFrameLine.rotation.z;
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

	public void WriteTrianglesSection(SourceMdlModel10 aBodyModel)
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
						SourceMdlMesh10 aMesh = aBodyModel.theMeshes[meshIndex];
						int materialIndex = aMesh.skinref;
						SourceMdlTexture10 aTexture = theMdlFileData.theTextures[materialIndex];
						string materialName = aTexture.theFileName;
						if (aMesh.theStripsAndFans == null)
						{
							continue;
						}
						int num2 = aMesh.theStripsAndFans.Count - 1;
						for (int stripsAndFansIndex = 0; stripsAndFansIndex <= num2; stripsAndFansIndex++)
						{
							SourceMeshTriangleStripOrFan10 aStripOrFan = aMesh.theStripsAndFans[stripsAndFansIndex];
							if (aStripOrFan.theFacesAreStoredAsTriangleStrips)
							{
								int num3 = aStripOrFan.theVertexInfos.Count - 3;
								for (int vertexInfoIndex = 0; vertexInfoIndex <= num3; vertexInfoIndex++)
								{
									materialLine = materialName;
									if (unchecked(vertexInfoIndex % 2) == 0)
									{
										vertex1Line = GetVertexLine(aBodyModel, aStripOrFan.theVertexInfos[vertexInfoIndex], aTexture);
										vertex2Line = GetVertexLine(aBodyModel, aStripOrFan.theVertexInfos[vertexInfoIndex + 2], aTexture);
										vertex3Line = GetVertexLine(aBodyModel, aStripOrFan.theVertexInfos[vertexInfoIndex + 1], aTexture);
									}
									else
									{
										vertex1Line = GetVertexLine(aBodyModel, aStripOrFan.theVertexInfos[vertexInfoIndex], aTexture);
										vertex2Line = GetVertexLine(aBodyModel, aStripOrFan.theVertexInfos[vertexInfoIndex + 1], aTexture);
										vertex3Line = GetVertexLine(aBodyModel, aStripOrFan.theVertexInfos[vertexInfoIndex + 2], aTexture);
									}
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
								continue;
							}
							int num4 = aStripOrFan.theVertexInfos.Count - 2;
							for (int groupIndex = 1; groupIndex <= num4; groupIndex++)
							{
								materialLine = materialName;
								vertex1Line = GetVertexLine(aBodyModel, aStripOrFan.theVertexInfos[0], aTexture);
								vertex2Line = GetVertexLine(aBodyModel, aStripOrFan.theVertexInfos[groupIndex + 1], aTexture);
								vertex3Line = GetVertexLine(aBodyModel, aStripOrFan.theVertexInfos[groupIndex], aTexture);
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
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private string GetVertexLine(SourceMdlModel10 aBodyModel, SourceMdlVertexInfo10 aVertexInfo, SourceMdlTexture10 aTexture)
	{
		SourceVector vecin = new SourceVector();
		string line = "";
		try
		{
			int boneIndex = aBodyModel.theVertexBoneInfos[aVertexInfo.vertexIndex];
			SourceBoneTransform10 boneTransform = theMdlFileData.theBoneTransforms[boneIndex];
			MathModule.VectorCopy(aBodyModel.theVertexes[aVertexInfo.vertexIndex], ref vecin);
			SourceVector position = MathModule.VectorTransform(vecin, boneTransform.matrixColumn0, boneTransform.matrixColumn1, boneTransform.matrixColumn2, boneTransform.matrixColumn3);
			MathModule.VectorCopy(aBodyModel.theNormals[aVertexInfo.normalIndex], ref vecin);
			SourceVector normal = MathModule.VectorRotate(vecin, boneTransform.matrixColumn0, boneTransform.matrixColumn1, boneTransform.matrixColumn2, boneTransform.matrixColumn3);
			MathModule.VectorNormalize(ref normal);
			double texCoordX;
			double texCoordY;
			if ((ulong)aTexture.width == 1 || (ulong)aTexture.height == 1)
			{
				if (Operators.CompareString(Conversions.ToString(aTexture.theFileName[0]), "#", TextCompare: false) == 0)
				{
					uint width = Conversions.ToUInteger(aTexture.theFileName.Substring(1, 3));
					uint height = Conversions.ToUInteger(aTexture.theFileName.Substring(4, 3));
					texCoordX = (double)aVertexInfo.s / (double)width;
					texCoordY = (double)aVertexInfo.t / (double)height;
				}
				else
				{
					texCoordX = aVertexInfo.s;
					texCoordY = aVertexInfo.t;
				}
			}
			else if (StudioDefaults.DecompileUseNonValveUvConversionIsChecked)
			{
				texCoordX = (double)aVertexInfo.s / (double)aTexture.width;
				texCoordY = (double)aVertexInfo.t / (double)aTexture.height;
			}
			else
			{
				checked
				{
					texCoordX = (double)aVertexInfo.s / (double)(unchecked((long)aTexture.width) - 1L);
					texCoordY = (double)aVertexInfo.t / (double)(unchecked((long)aTexture.height) - 1L);
				}
			}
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
			line += (1.0 - texCoordY).ToString("0.000000", StudioDefaults.InternalNumberFormat);
		}
		catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
		{
			line = "// " + line;
		}
		return line;
	}

	private void CalcAnimation(SourceMdlSequenceDesc10 aSequenceDesc, int blendIndex, int frameIndex)
	{
		double s = 0.0;
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				SourceMdlBone10 aBone = theMdlFileData.theBones[boneIndex];
				SourceMdlAnimation10 anAnimation = aSequenceDesc.theAnimations[blendIndex * theMdlFileData.theBones.Count + boneIndex];
				if (anAnimation != null)
				{
					AnimationFrameLine aFrameLine;
					if (theAnimationFrameLines.ContainsKey(boneIndex))
					{
						aFrameLine = theAnimationFrameLines[boneIndex];
					}
					else
					{
						aFrameLine = new AnimationFrameLine();
						theAnimationFrameLines.Add(boneIndex, aFrameLine);
					}
					aFrameLine.rotationQuat = new SourceQuaternion();
					SourceVector rot = CalcBoneRotation(frameIndex, s, aBone, anAnimation, ref aFrameLine.rotationQuat);
					aFrameLine.rotation = new SourceVector();
					aFrameLine.rotation.x = rot.x;
					aFrameLine.rotation.y = rot.y;
					aFrameLine.rotation.z = rot.z;
					aFrameLine.rotation.debug_text = rot.debug_text;
					SourceVector pos = CalcBonePosition(frameIndex, s, aBone, anAnimation);
					aFrameLine.position = new SourceVector();
					aFrameLine.position.x = pos.x;
					aFrameLine.position.y = pos.y;
					aFrameLine.position.z = pos.z;
					aFrameLine.position.debug_text = pos.debug_text;
				}
			}
		}
	}

	private SourceVector CalcBoneRotation(int frameIndex, double s, SourceMdlBone10 aBone, SourceMdlAnimation10 anAnimation, ref SourceQuaternion rotationQuat)
	{
		SourceQuaternion rot = new SourceQuaternion();
		SourceVector angleVector = new SourceVector();
		if (anAnimation.animationValueOffsets[3] <= 0)
		{
			angleVector.x = aBone.rotation.x;
		}
		else
		{
			angleVector.x = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[3], aBone.rotationScale.x, aBone.rotation.x);
		}
		if (anAnimation.animationValueOffsets[4] <= 0)
		{
			angleVector.y = aBone.rotation.y;
		}
		else
		{
			angleVector.y = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[4], aBone.rotationScale.y, aBone.rotation.y);
		}
		if (anAnimation.animationValueOffsets[5] <= 0)
		{
			angleVector.z = aBone.rotation.z;
		}
		else
		{
			angleVector.z = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[5], aBone.rotationScale.z, aBone.rotation.z);
		}
		angleVector.debug_text = "anim";
		rotationQuat = MathModule.EulerAnglesToQuaternion(angleVector);
		return angleVector;
	}

	private SourceVector CalcBonePosition(int frameIndex, double s, SourceMdlBone10 aBone, SourceMdlAnimation10 anAnimation)
	{
		SourceVector pos = new SourceVector();
		if (anAnimation.animationValueOffsets[0] <= 0)
		{
			pos.x = aBone.position.x;
		}
		else
		{
			pos.x = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[0], aBone.positionScale.x, aBone.position.x);
		}
		if (anAnimation.animationValueOffsets[1] <= 0)
		{
			pos.y = aBone.position.y;
		}
		else
		{
			pos.y = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[1], aBone.positionScale.y, aBone.position.y);
		}
		if (anAnimation.animationValueOffsets[2] <= 0)
		{
			pos.z = aBone.position.z;
		}
		else
		{
			pos.z = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[2], aBone.positionScale.z, aBone.position.z);
		}
		pos.debug_text = "anim";
		return pos;
	}

	public double ExtractAnimValue(int frameIndex, List<SourceMdlAnimationValue10> animValues, double scale, double adjustment)
	{
		checked
		{
			double v1 = default;
			{
				int k = frameIndex;
				int animValueIndex = 0;
				while (animValues[animValueIndex].total <= k)
				{
					k -= animValues[animValueIndex].total;
					animValueIndex += animValues[animValueIndex].valid + 1;
					if (animValueIndex >= animValues.Count || animValues[animValueIndex].total == 0)
					{
						v1 = 0.0;
						return v1;
					}
				}
				v1 = ((animValues[animValueIndex].valid <= k) ? ((double)animValues[animValueIndex + animValues[animValueIndex].valid].value * scale + adjustment) : ((double)animValues[animValueIndex + k + 1].value * scale + adjustment));
			}
			return v1;
		}
	}
}
