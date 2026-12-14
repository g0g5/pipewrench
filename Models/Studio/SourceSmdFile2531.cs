#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceSmdFile2531
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData2531 theMdlFileData;

	private SourcePhyFileData thePhyFileData;

	private SortedList<int, AnimationFrameLine> theAnimationFrameLines;

	public SourceSmdFile2531(StreamWriter outputFileStream, SourceMdlFileData2531 mdlFileData)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
	}

	public SourceSmdFile2531(StreamWriter outputFileStream, SourceMdlFileData2531 mdlFileData, SourcePhyFileData phyFileData)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
		thePhyFileData = phyFileData;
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
		line = "skeleton";
		theOutputFileStreamWriter.WriteLine(line);
		line = ((!StudioDefaults.DecompileStricterFormatIsChecked) ? "  time 0" : "time 0");
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				SourceVector rotation = MathModule.ToEulerAngles(theMdlFileData.theBones[boneIndex].rotation);
				line = "    ";
				line += boneIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				line += theMdlFileData.theBones[boneIndex].position.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += theMdlFileData.theBones[boneIndex].position.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += theMdlFileData.theBones[boneIndex].position.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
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

	public void WriteSkeletonSectionForAnimation(SourceMdlSequenceDescBase aSequenceDescBase, SourceMdlAnimationDescBase anAnimationDescBase)
	{
		string line = "";
		SourceVector position = new SourceVector();
		SourceVector rotation = new SourceVector();
		SourceMdlSequenceDesc2531 aSequenceDesc = (SourceMdlSequenceDesc2531)aSequenceDescBase;
		SourceMdlAnimationDesc2531 anAnimationDesc = (SourceMdlAnimationDesc2531)anAnimationDescBase;
		line = "skeleton";
		theOutputFileStreamWriter.WriteLine(line);
		theAnimationFrameLines = new SortedList<int, AnimationFrameLine>();
		checked
		{
			int num = anAnimationDesc.frameCount - 1;
			for (int frameIndex = 0; frameIndex <= num; frameIndex++)
			{
				theAnimationFrameLines.Clear();
				CalcAnimation(aSequenceDesc, anAnimationDesc, frameIndex);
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
					rotation.x = aFrameLine.rotation.x;
					rotation.y = aFrameLine.rotation.y;
					rotation.z = aFrameLine.rotation.z;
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

	public void WriteTrianglesSection(int lodIndex, SourceVtxModel107 aVtxModel, SourceMdlModel2531 aBodyModel, int bodyPartVertexIndexStart)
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
				SourceVtxModelLod107 aVtxLod = aVtxModel.theVtxModelLods[lodIndex];
				if (aVtxLod.theVtxMeshes != null)
				{
					int num = aVtxLod.theVtxMeshes.Count - 1;
					for (int meshIndex = 0; meshIndex <= num; meshIndex++)
					{
						SourceVtxMesh107 aVtxMesh = aVtxLod.theVtxMeshes[meshIndex];
						int materialIndex = aBodyModel.theMeshes[meshIndex].materialIndex;
						string materialName = theMdlFileData.theTextures[materialIndex].theFileName;
						int meshVertexIndexStart = aBodyModel.theMeshes[meshIndex].vertexIndexStart;
						if (aVtxMesh.theVtxStripGroups == null)
						{
							continue;
						}
						int num2 = aVtxMesh.theVtxStripGroups.Count - 1;
						for (int groupIndex = 0; groupIndex <= num2; groupIndex++)
						{
							SourceVtxStripGroup107 aStripGroup = aVtxMesh.theVtxStripGroups[groupIndex];
							if (aStripGroup.theVtxStrips == null || aStripGroup.theVtxIndexes == null || (aStripGroup.theVtxVertexesForStaticProp == null && aStripGroup.theVtxVertexes == null))
							{
								continue;
							}
							int num3 = aStripGroup.theVtxStrips.Count - 1;
							for (int vtxStripIndex = 0; vtxStripIndex <= num3; vtxStripIndex++)
							{
								SourceVtxStrip107 aStrip = aStripGroup.theVtxStrips[vtxStripIndex];
								int num4 = aStrip.indexCount - 3;
								for (int vtxIndexIndex = 0; vtxIndexIndex <= num4; vtxIndexIndex += 3)
								{
									materialLine = materialName;
									vertex1Line = GetVertexLine(aBodyModel, aStripGroup, vtxIndexIndex + aStrip.indexMeshIndex, lodIndex, meshVertexIndexStart, bodyPartVertexIndexStart);
									vertex2Line = GetVertexLine(aBodyModel, aStripGroup, vtxIndexIndex + aStrip.indexMeshIndex + 2, lodIndex, meshVertexIndexStart, bodyPartVertexIndexStart);
									vertex3Line = GetVertexLine(aBodyModel, aStripGroup, vtxIndexIndex + aStrip.indexMeshIndex + 1, lodIndex, meshVertexIndexStart, bodyPartVertexIndexStart);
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
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteTrianglesSectionForPhysics()
	{
		string line = "";
		line = "triangles";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			{
				if (thePhyFileData.theSourcePhyCollisionDatas != null)
				{
					int num = thePhyFileData.theSourcePhyCollisionDatas.Count - 1;
					for (int collisionDataIndex = 0; collisionDataIndex <= num; collisionDataIndex++)
					{
						SourcePhyCollisionData collisionData = thePhyFileData.theSourcePhyCollisionDatas[collisionDataIndex];
						SourcePhyPhysCollisionModel aSourcePhysCollisionModel = ((collisionDataIndex >= thePhyFileData.theSourcePhyPhysCollisionModels.Count) ? null : thePhyFileData.theSourcePhyPhysCollisionModels[collisionDataIndex]);
						int num2 = collisionData.theConvexMeshes.Count - 1;
						for (int faceSectionIndex = 0; faceSectionIndex <= num2; faceSectionIndex++)
						{
							SourcePhyConvexMesh faceSection = collisionData.theConvexMeshes[faceSectionIndex];
							if (faceSection.theBoneIndex >= theMdlFileData.theBones.Count)
							{
								continue;
							}
							int boneIndex = ((aSourcePhysCollisionModel == null || !theMdlFileData.theBoneNameToBoneIndexMap.ContainsKey(aSourcePhysCollisionModel.theName)) ? faceSection.theBoneIndex : theMdlFileData.theBoneNameToBoneIndexMap[aSourcePhysCollisionModel.theName]);
							SourceMdlBone2531 aBone = theMdlFileData.theBones[boneIndex];
							int num3 = faceSection.theFaces.Count - 1;
							for (int triangleIndex = 0; triangleIndex <= num3; triangleIndex++)
							{
								SourcePhyFace aTriangle = faceSection.theFaces[triangleIndex];
								line = "  phy";
								theOutputFileStreamWriter.WriteLine(line);
								int num4 = aTriangle.vertexIndex.Length - 1;
								for (int vertexIndex = 0; vertexIndex <= num4; vertexIndex++)
								{
									SourcePhyVertex phyVertex = faceSection.theVertices[aTriangle.vertexIndex[vertexIndex]];
									SourceVector aVectorTransformed = TransformPhyVertex(aBone, phyVertex.vertex, aSourcePhysCollisionModel);
									line = "    ";
									line += faceSection.theBoneIndex.ToString(StudioDefaults.InternalNumberFormat);
									line += " ";
									line += aVectorTransformed.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
									line += " ";
									line += aVectorTransformed.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
									line += " ";
									line += aVectorTransformed.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
									line += " ";
									line += phyVertex.Normal.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
									line += " ";
									line += phyVertex.Normal.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
									line += " ";
									line += phyVertex.Normal.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
									line += " 0 0";
									theOutputFileStreamWriter.WriteLine(line);
								}
							}
						}
					}
				}
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private string GetVertexLine(SourceMdlModel2531 aBodyModel, SourceVtxStripGroup107 aStripGroup, int aVtxIndexIndex, int lodIndex, int meshVertexIndexStart, int bodyPartVertexIndexStart)
	{
		List<int> boneIndexes = new List<int>(4);
		SourceVector position = new SourceVector();
		SourceVector normal = new SourceVector();
		List<double> weights = new List<double>(4);
		string line = "";
		checked
		{
			try
			{
				ushort aVtxVertexIndex = aStripGroup.theVtxIndexes[aVtxIndexIndex];
				ushort originalMeshVertexIndex = (((aStripGroup.flags & 0x10) <= 0) ? aStripGroup.theVtxVertexes[aVtxVertexIndex].originalMeshVertexIndex : aStripGroup.theVtxVertexesForStaticProp[aVtxVertexIndex]);
				int vertexIndex = originalMeshVertexIndex + meshVertexIndexStart;
				double texCoordU = default;
				double texCoordV = default;
				if (aBodyModel.vertexListType == 0)
				{
					int num = aBodyModel.theVertexesType0[vertexIndex].boneIndex.Length - 1;
					for (int i = 0; i <= num; i++)
					{
						weights.Add((double)unchecked((int)aBodyModel.theVertexesType0[vertexIndex].weight[i]) / 255.0);
						if (weights[i] > 0.0)
						{
							boneIndexes.Add(aBodyModel.theVertexesType0[vertexIndex].boneIndex[i]);
						}
					}
					position.x = aBodyModel.theVertexesType0[vertexIndex].position.x;
					position.y = aBodyModel.theVertexesType0[vertexIndex].position.y;
					position.z = aBodyModel.theVertexesType0[vertexIndex].position.z;
					normal.x = aBodyModel.theVertexesType0[vertexIndex].normal.x;
					normal.y = aBodyModel.theVertexesType0[vertexIndex].normal.y;
					normal.z = aBodyModel.theVertexesType0[vertexIndex].normal.z;
					texCoordU = aBodyModel.theVertexesType0[vertexIndex].texCoordU;
					texCoordV = aBodyModel.theVertexesType0[vertexIndex].texCoordV;
				}
				else if (aBodyModel.vertexListType == 1)
				{
					boneIndexes.Add(0);
					unchecked
					{
						position.x = (double)(int)aBodyModel.theVertexesType1[vertexIndex].positionX / 65535.0 * (theMdlFileData.hullMaxPosition.x - theMdlFileData.theBodyParts[0].theModels[0].unknown01[0]);
						position.y = (double)(int)aBodyModel.theVertexesType1[vertexIndex].positionY / 65535.0 * (theMdlFileData.hullMaxPosition.y - theMdlFileData.theBodyParts[0].theModels[0].unknown01[1]);
						position.z = (double)(int)aBodyModel.theVertexesType1[vertexIndex].positionZ / 65535.0 * (theMdlFileData.hullMaxPosition.z - theMdlFileData.theBodyParts[0].theModels[0].unknown01[2]);
						normal.x = (double)(int)aBodyModel.theVertexesType1[vertexIndex].normalX / 255.0;
						normal.y = (double)(int)aBodyModel.theVertexesType1[vertexIndex].normalY / 255.0;
						normal.z = (double)(int)aBodyModel.theVertexesType1[vertexIndex].normalZ / 255.0;
						texCoordU = (double)(int)aBodyModel.theVertexesType1[vertexIndex].texCoordU / 255.0;
						texCoordV = (double)(int)aBodyModel.theVertexesType1[vertexIndex].texCoordV / 255.0;
					}
				}
				else if (aBodyModel.vertexListType == 2)
				{
					boneIndexes.Add(0);
					position.x = (double)(aBodyModel.theVertexesType2[vertexIndex].positionX - 128) / 255.0 * (theMdlFileData.hullMaxPosition.x - theMdlFileData.theBodyParts[0].theModels[0].unknown01[0]);
					position.y = (double)(aBodyModel.theVertexesType2[vertexIndex].positionY - 128) / 255.0 * (theMdlFileData.hullMaxPosition.y - theMdlFileData.theBodyParts[0].theModels[0].unknown01[1]);
					unchecked
					{
						position.z = (double)(int)aBodyModel.theVertexesType2[vertexIndex].positionZ / 255.0 * (theMdlFileData.hullMaxPosition.z - theMdlFileData.theBodyParts[0].theModels[0].unknown01[2]);
						normal.x = (double)(int)aBodyModel.theVertexesType2[vertexIndex].normalX / 255.0;
						normal.y = (double)(int)aBodyModel.theVertexesType2[vertexIndex].normalY / 255.0;
						normal.z = (double)(int)aBodyModel.theVertexesType2[vertexIndex].normalZ / 255.0;
						texCoordU = (double)(int)aBodyModel.theVertexesType2[vertexIndex].texCoordU / 255.0;
						texCoordV = (double)(int)aBodyModel.theVertexesType2[vertexIndex].texCoordV / 255.0;
					}
				}
				if (texCoordU < 0.0 || texCoordU > 1.0)
				{
					texCoordU -= Math.Truncate(texCoordU);
				}
				if (texCoordV < 0.0 || texCoordV > 1.0)
				{
					texCoordV -= Math.Truncate(texCoordV);
				}
				line = "  ";
				line += boneIndexes[0].ToString(StudioDefaults.InternalNumberFormat);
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
				line += texCoordU.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += (1.0 - texCoordV).ToString("0.000000", StudioDefaults.InternalNumberFormat);
				if (aBodyModel.vertexListType == 0)
				{
					line += " ";
					line += boneIndexes.Count.ToString(StudioDefaults.InternalNumberFormat);
					int num2 = boneIndexes.Count - 1;
					for (int j = 0; j <= num2; j++)
					{
						line += " ";
						line += boneIndexes[j].ToString(StudioDefaults.InternalNumberFormat);
						line += " ";
						line += weights[j].ToString("0.000000", StudioDefaults.InternalNumberFormat);
					}
				}
			}
			catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
			{
				line = "// " + line;
			}
			return line;
		}
	}

	private void CalcAnimation(SourceMdlSequenceDesc2531 aSequenceDesc, SourceMdlAnimationDesc2531 anAnimationDesc, int frameIndex)
	{
		double s = 0.0;
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				SourceMdlBone2531 aBone = theMdlFileData.theBones[boneIndex];
				SourceMdlAnimation2531 anAnimation = anAnimationDesc.theAnimations[boneIndex];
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

	private SourceVector CalcBoneRotation(int frameIndex, double s, SourceMdlBone2531 aBone, SourceMdlAnimation2531 anAnimation, ref SourceQuaternion rotationQuat)
	{
		SourceQuaternion rot = new SourceQuaternion();
		SourceVector angleVector = new SourceVector();
		if ((aBone.flags & 1) > 0)
		{
			angleVector.x = 0.0;
			angleVector.y = 0.0;
			angleVector.z = 0.0;
			angleVector.debug_text = "anim";
		}
		else
		{
			if (anAnimation.theOffsets[3] <= 0 || (aBone.flags & 2) > 0)
			{
				rot.x = aBone.rotation.x;
			}
			else
			{
				rot.x = ExtractAnimValue(frameIndex, anAnimation.theRotationAnimationXValues, aBone.rotationScale.x, 0.0);
			}
			if (anAnimation.theOffsets[4] <= 0 || (aBone.flags & 2) > 0)
			{
				rot.y = aBone.rotation.y;
			}
			else
			{
				rot.y = ExtractAnimValue(frameIndex, anAnimation.theRotationAnimationYValues, aBone.rotationScale.y, 0.0);
			}
			if (anAnimation.theOffsets[5] <= 0 || (aBone.flags & 2) > 0)
			{
				rot.z = aBone.rotation.z;
			}
			else
			{
				rot.z = ExtractAnimValue(frameIndex, anAnimation.theRotationAnimationZValues, aBone.rotationScale.z, 0.0);
			}
			if (anAnimation.theOffsets[6] <= 0 || (aBone.flags & 2) > 0)
			{
				rot.w = aBone.rotation.w;
			}
			else
			{
				rot.w = ExtractAnimValue(frameIndex, anAnimation.theRotationAnimationWValues, aBone.rotationScale.w, 0.0);
			}
			angleVector = MathModule.ToEulerAngles2531(rot);
			angleVector.debug_text = "anim";
		}
		rotationQuat = rot;
		return angleVector;
	}

	private SourceVector CalcBonePosition(int frameIndex, double s, SourceMdlBone2531 aBone, SourceMdlAnimation2531 anAnimation)
	{
		SourceVector pos = new SourceVector();
		if (anAnimation.theOffsets[0] <= 0)
		{
			pos.x = aBone.position.x;
		}
		else
		{
			pos.x = ExtractAnimValue(frameIndex, anAnimation.thePositionAnimationXValues, aBone.positionScale.x, aBone.position.x);
		}
		if (anAnimation.theOffsets[1] <= 0)
		{
			pos.y = aBone.position.y;
		}
		else
		{
			pos.y = ExtractAnimValue(frameIndex, anAnimation.thePositionAnimationYValues, aBone.positionScale.y, aBone.position.y);
		}
		if (anAnimation.theOffsets[2] <= 0)
		{
			pos.z = aBone.position.z;
		}
		else
		{
			pos.z = ExtractAnimValue(frameIndex, anAnimation.thePositionAnimationZValues, aBone.positionScale.z, aBone.position.z);
		}
		pos.debug_text = "anim";
		return pos;
	}

	public double ExtractAnimValue(int frameIndex, List<SourceMdlAnimationValue2531> animValues, double scale, double adjustment)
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

	private SourceVector TransformPhyVertex(SourceMdlBone2531 aBone, SourceVector vertex, SourcePhyPhysCollisionModel aSourcePhysCollisionModel)
	{
		SourceVector aVectorTransformed = new SourceVector();
		SourceVector aVector = new SourceVector();
		aVector.x = 39.37007874015748 * vertex.x;
		aVector.y = 39.37007874015748 * vertex.z;
		aVector.z = 39.37007874015748 * (0.0 - vertex.y);
		if (aSourcePhysCollisionModel != null)
		{
			if (!theMdlFileData.theBoneNameToBoneIndexMap.ContainsKey(aSourcePhysCollisionModel.theName))
			{
				aVectorTransformed.x = 39.37007874015748 * vertex.z;
				aVectorTransformed.y = 39.37007874015748 * (0.0 - vertex.x);
				aVectorTransformed.z = 39.37007874015748 * (0.0 - vertex.y);
				return aVectorTransformed;
			}
			aBone = theMdlFileData.theBones[theMdlFileData.theBoneNameToBoneIndexMap[aSourcePhysCollisionModel.theName]];
		}
		return MathModule.VectorITransform(aVector, aBone.poseToBoneColumn0, aBone.poseToBoneColumn1, aBone.poseToBoneColumn2, aBone.poseToBoneColumn3);
	}
}
