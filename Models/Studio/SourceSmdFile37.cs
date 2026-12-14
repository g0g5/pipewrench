#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceSmdFile37
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData37 theMdlFileData;

	private SourcePhyFileData thePhyFileData;

	private SortedList<int, AnimationFrameLine> theAnimationFrameLines;

	public SourceSmdFile37(StreamWriter outputFileStream, SourceMdlFileData37 mdlFileData)
	{
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
	}

	public SourceSmdFile37(StreamWriter outputFileStream, SourceMdlFileData37 mdlFileData, SourcePhyFileData phyFileData)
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

	public void WriteNodesSection(int lodIndex)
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

	public void WriteSkeletonSection(int lodIndex)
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

	public void WriteTrianglesSection(int lodIndex, SourceVtxModel06 aVtxModel, SourceMdlModel37 aModel, int bodyPartVertexIndexStart)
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
				SourceVtxModelLod06 aVtxLod = aVtxModel.theVtxModelLods[lodIndex];
				if (aVtxLod.theVtxMeshes != null)
				{
					int num = aVtxLod.theVtxMeshes.Count - 1;
					for (int meshIndex = 0; meshIndex <= num; meshIndex++)
					{
						SourceVtxMesh06 aVtxMesh = aVtxLod.theVtxMeshes[meshIndex];
						int materialIndex = aModel.theMeshes[meshIndex].materialIndex;
						string materialName = theMdlFileData.theTextures[materialIndex].theFileName;
						int meshVertexIndexStart = aModel.theMeshes[meshIndex].vertexIndexStart;
						if (aVtxMesh.theVtxStripGroups == null)
						{
							continue;
						}
						int num2 = aVtxMesh.theVtxStripGroups.Count - 1;
						for (int groupIndex = 0; groupIndex <= num2; groupIndex++)
						{
							SourceVtxStripGroup06 aStripGroup = aVtxMesh.theVtxStripGroups[groupIndex];
							if (aStripGroup.theVtxStrips == null || aStripGroup.theVtxIndexes == null || aStripGroup.theVtxVertexes == null)
							{
								continue;
							}
							int num3 = aStripGroup.theVtxIndexes.Count - 3;
							for (int vtxIndexIndex = 0; vtxIndexIndex <= num3; vtxIndexIndex += 3)
							{
								materialLine = materialName;
								vertex1Line = WriteVertexLine(aStripGroup, vtxIndexIndex, lodIndex, meshVertexIndexStart, bodyPartVertexIndexStart, aModel);
								vertex2Line = WriteVertexLine(aStripGroup, vtxIndexIndex + 2, lodIndex, meshVertexIndexStart, bodyPartVertexIndexStart, aModel);
								vertex3Line = WriteVertexLine(aStripGroup, vtxIndexIndex + 1, lodIndex, meshVertexIndexStart, bodyPartVertexIndexStart, aModel);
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
							SourceMdlBone37 aBone = theMdlFileData.theBones[boneIndex];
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
									line += boneIndex.ToString(StudioDefaults.InternalNumberFormat);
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

	public void CalculateFirstAnimDescFrameLinesForSubtract()
	{
		SourceMdlSequenceDesc aSequenceDesc = null;
		SourceMdlAnimationDesc37 anAnimationDesc = theMdlFileData.theFirstAnimationDesc;
		theAnimationFrameLines = new SortedList<int, AnimationFrameLine>();
		int frameIndex = 0;
		theAnimationFrameLines.Clear();
		if ((anAnimationDesc.flags & 0x20) == 0)
		{
			CalcAnimation(aSequenceDesc, anAnimationDesc, frameIndex);
		}
		checked
		{
			int num = theAnimationFrameLines.Count - 1;
			for (int i = 0; i <= num; i++)
			{
				int boneIndex = theAnimationFrameLines.Keys[i];
				AnimationFrameLine aFrameLine = theAnimationFrameLines.Values[i];
				AnimationFrameLine aFirstAnimationDescFrameLine = new AnimationFrameLine();
				aFirstAnimationDescFrameLine.rotation = new SourceVector();
				aFirstAnimationDescFrameLine.position = new SourceVector();
				aFirstAnimationDescFrameLine.rotation.x = aFrameLine.rotation.x;
				aFirstAnimationDescFrameLine.rotation.y = aFrameLine.rotation.y;
				if (theMdlFileData.theBones[boneIndex].parentBoneIndex == -1 && (aFrameLine.rotation.debug_text.StartsWith("raw") || Operators.CompareString(aFrameLine.rotation.debug_text, "anim+bone", TextCompare: false) == 0))
				{
					double z = aFrameLine.rotation.z;
					z += MathModule.DegreesToRadians(-90.0);
					aFirstAnimationDescFrameLine.rotation.z = z;
				}
				else
				{
					aFirstAnimationDescFrameLine.rotation.z = aFrameLine.rotation.z;
				}
				if (theMdlFileData.theBones[boneIndex].parentBoneIndex == -1 && (aFrameLine.position.debug_text.StartsWith("raw") || Operators.CompareString(aFrameLine.rotation.debug_text, "anim+bone", TextCompare: false) == 0))
				{
					aFirstAnimationDescFrameLine.position.x = aFrameLine.position.y;
					aFirstAnimationDescFrameLine.position.y = 0.0 - aFrameLine.position.x;
					aFirstAnimationDescFrameLine.position.z = aFrameLine.position.z;
				}
				else
				{
					aFirstAnimationDescFrameLine.position.x = aFrameLine.position.x;
					aFirstAnimationDescFrameLine.position.y = aFrameLine.position.y;
					aFirstAnimationDescFrameLine.position.z = aFrameLine.position.z;
				}
				theMdlFileData.theFirstAnimationDescFrameLines.Add(boneIndex, aFirstAnimationDescFrameLine);
			}
		}
	}

	public void WriteSkeletonSectionForAnimation(SourceMdlSequenceDescBase aSequenceDescBase, SourceMdlAnimationDescBase anAnimationDescBase)
	{
		string line = "";
		SourceVector position = new SourceVector();
		SourceVector previousFrameRootBoneRotation = new SourceVector();
		SourceVector rotation = new SourceVector();
		SourceMdlSequenceDesc aSequenceDesc = (SourceMdlSequenceDesc)aSequenceDescBase;
		SourceMdlAnimationDesc37 anAnimationDesc = (SourceMdlAnimationDesc37)anAnimationDescBase;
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
				AnimationFrameLine endFrameLine = theAnimationFrameLines.Values[theAnimationFrameLines.Count - 1];
				int num2 = theAnimationFrameLines.Count - 1;
				for (int i = 0; i <= num2; i++)
				{
					int boneIndex = theAnimationFrameLines.Keys[i];
					AnimationFrameLine aFrameLine = theAnimationFrameLines.Values[i];
					SourceVector adjustedPosition = new SourceVector();
					SourceVector adjustedRotation = new SourceVector();
					AdjustPositionAndRotationByPiecewiseMovement(frameIndex, boneIndex, anAnimationDesc.theMovements, aFrameLine.position, aFrameLine.rotation, ref adjustedPosition, ref adjustedRotation);
					AdjustPositionAndRotation(boneIndex, adjustedPosition, adjustedRotation, ref position, ref rotation);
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
					if (StudioDefaults.DecompileDebugInfoFilesIsChecked)
					{
						line += "   # ";
						line += "pos: ";
						line += aFrameLine.position.debug_text;
						line += "   ";
						line += "rot: ";
						line += aFrameLine.rotation.debug_text;
					}
					theOutputFileStreamWriter.WriteLine(line);
				}
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void AdjustPositionAndRotationByPiecewiseMovement(int frameIndex, int boneIndex, List<SourceMdlMovement> movements, SourceVector iPosition, SourceVector iRotation, ref SourceVector oPosition, ref SourceVector oRotation)
	{
		SourceMdlBone37 aBone = theMdlFileData.theBones[boneIndex];
		oPosition.x = iPosition.x;
		oPosition.y = iPosition.y;
		oPosition.z = iPosition.z;
		oPosition.debug_text = iPosition.debug_text;
		oRotation.x = iRotation.x;
		oRotation.y = iRotation.y;
		oRotation.z = iRotation.z;
		oRotation.debug_text = iRotation.debug_text;
		if (aBone.parentBoneIndex != -1 || movements == null || frameIndex <= 0)
		{
			return;
		}
		int previousFrameIndex = 0;
		SourceVector vecPos = new SourceVector();
		SourceVector vecAngle = new SourceVector();
		foreach (SourceMdlMovement aMovement in movements)
		{
			if (frameIndex <= aMovement.endframeIndex)
			{
				double f = checked((double)(frameIndex - previousFrameIndex) / (double)(aMovement.endframeIndex - previousFrameIndex));
				double d = aMovement.v0 * f + 0.5 * (aMovement.v1 - aMovement.v0) * f * f;
				vecPos.x += d * aMovement.vector.x;
				vecPos.y += d * aMovement.vector.y;
				vecPos.z += d * aMovement.vector.z;
				vecAngle.y = vecAngle.y * (1.0 - f) + MathModule.DegreesToRadians(aMovement.angle) * f;
				break;
			}
			previousFrameIndex = aMovement.endframeIndex;
			vecPos.x = aMovement.position.x;
			vecPos.y = aMovement.position.y;
			vecPos.z = aMovement.position.z;
			vecAngle.y = MathModule.DegreesToRadians(aMovement.angle);
		}
		oPosition.x = iPosition.x + vecPos.x;
		oPosition.y = iPosition.y + vecPos.y;
		oPosition.z = iPosition.z + vecPos.z;
		oRotation.z = iRotation.z + vecAngle.y;
	}

	private void AdjustPositionAndRotation(int boneIndex, SourceVector iPosition, SourceVector iRotation, ref SourceVector oPosition, ref SourceVector oRotation)
	{
		SourceMdlBone37 aBone = theMdlFileData.theBones[boneIndex];
		if (aBone.parentBoneIndex == -1)
		{
			oPosition.x = iPosition.y;
			oPosition.y = 0.0 - iPosition.x;
			oPosition.z = iPosition.z;
		}
		else
		{
			oPosition.x = iPosition.x;
			oPosition.y = iPosition.y;
			oPosition.z = iPosition.z;
		}
		if (aBone.parentBoneIndex == -1)
		{
			oRotation.x = iRotation.x;
			oRotation.y = iRotation.y;
			oRotation.z = iRotation.z + MathModule.DegreesToRadians(-90.0);
		}
		else
		{
			oRotation.x = iRotation.x;
			oRotation.y = iRotation.y;
			oRotation.z = iRotation.z;
		}
	}

	private string WriteVertexLine(SourceVtxStripGroup06 aStripGroup, int aVtxIndexIndex, int lodIndex, int meshVertexIndexStart, int bodyPartVertexIndexStart, SourceMdlModel37 aBodyModel)
	{
		string line = "";
		checked
		{
			try
			{
				ushort aVtxVertexIndex = aStripGroup.theVtxIndexes[aVtxIndexIndex];
				SourceVtxVertex06 aVtxVertex = aStripGroup.theVtxVertexes[aVtxVertexIndex];
				int vertexIndex = aVtxVertex.originalMeshVertexIndex + meshVertexIndexStart;
				SourceMdlVertex37 aVertex = aBodyModel.theVertexes[vertexIndex];
				line = "  ";
				line += aVertex.boneWeight.bone[0].ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				if ((theMdlFileData.flags & 0x10) > 0)
				{
					line += aVertex.position.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += (0.0 - aVertex.position.x).ToString("0.000000", StudioDefaults.InternalNumberFormat);
				}
				else
				{
					line += aVertex.position.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.position.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				}
				line += " ";
				line += aVertex.position.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				if ((theMdlFileData.flags & 0x10) > 0)
				{
					line += aVertex.normal.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += (0.0 - aVertex.normal.x).ToString("0.000000", StudioDefaults.InternalNumberFormat);
				}
				else
				{
					line += aVertex.normal.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.normal.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				}
				line += " ";
				line += aVertex.normal.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += aVertex.texCoordX.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += (1.0 - aVertex.texCoordY).ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += aVertex.boneWeight.boneCount.ToString(StudioDefaults.InternalNumberFormat);
				int num = aVertex.boneWeight.boneCount - 1;
				for (int boneWeightBoneIndex = 0; boneWeightBoneIndex <= num; boneWeightBoneIndex++)
				{
					line += " ";
					line += aVertex.boneWeight.bone[boneWeightBoneIndex].ToString(StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.boneWeight.weight[boneWeightBoneIndex].ToString("0.000000", StudioDefaults.InternalNumberFormat);
				}
			}
			catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
			{
				line = "// " + line;
			}
			return line;
		}
	}

	private SourceVector TransformPhyVertex(SourceMdlBone37 aBone, SourceVector vertex, SourcePhyPhysCollisionModel aSourcePhysCollisionModel)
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

	private void CalcAnimation(SourceMdlSequenceDesc aSequenceDesc, SourceMdlAnimationDesc37 anAnimationDesc, int frameIndex)
	{
		double s = 0.0;
		checked
		{
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				SourceMdlBone37 aBone = theMdlFileData.theBones[boneIndex];
				SourceMdlAnimation37 anAnimation = anAnimationDesc.theAnimations[boneIndex];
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

	private SourceVector CalcBoneRotation(int frameIndex, double s, SourceMdlBone37 aBone, SourceMdlAnimation37 anAnimation, ref SourceQuaternion rotationQuat)
	{
		SourceVector angleVector = new SourceVector();
		if ((anAnimation.flags & 2) > 0)
		{
			if (anAnimation.animationValueOffsets[3] <= 0)
			{
				angleVector.x = aBone.rotation.x;
			}
			else
			{
				angleVector.x = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[3], aBone.rotationScale.x);
				angleVector.x = aBone.rotation.x + angleVector.x * aBone.rotationScale.x;
			}
			if (anAnimation.animationValueOffsets[4] <= 0)
			{
				angleVector.y = aBone.rotation.y;
			}
			else
			{
				angleVector.y = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[4], aBone.rotationScale.y);
				angleVector.y = aBone.rotation.y + angleVector.y * aBone.rotationScale.y;
			}
			if (anAnimation.animationValueOffsets[5] <= 0)
			{
				angleVector.z = aBone.rotation.z;
			}
			else
			{
				angleVector.z = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[5], aBone.rotationScale.z);
				angleVector.z = aBone.rotation.z + angleVector.z * aBone.rotationScale.z;
			}
			rotationQuat = MathModule.EulerAnglesToQuaternion(angleVector);
			angleVector.debug_text = "anim";
		}
		else
		{
			rotationQuat.x = anAnimation.rotationQuat.x;
			rotationQuat.y = anAnimation.rotationQuat.y;
			rotationQuat.z = anAnimation.rotationQuat.z;
			rotationQuat.w = anAnimation.rotationQuat.w;
			angleVector = MathModule.ToEulerAngles(rotationQuat);
			angleVector.debug_text = "rot";
		}
		return angleVector;
	}

	private SourceVector CalcBonePosition(int frameIndex, double s, SourceMdlBone37 aBone, SourceMdlAnimation37 anAnimation)
	{
		SourceVector pos = new SourceVector();
		if ((anAnimation.flags & 1) > 0)
		{
			if (anAnimation.animationValueOffsets[0] <= 0)
			{
				pos.x = aBone.position.x;
			}
			else
			{
				pos.x = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[0], aBone.positionScale.x);
				pos.x = aBone.position.x + pos.x * aBone.positionScale.x;
			}
			if (anAnimation.animationValueOffsets[1] <= 0)
			{
				pos.y = aBone.position.y;
			}
			else
			{
				pos.y = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[1], aBone.positionScale.y);
				pos.y = aBone.position.y + pos.y * aBone.positionScale.y;
			}
			if (anAnimation.animationValueOffsets[2] <= 0)
			{
				pos.z = aBone.position.z;
			}
			else
			{
				pos.z = ExtractAnimValue(frameIndex, anAnimation.theAnimationValues[2], aBone.positionScale.z);
				pos.z = aBone.position.z + pos.z * aBone.positionScale.z;
			}
			pos.debug_text = "anim";
		}
		else
		{
			pos.x = anAnimation.position.x;
			pos.y = anAnimation.position.y;
			pos.z = anAnimation.position.z;
			pos.debug_text = "pos";
		}
		return pos;
	}

	public double ExtractAnimValue(int frameIndex, List<SourceMdlAnimationValue10> animValues, double scale)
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
				v1 = ((animValues[animValueIndex].valid <= k) ? ((double)animValues[animValueIndex + animValues[animValueIndex].valid].value) : ((double)animValues[animValueIndex + k + 1].value));
			}
			return v1;
		}
	}
}
