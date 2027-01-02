#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceSmdFile49
{
	private StreamWriter theOutputFileStreamWriter;

	private SourceMdlFileData49 theMdlFileData;

	private SourcePhyFileData thePhyFileData;

	private SourceVvdFileData04 theVvdFileData;

	private SortedList<int, AnimationFrameLine> theAnimationFrameLines;

	private SourceVector worldToPoseColumn0;

	private SourceVector worldToPoseColumn1;

	private SourceVector worldToPoseColumn2;

	private SourceVector worldToPoseColumn3;

	private SourceVector poseToWorldColumn0;

	private SourceVector poseToWorldColumn1;

	private SourceVector poseToWorldColumn2;

	private SourceVector poseToWorldColumn3;

	private SourceVector previousFrameRotation;

	private SourceVector frame0Position;

	public SourceSmdFile49(StreamWriter outputFileStream, SourceMdlFileData49 mdlFileData)
	{
		worldToPoseColumn0 = new SourceVector();
		worldToPoseColumn1 = new SourceVector();
		worldToPoseColumn2 = new SourceVector();
		worldToPoseColumn3 = new SourceVector();
		poseToWorldColumn0 = new SourceVector();
		poseToWorldColumn1 = new SourceVector();
		poseToWorldColumn2 = new SourceVector();
		poseToWorldColumn3 = new SourceVector();
		previousFrameRotation = new SourceVector();
		frame0Position = new SourceVector();
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
	}

	public SourceSmdFile49(StreamWriter outputFileStream, SourceMdlFileData49 mdlFileData, SourceVvdFileData04 vvdFileData)
	{
		worldToPoseColumn0 = new SourceVector();
		worldToPoseColumn1 = new SourceVector();
		worldToPoseColumn2 = new SourceVector();
		worldToPoseColumn3 = new SourceVector();
		poseToWorldColumn0 = new SourceVector();
		poseToWorldColumn1 = new SourceVector();
		poseToWorldColumn2 = new SourceVector();
		poseToWorldColumn3 = new SourceVector();
		previousFrameRotation = new SourceVector();
		frame0Position = new SourceVector();
		theOutputFileStreamWriter = outputFileStream;
		theMdlFileData = mdlFileData;
		theVvdFileData = vvdFileData;
	}

	public SourceSmdFile49(StreamWriter outputFileStream, SourceMdlFileData49 mdlFileData, SourcePhyFileData phyFileData)
	{
		worldToPoseColumn0 = new SourceVector();
		worldToPoseColumn1 = new SourceVector();
		worldToPoseColumn2 = new SourceVector();
		worldToPoseColumn3 = new SourceVector();
		poseToWorldColumn0 = new SourceVector();
		poseToWorldColumn1 = new SourceVector();
		poseToWorldColumn2 = new SourceVector();
		poseToWorldColumn3 = new SourceVector();
		previousFrameRotation = new SourceVector();
		frame0Position = new SourceVector();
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
		int boneCount = ((theMdlFileData.theBones != null) ? theMdlFileData.theBones.Count : 0);
		checked
		{
			int num = boneCount - 1;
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
				SourceMdlBone aBone = theMdlFileData.theBones[boneIndex];
				line = "    ";
				line += boneIndex.ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				line += aBone.position.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += aBone.position.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += aBone.position.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += aBone.rotation.x.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += aBone.rotation.y.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				line += aBone.rotation.z.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				theOutputFileStreamWriter.WriteLine(line);
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	public void WriteTrianglesSection(SourceVtxModel07 aVtxModel, int lodIndex, SourceMdlModel aModel, int bodyPartVertexIndexStart, int extraUvChannelIndex)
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
				SourceVtxModelLod07 aVtxLod = aVtxModel.theVtxModelLods[lodIndex];
				if (aVtxLod.theVtxMeshes != null)
				{
					int num = aVtxLod.theVtxMeshes.Count - 1;
					for (int meshIndex = 0; meshIndex <= num; meshIndex++)
					{
						SourceVtxMesh07 aVtxMesh = aVtxLod.theVtxMeshes[meshIndex];
						int materialIndex = aModel.theMeshes[meshIndex].materialIndex;
						string materialPathFileName = theMdlFileData.theTextures[materialIndex].thePathFileName;
						string materialFileName = theMdlFileData.theModifiedTextureFileNames[materialIndex];
						int meshVertexIndexStart = aModel.theMeshes[meshIndex].vertexIndexStart;
						if (aVtxMesh.theVtxStripGroups == null)
						{
							continue;
						}
						if (StudioDefaults.DecompileDebugInfoFilesIsChecked && Operators.CompareString(materialPathFileName, materialFileName, TextCompare: false) != 0)
						{
							materialLine = "// In the MDL file as: " + materialPathFileName;
							theOutputFileStreamWriter.WriteLine(materialLine);
						}
						int num2 = aVtxMesh.theVtxStripGroups.Count - 1;
						for (int groupIndex = 0; groupIndex <= num2; groupIndex++)
						{
							SourceVtxStripGroup07 aStripGroup = aVtxMesh.theVtxStripGroups[groupIndex];
							if (aStripGroup.theVtxStrips == null || aStripGroup.theVtxIndexes == null || aStripGroup.theVtxVertexes == null)
							{
								continue;
							}
							int num3 = aStripGroup.theVtxIndexes.Count - 3;
							for (int vtxIndexIndex = 0; vtxIndexIndex <= num3; vtxIndexIndex += 3)
							{
								materialLine = materialFileName;
								vertex1Line = WriteVertexLine(aStripGroup, vtxIndexIndex, lodIndex, meshVertexIndexStart, bodyPartVertexIndexStart, extraUvChannelIndex);
								vertex2Line = WriteVertexLine(aStripGroup, vtxIndexIndex + 2, lodIndex, meshVertexIndexStart, bodyPartVertexIndexStart, extraUvChannelIndex);
								vertex3Line = WriteVertexLine(aStripGroup, vtxIndexIndex + 1, lodIndex, meshVertexIndexStart, bodyPartVertexIndexStart, extraUvChannelIndex);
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
					ProcessTransformsForPhysics();
					int num = thePhyFileData.theSourcePhyCollisionDatas.Count - 1;
					for (int collisionDataIndex = 0; collisionDataIndex <= num; collisionDataIndex++)
					{
						SourcePhyCollisionData collisionData = thePhyFileData.theSourcePhyCollisionDatas[collisionDataIndex];
						SourcePhyPhysCollisionModel aSourcePhysCollisionModel = ((collisionDataIndex >= thePhyFileData.theSourcePhyPhysCollisionModels.Count) ? null : thePhyFileData.theSourcePhyPhysCollisionModels[collisionDataIndex]);
						int num2 = collisionData.theConvexMeshes.Count - 1;
						for (int convexMeshIndex = 0; convexMeshIndex <= num2; convexMeshIndex++)
						{
							SourcePhyConvexMesh convexMesh = collisionData.theConvexMeshes[convexMeshIndex];
							if ((convexMesh.flags & 3) > 0)
							{
								continue;
							}
							int boneIndex;
							if (theMdlFileData.theBones.Count == 1)
							{
								boneIndex = 0;
							}
							else
							{
								boneIndex = convexMesh.theBoneIndex;
								if (boneIndex < 0)
								{
									boneIndex = ((aSourcePhysCollisionModel != null && theMdlFileData.theBoneNameToBoneIndexMap.ContainsKey(aSourcePhysCollisionModel.theName)) ? theMdlFileData.theBoneNameToBoneIndexMap[aSourcePhysCollisionModel.theName] : 0);
								}
							}
							SourceMdlBone aBone = theMdlFileData.theBones[boneIndex];
							int num3 = convexMesh.theFaces.Count - 1;
							for (int triangleIndex = 0; triangleIndex <= num3; triangleIndex++)
							{
								SourcePhyFace aTriangle = convexMesh.theFaces[triangleIndex];
								line = "  phy";
								theOutputFileStreamWriter.WriteLine(line);
								int num4 = aTriangle.vertexIndex.Length - 1;
								for (int vertexIndex = 0; vertexIndex <= num4; vertexIndex++)
								{
									SourcePhyVertex phyVertex = convexMesh.theVertices[aTriangle.vertexIndex[vertexIndex]];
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

	public void WriteSkeletonSectionForAnimation(SourceMdlSequenceDescBase aSequenceDescBase, SourceMdlAnimationDescBase anAnimationDescBase, bool onlyWriteCorrectiveAnimationRootBones = false)
	{
		string line = "";
		SourceVector position = new SourceVector();
		SourceVector rotation = new SourceVector();
		SourceVector tempRotation = new SourceVector();
		SourceVector beforeMovementFrameRotation = new SourceVector();
		SourceVector previousFrameRotation = new SourceVector();
		SourceVector beforeMovementFramePosition = new SourceVector();
		SourceVector previousFramePosition = new SourceVector();
		SourceMdlSequenceDesc aSequenceDesc = (SourceMdlSequenceDesc)aSequenceDescBase;
		SourceMdlAnimationDesc49 anAnimationDesc = (SourceMdlAnimationDesc49)anAnimationDescBase;
		bool thisIsForFirstSequence = (Operators.CompareString(anAnimationDesc.theName, "", TextCompare: false) == 0 || Operators.CompareString(Conversions.ToString(anAnimationDesc.theName[0]), "@", TextCompare: false) == 0) && anAnimationDesc.theAnimIsLinkedToSequence && anAnimationDesc.theLinkedSequences[0] == theMdlFileData.theSequenceDescs[0];
		line = "skeleton";
		theOutputFileStreamWriter.WriteLine(line);
		checked
		{
			if (theMdlFileData.theBones != null)
			{
				theAnimationFrameLines = new SortedList<int, AnimationFrameLine>();
				int frameCount = anAnimationDesc.frameCount;
				if (onlyWriteCorrectiveAnimationRootBones)
				{
					frameCount = 1;
				}
				int num = frameCount - 1;
				for (int frameIndex = 0; frameIndex <= num; frameIndex++)
				{
					theAnimationFrameLines.Clear();
					if ((anAnimationDesc.flags & 0x40) != 0)
					{
						int sectionIndex;
						int sectionFrameIndex;
						if (anAnimationDesc.sectionFrameCount == 0)
						{
							sectionIndex = 0;
							sectionFrameIndex = frameIndex;
						}
						else
						{
							sectionIndex = (int)((double)frameIndex / (double)anAnimationDesc.sectionFrameCount);
							sectionFrameIndex = frameIndex - sectionIndex * anAnimationDesc.sectionFrameCount;
						}
						SourceAniFrameAnim49 aSectionOfAnimation = anAnimationDesc.theSectionsOfFrameAnim[sectionIndex];
						int num2 = theMdlFileData.theBones.Count - 1;
						for (int boneIndex = 0; boneIndex <= num2; boneIndex++)
						{
							SourceMdlBone aBone = theMdlFileData.theBones[boneIndex];
							if (onlyWriteCorrectiveAnimationRootBones && aBone.parentBoneIndex != -1)
							{
								continue;
							}
							AnimationFrameLine aFrameLine = new AnimationFrameLine();
							theAnimationFrameLines.Add(boneIndex, aFrameLine);
							aFrameLine.position = new SourceVector();
							aFrameLine.rotation = new SourceVector();
							if ((anAnimationDesc.flags & 4) > 0)
							{
								aFrameLine.position.x = 0.0;
								aFrameLine.position.y = 0.0;
								aFrameLine.position.z = 0.0;
								aFrameLine.position.debug_text = "ZERO";
								aFrameLine.rotation.x = 0.0;
								aFrameLine.rotation.y = 0.0;
								aFrameLine.rotation.z = 0.0;
								aFrameLine.rotation.debug_text = "ZERO";
							}
							else
							{
								aFrameLine.position.x = aBone.position.x;
								aFrameLine.position.y = aBone.position.y;
								aFrameLine.position.z = aBone.position.z;
								aFrameLine.position.debug_text = "BONE";
								aFrameLine.rotation.x = aBone.rotation.x;
								aFrameLine.rotation.y = aBone.rotation.y;
								aFrameLine.rotation.z = aBone.rotation.z;
								aFrameLine.rotation.debug_text = "BONE";
							}
							byte boneFlag = aSectionOfAnimation.theBoneFlags[boneIndex];
							if (aSectionOfAnimation.theBoneConstantInfos != null)
							{
								BoneConstantInfo49 aBoneConstantInfo = aSectionOfAnimation.theBoneConstantInfos[boneIndex];
								if ((boneFlag & 2) > 0)
								{
									aFrameLine.rotation = MathModule.ToEulerAngles(aBoneConstantInfo.theConstantRawRot.quaternion);
									aFrameLine.rotation.debug_text = "RAWROT";
								}
								if ((boneFlag & 1) > 0)
								{
									aFrameLine.position.x = aBoneConstantInfo.theConstantRawPos.x;
									aFrameLine.position.y = aBoneConstantInfo.theConstantRawPos.y;
									aFrameLine.position.z = aBoneConstantInfo.theConstantRawPos.z;
									aFrameLine.position.debug_text = "RAWPOS";
								}
								if ((boneFlag & 0x20) > 0)
								{
									aFrameLine.position.x = aBoneConstantInfo.theConstantPosition2.x;
									aFrameLine.position.y = aBoneConstantInfo.theConstantPosition2.y;
									aFrameLine.position.z = aBoneConstantInfo.theConstantPosition2.z;
									aFrameLine.position.debug_text = "FRAME_CONST_POS2";
								}
								if ((boneFlag & 0x40) > 0)
								{
									aFrameLine.rotation = MathModule.ToEulerAngles(aBoneConstantInfo.theConstantRotation2.quaternion);
									aFrameLine.rotation.debug_text = "FRAME_CONST_ROT2";
								}
							}
							if (aSectionOfAnimation.theBoneFrameDataInfos != null)
							{
								BoneFrameDataInfo49 aBoneFrameDataInfo = aSectionOfAnimation.theBoneFrameDataInfos[sectionFrameIndex][boneIndex];
								if ((boneFlag & 8) > 0)
								{
									aFrameLine.rotation = MathModule.ToEulerAngles(aBoneFrameDataInfo.theAnimRotation.quaternion);
									aFrameLine.rotation.debug_text = "ANIMROT";
								}
								if ((boneFlag & 4) > 0)
								{
									aFrameLine.position.x = aBoneFrameDataInfo.theAnimPosition.x;
									aFrameLine.position.y = aBoneFrameDataInfo.theAnimPosition.y;
									aFrameLine.position.z = aBoneFrameDataInfo.theAnimPosition.z;
									aFrameLine.position.debug_text = "ANIMPOS";
								}
								if ((boneFlag & 0x10) > 0)
								{
									aFrameLine.position.x = aBoneFrameDataInfo.theFullAnimPosition.x;
									aFrameLine.position.y = aBoneFrameDataInfo.theFullAnimPosition.y;
									aFrameLine.position.z = aBoneFrameDataInfo.theFullAnimPosition.z;
									aFrameLine.position.debug_text = "FULLANIMPOS";
								}
								if ((boneFlag & 0x80) > 0)
								{
									aFrameLine.rotation = MathModule.ToEulerAngles(aBoneFrameDataInfo.theAnimRotationUnknown.quaternion);
									aFrameLine.rotation.debug_text = "FRAME_ANIM_ROT2";
								}
							}
						}
					}
					else
					{
						CalcAnimation(aSequenceDesc, anAnimationDesc, frameIndex, onlyWriteCorrectiveAnimationRootBones);
					}
					line = ((!StudioDefaults.DecompileStricterFormatIsChecked) ? "  time " : "time ");
					line += Conversions.ToString(frameIndex);
					theOutputFileStreamWriter.WriteLine(line);
					int num3 = theAnimationFrameLines.Count - 1;
					for (int i = 0; i <= num3; i++)
					{
						int boneIndex = theAnimationFrameLines.Keys[i];
						AnimationFrameLine aFrameLine = theAnimationFrameLines.Values[i];
						SourceVector adjustedPosition = new SourceVector();
						SourceVector adjustedRotation = new SourceVector();
						AdjustPositionAndRotationByPiecewiseMovement(frameIndex, boneIndex, anAnimationDesc.theMovements, aFrameLine.position, aFrameLine.rotation, ref adjustedPosition, ref adjustedRotation);
						AdjustPositionAndRotation(boneIndex, adjustedPosition, adjustedRotation, thisIsForFirstSequence, ref position, ref rotation);
						if (onlyWriteCorrectiveAnimationRootBones)
						{
							position.x = 0.0;
							position.y = 0.0;
							position.z = 0.0;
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
			}
			line = "end";
			theOutputFileStreamWriter.WriteLine(line);
		}
	}

	private void AdjustPositionAndRotation(int boneIndex, SourceVector iPosition, SourceVector iRotation, bool thisIsForFirstSequence, ref SourceVector oPosition, ref SourceVector oRotation)
	{
		SourceMdlBone aBone = theMdlFileData.theBones[boneIndex];
		if (aBone.parentBoneIndex == -1)
		{
			if (thisIsForFirstSequence && theMdlFileData.theUpAxisYCommandWasUsed)
			{
				oPosition.x = iPosition.y;
				oPosition.y = iPosition.z;
				oPosition.z = iPosition.x;
			}
			else
			{
				oPosition.x = iPosition.y;
				oPosition.y = 0.0 - iPosition.x;
				oPosition.z = iPosition.z;
			}
		}
		else
		{
			oPosition.x = iPosition.x;
			oPosition.y = iPosition.y;
			oPosition.z = iPosition.z;
		}
		if (aBone.parentBoneIndex == -1)
		{
			if (thisIsForFirstSequence && theMdlFileData.theUpAxisYCommandWasUsed)
			{
				oRotation.x = iRotation.x + MathModule.DegreesToRadians(-90.0);
				oRotation.y = iRotation.y;
				oRotation.z = iRotation.z + MathModule.DegreesToRadians(-90.0);
			}
			else
			{
				oRotation.x = iRotation.x;
				oRotation.y = iRotation.y;
				oRotation.z = iRotation.z + MathModule.DegreesToRadians(-90.0);
			}
		}
		else
		{
			oRotation.x = iRotation.x;
			oRotation.y = iRotation.y;
			oRotation.z = iRotation.z;
		}
	}

	private void AdjustPositionAndRotationByPiecewiseMovement(int frameIndex, int boneIndex, List<SourceMdlMovement> movements, SourceVector iPosition, SourceVector iRotation, ref SourceVector oPosition, ref SourceVector oRotation)
	{
		SourceMdlBone aBone = theMdlFileData.theBones[boneIndex];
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
		int previousEndFrameIndex = 0;
		SourceVector vecPos = new SourceVector();
		SourceVector vecAngle = new SourceVector();
		foreach (SourceMdlMovement aMovement in movements)
		{
			if (frameIndex <= aMovement.endframeIndex)
			{
				double f = checked((double)(frameIndex - previousEndFrameIndex) / (double)(aMovement.endframeIndex - previousEndFrameIndex));
				double d = aMovement.v0 * f + 0.5 * (aMovement.v1 - aMovement.v0) * f * f;
				vecPos.x += d * aMovement.vector.x;
				vecPos.y += d * aMovement.vector.y;
				vecPos.z += d * aMovement.vector.z;
				vecAngle.y = vecAngle.y * (1.0 - f) + aMovement.angle * f;
				break;
			}
			previousEndFrameIndex = aMovement.endframeIndex;
			vecPos.x = aMovement.position.x;
			vecPos.y = aMovement.position.y;
			vecPos.z = aMovement.position.z;
			vecAngle.y = aMovement.angle;
		}
		SourceVector tmp = new SourceVector();
		oRotation.z = MathModule.DegreesToRadians(MathModule.RadiansToDegrees(iRotation.z) + vecAngle.y);
		tmp = MathModule.VectorYawRotate(iPosition, MathModule.DegreesToRadians(vecAngle.y));
		oPosition.x = tmp.x + vecPos.x;
		oPosition.y = tmp.y + vecPos.y;
		oPosition.z = tmp.z + vecPos.z;
	}

	private void AdjustPositionAndRotationForDelta(SourceVector iPosition, SourceVector iRotation, ref SourceVector oPosition, ref SourceVector oRotation)
	{
	}

	private void GetFrameInfo(int frameIndex, int boneIndex)
	{
	}

	private string WriteVertexLine(SourceVtxStripGroup07 aStripGroup, int aVtxIndexIndex, int lodIndex, int meshVertexIndexStart, int bodyPartVertexIndexStart, int extraUvChannelIndex)
	{
		string line = "";
		checked
		{
			try
			{
				ushort aVtxVertexIndex = aStripGroup.theVtxIndexes[aVtxIndexIndex];
				SourceVtxVertex07 aVtxVertex = aStripGroup.theVtxVertexes[aVtxVertexIndex];
				int vertexIndex = aVtxVertex.originalMeshVertexIndex + bodyPartVertexIndexStart + meshVertexIndexStart;
				SourceVertex aVertex = ((theVvdFileData.fixupCount != 0) ? theVvdFileData.theFixedVertexesByLod[0][vertexIndex] : theVvdFileData.theVertexes[vertexIndex]);
				line = "  ";
				line += aVertex.boneWeight.bone[0].ToString(StudioDefaults.InternalNumberFormat);
				line += " ";
				if ((theMdlFileData.flags & 0x10) > 0)
				{
					line += aVertex.positionY.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += (0.0 - aVertex.positionX).ToString("0.000000", StudioDefaults.InternalNumberFormat);
				}
				else
				{
					line += aVertex.positionX.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.positionY.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				}
				line += " ";
				line += aVertex.positionZ.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				line += " ";
				if ((theMdlFileData.flags & 0x10) > 0)
				{
					line += aVertex.normalY.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += (0.0 - aVertex.normalX).ToString("0.000000", StudioDefaults.InternalNumberFormat);
				}
				else
				{
					line += aVertex.normalX.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += aVertex.normalY.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				}
				line += " ";
				line += aVertex.normalZ.ToString("0.000000", StudioDefaults.InternalNumberFormat);
				if (extraUvChannelIndex == -1)
				{
					line += " ";
					line += aVertex.texCoordX.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += (1.0 - aVertex.texCoordY).ToString("0.000000", StudioDefaults.InternalNumberFormat);
				}
				else
				{
					double u = theVvdFileData.theExtraDatas[extraUvChannelIndex].theTextureCoordinates[vertexIndex].X;
					double v = theVvdFileData.theExtraDatas[extraUvChannelIndex].theTextureCoordinates[vertexIndex].Y;
					line += " ";
					line += u.ToString("0.000000", StudioDefaults.InternalNumberFormat);
					line += " ";
					line += (1.0 - v).ToString("0.000000", StudioDefaults.InternalNumberFormat);
				}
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

	private void CalculateFirstAnimDescFrameLinesForPhysics(ref AnimationFrameLine aFirstAnimationDescFrameLine)
	{
		SourceMdlSequenceDesc aSequenceDesc = null;
		SourceMdlAnimationDesc49 anAnimationDesc = theMdlFileData.theAnimationDescs[0];
		theAnimationFrameLines = new SortedList<int, AnimationFrameLine>();
		int frameIndex = 0;
		theAnimationFrameLines.Clear();
		CalcAnimation(aSequenceDesc, anAnimationDesc, frameIndex);
		int frameLineIndex = 0;
		int boneIndex = theAnimationFrameLines.Keys[frameLineIndex];
		AnimationFrameLine aFrameLine = theAnimationFrameLines.Values[frameLineIndex];
		aFirstAnimationDescFrameLine.rotation = new SourceVector();
		aFirstAnimationDescFrameLine.position = new SourceVector();
		aFirstAnimationDescFrameLine.rotation.x = aFrameLine.rotation.x;
		aFirstAnimationDescFrameLine.rotation.y = aFrameLine.rotation.y;
		aFirstAnimationDescFrameLine.rotation.z = aFrameLine.rotation.z;
		aFirstAnimationDescFrameLine.position.x = aFrameLine.position.x;
		aFirstAnimationDescFrameLine.position.y = aFrameLine.position.y;
		aFirstAnimationDescFrameLine.position.z = aFrameLine.position.z;
	}

	private void ProcessTransformsForPhysics()
	{
		if (thePhyFileData.theSourcePhyCollisionDatas.Count == 1)
		{
			AnimationFrameLine aFirstAnimationDescFrameLine = new AnimationFrameLine();
			CalculateFirstAnimDescFrameLinesForPhysics(ref aFirstAnimationDescFrameLine);
			SourceVector position = aFirstAnimationDescFrameLine.position;
			SourceVector rotation = aFirstAnimationDescFrameLine.rotation;
			MathModule.AngleMatrix(rotation.x, rotation.y, rotation.z + MathModule.DegreesToRadians(-90.0), ref poseToWorldColumn0, ref poseToWorldColumn1, ref poseToWorldColumn2, ref poseToWorldColumn3);
			poseToWorldColumn3.x = position.y;
			poseToWorldColumn3.y = 0.0 - position.x;
			poseToWorldColumn3.z = position.z;
			MathModule.MatrixInvert(poseToWorldColumn0, poseToWorldColumn1, poseToWorldColumn2, poseToWorldColumn3, ref worldToPoseColumn0, ref worldToPoseColumn1, ref worldToPoseColumn2, ref worldToPoseColumn3);
		}
	}

	private SourceVector TransformPhyVertex(SourceMdlBone aBone, SourceVector vertex, SourcePhyPhysCollisionModel aSourcePhysCollisionModel)
	{
		SourceVector aVectorTransformed = new SourceVector();
		SourceVector aVector = new SourceVector();
		if (theMdlFileData.version >= 44 && theMdlFileData.version <= 47)
		{
			if (thePhyFileData.theSourcePhyCollisionDatas.Count == 1)
			{
				aVectorTransformed.x = 39.37007874015748 * vertex.z;
				aVectorTransformed.y = 39.37007874015748 * (0.0 - vertex.x);
				aVectorTransformed.z = 39.37007874015748 * (0.0 - vertex.y);
			}
			else
			{
				aVector.x = 39.37007874015748 * vertex.x;
				aVector.y = 39.37007874015748 * vertex.z;
				aVector.z = 39.37007874015748 * (0.0 - vertex.y);
				aVectorTransformed = MathModule.VectorITransform(aVector, aBone.poseToBoneColumn0, aBone.poseToBoneColumn1, aBone.poseToBoneColumn2, aBone.poseToBoneColumn3);
			}
		}
		else if (thePhyFileData.theSourcePhyCollisionDatas.Count == 1)
		{
			if ((theMdlFileData.flags & 0x10) > 0)
			{
				aVector.x = 39.37007874015748 * vertex.z;
				aVector.y = 39.37007874015748 * (0.0 - vertex.x);
				aVector.z = 39.37007874015748 * (0.0 - vertex.y);
				aVectorTransformed = MathModule.VectorTransform(aVector, worldToPoseColumn0, worldToPoseColumn1, worldToPoseColumn2, worldToPoseColumn3);
				aVector.x = aVectorTransformed.x;
				aVector.y = aVectorTransformed.z;
				aVector.z = 0.0 - aVectorTransformed.y;
				aVectorTransformed = MathModule.VectorITransform(aVector, aBone.poseToBoneColumn0, aBone.poseToBoneColumn1, aBone.poseToBoneColumn2, aBone.poseToBoneColumn3);
			}
			else
			{
				aVector.x = 39.37007874015748 * vertex.x;
				aVector.y = 39.37007874015748 * (0.0 - vertex.y);
				aVector.z = 39.37007874015748 * (0.0 - vertex.z);
				aVectorTransformed = MathModule.VectorTransform(aVector, worldToPoseColumn0, worldToPoseColumn1, worldToPoseColumn2, worldToPoseColumn3);
				aVector.x = aVectorTransformed.x;
				aVector.y = aVectorTransformed.y;
				aVector.z = aVectorTransformed.z;
				aVectorTransformed = MathModule.VectorITransform(aVector, aBone.poseToBoneColumn0, aBone.poseToBoneColumn1, aBone.poseToBoneColumn2, aBone.poseToBoneColumn3);
			}
		}
		else
		{
			aVector.x = 39.37007874015748 * vertex.x;
			aVector.y = 39.37007874015748 * vertex.z;
			aVector.z = 39.37007874015748 * (0.0 - vertex.y);
			aVectorTransformed = MathModule.VectorITransform(aVector, aBone.poseToBoneColumn0, aBone.poseToBoneColumn1, aBone.poseToBoneColumn2, aBone.poseToBoneColumn3);
		}
		return aVectorTransformed;
	}

	private void CalcAnimation(SourceMdlSequenceDesc aSequenceDesc, SourceMdlAnimationDesc49 anAnimationDesc, int frameIndex, bool onlyWriteCorrectiveAnimationRootBones = false)
	{
		double s = 0.0;
		int animIndex = 0;
		checked
		{
			int sectionIndex;
			int sectionFrameIndex;
			if (anAnimationDesc.sectionFrameCount == 0)
			{
				sectionIndex = 0;
				sectionFrameIndex = frameIndex;
			}
			else
			{
				sectionIndex = (int)((double)frameIndex / (double)anAnimationDesc.sectionFrameCount);
				sectionFrameIndex = frameIndex - sectionIndex * anAnimationDesc.sectionFrameCount;
			}
			SourceMdlAnimation anAnimation = null;
			List<SourceMdlAnimation> aSectionOfAnimation = null;
			if (anAnimationDesc.theSectionsOfAnimations != null)
			{
				aSectionOfAnimation = anAnimationDesc.theSectionsOfAnimations[sectionIndex];
				if (animIndex >= 0 && animIndex < aSectionOfAnimation.Count)
				{
					anAnimation = aSectionOfAnimation[animIndex];
				}
			}
			int num = theMdlFileData.theBones.Count - 1;
			for (int boneIndex = 0; boneIndex <= num; boneIndex++)
			{
				SourceMdlBone aBone = theMdlFileData.theBones[boneIndex];
				if (onlyWriteCorrectiveAnimationRootBones && aBone.parentBoneIndex != -1)
				{
					continue;
				}
				double aWeight = aSequenceDesc?.theBoneWeights[boneIndex] ?? 1.0;
				if (anAnimation != null && anAnimation.boneIndex == boneIndex)
				{
					if (aWeight > 0.0)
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
						SourceVector rot = CalcBoneRotation(sectionFrameIndex, s, aBone, anAnimation, ref aFrameLine.rotationQuat);
						aFrameLine.rotation = new SourceVector();
						aFrameLine.rotation.x = rot.x;
						aFrameLine.rotation.y = rot.y;
						aFrameLine.rotation.z = rot.z;
						aFrameLine.rotation.debug_text = rot.debug_text;
						SourceVector pos = CalcBonePosition(sectionFrameIndex, s, aBone, anAnimation);
						aFrameLine.position = new SourceVector();
						aFrameLine.position.x = pos.x;
						aFrameLine.position.y = pos.y;
						aFrameLine.position.z = pos.z;
						aFrameLine.position.debug_text = pos.debug_text;
					}
					animIndex++;
					anAnimation = ((animIndex < aSectionOfAnimation.Count) ? aSectionOfAnimation[animIndex] : null);
				}
				else if (aWeight > 0.0)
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
					if ((anAnimationDesc.flags & 4) > 0)
					{
						aFrameLine.rotation = new SourceVector();
						aFrameLine.rotation.x = 0.0;
						aFrameLine.rotation.y = 0.0;
						aFrameLine.rotation.z = 0.0;
						aFrameLine.rotation.debug_text = "desc_delta";
						aFrameLine.position = new SourceVector();
						aFrameLine.position.x = 0.0;
						aFrameLine.position.y = 0.0;
						aFrameLine.position.z = 0.0;
						aFrameLine.position.debug_text = "desc_delta";
					}
					else
					{
						aFrameLine.rotation = new SourceVector();
						aFrameLine.rotation.x = aBone.rotation.x;
						aFrameLine.rotation.y = aBone.rotation.y;
						aFrameLine.rotation.z = aBone.rotation.z;
						aFrameLine.rotation.debug_text = "desc_bone";
						aFrameLine.position = new SourceVector();
						aFrameLine.position.x = aBone.position.x;
						aFrameLine.position.y = aBone.position.y;
						aFrameLine.position.z = aBone.position.z;
						aFrameLine.position.debug_text = "desc_bone";
					}
				}
			}
		}
	}

	private SourceVector CalcBoneRotation(int frameIndex, double s, SourceMdlBone aBone, SourceMdlAnimation anAnimation, ref SourceQuaternion rotationQuat)
	{
		SourceQuaternion rot = new SourceQuaternion();
		SourceVector angleVector = new SourceVector();
		if ((anAnimation.flags & 2) > 0)
		{
			rot.x = anAnimation.theRot48bits.x;
			rot.y = anAnimation.theRot48bits.y;
			rot.z = anAnimation.theRot48bits.z;
			rot.w = anAnimation.theRot48bits.w;
			rotationQuat.x = rot.x;
			rotationQuat.y = rot.y;
			rotationQuat.z = rot.z;
			rotationQuat.w = rot.w;
			angleVector = MathModule.ToEulerAngles(rot);
			angleVector.debug_text = "raw48";
			return angleVector;
		}
		if ((anAnimation.flags & 0x20) > 0)
		{
			rot.x = anAnimation.theRot64bits.x;
			rot.y = anAnimation.theRot64bits.y;
			rot.z = anAnimation.theRot64bits.z;
			rot.w = anAnimation.theRot64bits.w;
			rotationQuat.x = rot.x;
			rotationQuat.y = rot.y;
			rotationQuat.z = rot.z;
			rotationQuat.w = rot.w;
			angleVector = MathModule.ToEulerAngles(rot);
			angleVector.debug_text = "raw64 (" + rot.x + ", " + rot.y + ", " + rot.z + ", " + rot.w + ")";
			return angleVector;
		}
		if ((anAnimation.flags & 8) == 0)
		{
			if ((anAnimation.flags & 0x10) > 0)
			{
				angleVector.x = 0.0;
				angleVector.y = 0.0;
				angleVector.z = 0.0;
				rotationQuat.x = 0.0;
				rotationQuat.y = 0.0;
				rotationQuat.z = 0.0;
				rotationQuat.w = 0.0;
				angleVector.debug_text = "delta";
			}
			else
			{
				angleVector.x = aBone.rotation.x;
				angleVector.y = aBone.rotation.y;
				angleVector.z = aBone.rotation.z;
				rotationQuat.x = 0.0;
				rotationQuat.y = 0.0;
				rotationQuat.z = 0.0;
				rotationQuat.w = 0.0;
				angleVector.debug_text = "bone";
			}
			return angleVector;
		}
		SourceMdlAnimationValuePointer rotV = anAnimation.theRotV;
		if (rotV.animXValueOffset <= 0)
		{
			angleVector.x = 0.0;
		}
		else
		{
			angleVector.x = ExtractAnimValue(frameIndex, rotV.theAnimXValues, aBone.rotationScale.x);
		}
		if (rotV.animYValueOffset <= 0)
		{
			angleVector.y = 0.0;
		}
		else
		{
			angleVector.y = ExtractAnimValue(frameIndex, rotV.theAnimYValues, aBone.rotationScale.y);
		}
		if (rotV.animZValueOffset <= 0)
		{
			angleVector.z = 0.0;
		}
		else
		{
			angleVector.z = ExtractAnimValue(frameIndex, rotV.theAnimZValues, aBone.rotationScale.z);
		}
		angleVector.debug_text = "anim";
		if ((anAnimation.flags & 0x10) == 0)
		{
			angleVector.x += aBone.rotation.x;
			angleVector.y += aBone.rotation.y;
			angleVector.z += aBone.rotation.z;
			angleVector.debug_text += "+bone";
		}
		rotationQuat = MathModule.EulerAnglesToQuaternion(angleVector);
		return angleVector;
	}

	private SourceVector CalcBonePosition(int frameIndex, double s, SourceMdlBone aBone, SourceMdlAnimation anAnimation)
	{
		SourceVector pos = new SourceVector();
		if ((anAnimation.flags & 1) > 0)
		{
			pos.x = anAnimation.thePos.x;
			pos.y = anAnimation.thePos.y;
			pos.z = anAnimation.thePos.z;
			pos.debug_text = "raw";
			return pos;
		}
		if ((anAnimation.flags & 4) == 0)
		{
			if ((anAnimation.flags & 0x10) > 0)
			{
				pos.x = 0.0;
				pos.y = 0.0;
				pos.z = 0.0;
				pos.debug_text = "delta";
			}
			else
			{
				pos.x = aBone.position.x;
				pos.y = aBone.position.y;
				pos.z = aBone.position.z;
				pos.debug_text = "bone";
			}
			return pos;
		}
		SourceMdlAnimationValuePointer posV = anAnimation.thePosV;
		if (posV.animXValueOffset <= 0)
		{
			pos.x = 0.0;
		}
		else
		{
			pos.x = ExtractAnimValue(frameIndex, posV.theAnimXValues, aBone.positionScale.x);
		}
		if (posV.animYValueOffset <= 0)
		{
			pos.y = 0.0;
		}
		else
		{
			pos.y = ExtractAnimValue(frameIndex, posV.theAnimYValues, aBone.positionScale.y);
		}
		if (posV.animZValueOffset <= 0)
		{
			pos.z = 0.0;
		}
		else
		{
			pos.z = ExtractAnimValue(frameIndex, posV.theAnimZValues, aBone.positionScale.z);
		}
		pos.debug_text = "anim";
		if ((anAnimation.flags & 0x10) == 0)
		{
			pos.x += aBone.position.x;
			pos.y += aBone.position.y;
			pos.z += aBone.position.z;
			pos.debug_text += "+bone";
		}
		return pos;
	}

	public double ExtractAnimValue(int frameIndex, List<SourceMdlAnimationValue> animValues, double scale)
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
				v1 = ((animValues[animValueIndex].valid <= k) ? ((double)animValues[animValueIndex + animValues[animValueIndex].valid].value * scale) : ((double)animValues[animValueIndex + k + 1].value * scale));
			}
			return v1;
		}
	}
}
