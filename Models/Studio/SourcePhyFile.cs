#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourcePhyFile
{
	private BinaryReader theInputFileReader;

	private SourcePhyFileData thePhyFileData;

	private long thePhyEndOffset;

	private SortedList<float, int> theDampingToCountMap;

	private SortedList<float, int> theInertiaToCountMap;

	private SortedList<float, int> theRotDampingToCountMap;

	private SortedSet<int> theBoneIndexes;

	public SourcePhyFile(BinaryReader phyFileReader, SourcePhyFileData phyFileData, long endOffset = 0L)
	{
		theInputFileReader = phyFileReader;
		thePhyFileData = phyFileData;
		thePhyEndOffset = endOffset;
	}

	public void ReadSourcePhyHeader()
	{
		long fileOffsetStart = theInputFileReader.BaseStream.Position;
		thePhyFileData.size = theInputFileReader.ReadInt32();
		thePhyFileData.id = theInputFileReader.ReadInt32();
		thePhyFileData.solidCount = theInputFileReader.ReadInt32();
		thePhyFileData.checksum = theInputFileReader.ReadInt32();
		checked
		{
			theInputFileReader.BaseStream.Seek(fileOffsetStart + thePhyFileData.size, SeekOrigin.Begin);
		}
	}

	public void ReadSourceCollisionData()
	{
		char[] ivpsId = new char[4];
		thePhyFileData.theSourcePhyMaxConvexPieces = 0;
		thePhyFileData.theSourcePhyCollisionDatas = new List<SourcePhyCollisionData>();
		checked
		{
			int num = thePhyFileData.solidCount - 1;
			for (int solidIndex = 0; solidIndex <= num; solidIndex++)
			{
				SourcePhyCollisionData collisionData = new SourcePhyCollisionData();
				collisionData.theConvexMeshes = new List<SourcePhyConvexMesh>();
				collisionData.theVertices = new List<SourcePhyVertex>();
				theBoneIndexes = new SortedSet<int>();
				collisionData.size = theInputFileReader.ReadInt32();
				long nextSolidDataStreamPosition = theInputFileReader.BaseStream.Position + collisionData.size;
				long phyDataStreamPosition = theInputFileReader.BaseStream.Position;
				char[] vphyId = new char[4];
				vphyId = theInputFileReader.ReadChars(4);
				theInputFileReader.BaseStream.Seek(phyDataStreamPosition, SeekOrigin.Begin);
				if (Operators.CompareString(new string(vphyId), "VPHY", TextCompare: false) != 0)
				{
					ReadPhyData_VERSION37();
				}
				else
				{
					ReadPhyData_VERSION48();
				}
				ivpsId = theInputFileReader.ReadChars(4);
				List<int> vertices = new List<int>();
				long vertexDataStreamPosition = theInputFileReader.BaseStream.Position + collisionData.size;
				while (theInputFileReader.BaseStream.Position < vertexDataStreamPosition)
				{
					SourcePhyConvexMesh convexMesh = new SourcePhyConvexMesh();
					long faceDataStreamPosition = theInputFileReader.BaseStream.Position;
					long vertexDataOffset = theInputFileReader.ReadInt32();
					vertexDataStreamPosition = faceDataStreamPosition + vertexDataOffset;
					convexMesh.theBoneIndex = theInputFileReader.ReadInt32() - 1;
					theBoneIndexes.Add(convexMesh.theBoneIndex);
					convexMesh.flags = theInputFileReader.ReadInt32();
					int triangleCount = theInputFileReader.ReadInt32();
					int num2 = triangleCount - 1;
					for (int i = 0; i <= num2; i++)
					{
						SourcePhyFace phyTriangle = new SourcePhyFace();
						int triangleIndex = theInputFileReader.ReadByte();
						theInputFileReader.ReadByte();
						theInputFileReader.ReadUInt16();
						int j = 0;
						do
						{
							phyTriangle.vertexIndex[j] = theInputFileReader.ReadUInt16();
							theInputFileReader.ReadUInt16();
							if (!vertices.Contains(phyTriangle.vertexIndex[j]))
							{
								vertices.Add(phyTriangle.vertexIndex[j]);
							}
							j++;
						}
						while (j <= 2);
						convexMesh.theFaces.Add(phyTriangle);
					}
					collisionData.theConvexMeshes.Add(convexMesh);
				}
				if (thePhyFileData.theSourcePhyMaxConvexPieces < collisionData.theConvexMeshes.Count)
				{
					thePhyFileData.theSourcePhyMaxConvexPieces = collisionData.theConvexMeshes.Count;
				}
				theInputFileReader.BaseStream.Seek(vertexDataStreamPosition, SeekOrigin.Begin);
				List<SourcePhyVertex> convexMesh0Vertices = collisionData.theConvexMeshes[0].theVertices;
				int num3 = vertices.Count - 1;
				for (int k = 0; k <= num3; k++)
				{
					SourcePhyVertex phyVertex = new SourcePhyVertex();
					phyVertex.vertex.x = theInputFileReader.ReadSingle();
					phyVertex.vertex.y = theInputFileReader.ReadSingle();
					phyVertex.vertex.z = theInputFileReader.ReadSingle();
					double w = theInputFileReader.ReadSingle();
					convexMesh0Vertices.Add(phyVertex);
				}
				int num4 = collisionData.theConvexMeshes.Count - 1;
				for (int convexMeshIndex = 1; convexMeshIndex <= num4; convexMeshIndex++)
				{
					SourcePhyConvexMesh convexMesh = collisionData.theConvexMeshes[convexMeshIndex];
					int num5 = vertices.Count - 1;
					for (int l = 0; l <= num5; l++)
					{
						SourcePhyVertex phyVertex2 = new SourcePhyVertex();
						phyVertex2.vertex.x = convexMesh0Vertices[l].vertex.x;
						phyVertex2.vertex.y = convexMesh0Vertices[l].vertex.y;
						phyVertex2.vertex.z = convexMesh0Vertices[l].vertex.z;
						convexMesh.theVertices.Add(phyVertex2);
					}
				}
				thePhyFileData.theSourcePhyCollisionDatas.Add(collisionData);
				string boneIndexesText = "";
				foreach (int theBoneIndex in theBoneIndexes)
				{
					boneIndexesText = boneIndexesText + "  " + theBoneIndex;
				}
				theInputFileReader.BaseStream.Seek(nextSolidDataStreamPosition, SeekOrigin.Begin);
			}
			thePhyFileData.theSourcePhyKeyValueDataOffset = theInputFileReader.BaseStream.Position;
		}
	}

	public void ReadPhyData_VERSION37()
	{
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
	}

	public void ReadPhyData_VERSION48()
	{
		char[] vphyId = new char[4];
		vphyId = theInputFileReader.ReadChars(4);
		int tempInt = theInputFileReader.ReadUInt16();
		tempInt = theInputFileReader.ReadUInt16();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
		theInputFileReader.ReadInt32();
	}

	public void CalculateVertexNormals()
	{
		if (thePhyFileData.theSourcePhyCollisionDatas == null)
		{
			return;
		}
		checked
		{
			int num = thePhyFileData.theSourcePhyCollisionDatas.Count - 1;
			for (int collisionDataIndex = 0; collisionDataIndex <= num; collisionDataIndex++)
			{
				SourcePhyCollisionData collisionData = thePhyFileData.theSourcePhyCollisionDatas[collisionDataIndex];
				int num2 = collisionData.theConvexMeshes.Count - 1;
				for (int faceSectionIndex = 0; faceSectionIndex <= num2; faceSectionIndex++)
				{
					SourcePhyConvexMesh faceSection = collisionData.theConvexMeshes[faceSectionIndex];
					int num3 = faceSection.theFaces.Count - 1;
					for (int triangleIndex = 0; triangleIndex <= num3; triangleIndex++)
					{
						SourcePhyFace aTriangle = faceSection.theFaces[triangleIndex];
						CalculateFaceNormal(faceSection, aTriangle);
					}
				}
			}
		}
	}

	public void ReadSourcePhysCollisionModels()
	{
		checked
		{
			{
				bool thereIsAValue = true;
				string key = "";
				string value = "";
				thePhyFileData.theSourcePhyPhysCollisionModels = new List<SourcePhyPhysCollisionModel>();
				theDampingToCountMap = new SortedList<float, int>();
				theInertiaToCountMap = new SortedList<float, int>();
				theRotDampingToCountMap = new SortedList<float, int>();
				string line;
				do
				{
					SourcePhyPhysCollisionModel aSourcePhysCollisionModel = new SourcePhyPhysCollisionModel();
					long tempStreamOffset = theInputFileReader.BaseStream.Position;
					line = FileManager.ReadTextLine(theInputFileReader);
					if (line == null || Operators.CompareString(line, "solid {", TextCompare: false) != 0)
					{
						theInputFileReader.BaseStream.Seek(tempStreamOffset, SeekOrigin.Begin);
						break;
					}
					while (thereIsAValue)
					{
						thereIsAValue = FileManager.ReadKeyValueLine(theInputFileReader, ref key, ref value);
						if (!thereIsAValue)
						{
							continue;
						}
						switch (key)
						{
						case "index":
							aSourcePhysCollisionModel.theIndex = int.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "name":
							aSourcePhysCollisionModel.theName = value;
							break;
						case "parent":
							aSourcePhysCollisionModel.theParentIsValid = true;
							aSourcePhysCollisionModel.theParentName = value;
							break;
						case "mass":
							aSourcePhysCollisionModel.theMass = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "surfaceprop":
							aSourcePhysCollisionModel.theSurfaceProp = value;
							break;
						case "damping":
							aSourcePhysCollisionModel.theDamping = float.Parse(value, StudioDefaults.InternalNumberFormat);
							if (theDampingToCountMap.ContainsKey(aSourcePhysCollisionModel.theDamping))
							{
								theDampingToCountMap[aSourcePhysCollisionModel.theDamping]++;
							}
							else
							{
								theDampingToCountMap.Add(aSourcePhysCollisionModel.theDamping, 1);
							}
							break;
						case "rotdamping":
							aSourcePhysCollisionModel.theRotDamping = float.Parse(value, StudioDefaults.InternalNumberFormat);
							if (theRotDampingToCountMap.ContainsKey(aSourcePhysCollisionModel.theRotDamping))
							{
								theRotDampingToCountMap[aSourcePhysCollisionModel.theRotDamping]++;
							}
							else
							{
								theRotDampingToCountMap.Add(aSourcePhysCollisionModel.theRotDamping, 1);
							}
							break;
						case "drag":
							aSourcePhysCollisionModel.theDragCoefficientIsValid = true;
							aSourcePhysCollisionModel.theDragCoefficient = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "rollingDrag":
							aSourcePhysCollisionModel.theRollingDragCoefficientIsValid = true;
							aSourcePhysCollisionModel.theRollingDragCoefficient = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "inertia":
							aSourcePhysCollisionModel.theInertia = float.Parse(value, StudioDefaults.InternalNumberFormat);
							if (theInertiaToCountMap.ContainsKey(aSourcePhysCollisionModel.theInertia))
							{
								theInertiaToCountMap[aSourcePhysCollisionModel.theInertia]++;
							}
							else
							{
								theInertiaToCountMap.Add(aSourcePhysCollisionModel.theInertia, 1);
							}
							break;
						case "volume":
							aSourcePhysCollisionModel.theVolume = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "massbias":
							aSourcePhysCollisionModel.theMassBiasIsValid = true;
							aSourcePhysCollisionModel.theMassBias = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						}
					}
					if (key == null || Operators.CompareString(key, "}", TextCompare: false) != 0)
					{
						break;
					}
					thePhyFileData.theSourcePhyPhysCollisionModels.Add(aSourcePhysCollisionModel);
					thereIsAValue = true;
				}
				while (line != null);
				int maxCount = 0;
				thePhyFileData.theSourcePhyPhysCollisionModelMostUsedValues = new SourcePhyPhysCollisionModel();
				int num = theDampingToCountMap.Count - 1;
				float maxValue = default;
				for (int i = 0; i <= num; i++)
				{
					if (maxCount <= theDampingToCountMap.Values[i])
					{
						maxValue = theDampingToCountMap.Keys[i];
						maxCount = theDampingToCountMap.Values[i];
					}
				}
				thePhyFileData.theSourcePhyPhysCollisionModelMostUsedValues.theDamping = maxValue;
				maxCount = 0;
				int num2 = theInertiaToCountMap.Count - 1;
				for (int j = 0; j <= num2; j++)
				{
					if (maxCount <= theInertiaToCountMap.Values[j])
					{
						maxValue = theInertiaToCountMap.Keys[j];
						maxCount = theInertiaToCountMap.Values[j];
					}
				}
				thePhyFileData.theSourcePhyPhysCollisionModelMostUsedValues.theInertia = maxValue;
				maxCount = 0;
				int num3 = theRotDampingToCountMap.Count - 1;
				for (int k = 0; k <= num3; k++)
				{
					if (maxCount <= theRotDampingToCountMap.Values[k])
					{
						maxValue = theRotDampingToCountMap.Keys[k];
						maxCount = theRotDampingToCountMap.Values[k];
					}
				}
				thePhyFileData.theSourcePhyPhysCollisionModelMostUsedValues.theRotDamping = maxValue;
			}
		}
	}

	public void ReadSourcePhyRagdollConstraintDescs()
	{
		long fileOffsetStart = theInputFileReader.BaseStream.Position;
		try
		{
			bool thereIsAValue = true;
			string key = "";
			string value = "";
			thePhyFileData.theSourcePhyRagdollConstraintDescs = new SortedList<int, SourcePhyRagdollConstraint>();
			string line;
			do
			{
				SourcePhyRagdollConstraint aSourceRagdollConstraintDesc = new SourcePhyRagdollConstraint();
				long tempStreamOffset = theInputFileReader.BaseStream.Position;
				line = FileManager.ReadTextLine(theInputFileReader);
				if (line == null || Operators.CompareString(line, "ragdollconstraint {", TextCompare: false) != 0)
				{
					theInputFileReader.BaseStream.Seek(tempStreamOffset, SeekOrigin.Begin);
					break;
				}
				while (thereIsAValue)
				{
					thereIsAValue = FileManager.ReadKeyValueLine(theInputFileReader, ref key, ref value);
					if (thereIsAValue)
					{
						switch (key)
						{
						case "parent":
							aSourceRagdollConstraintDesc.theParentIndex = int.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "child":
							aSourceRagdollConstraintDesc.theChildIndex = int.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "xmin":
							aSourceRagdollConstraintDesc.theXMin = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "xmax":
							aSourceRagdollConstraintDesc.theXMax = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "xfriction":
							aSourceRagdollConstraintDesc.theXFriction = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "ymin":
							aSourceRagdollConstraintDesc.theYMin = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "ymax":
							aSourceRagdollConstraintDesc.theYMax = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "yfriction":
							aSourceRagdollConstraintDesc.theYFriction = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "zmin":
							aSourceRagdollConstraintDesc.theZMin = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "zmax":
							aSourceRagdollConstraintDesc.theZMax = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "zfriction":
							aSourceRagdollConstraintDesc.theZFriction = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						}
					}
				}
				if (key == null || Operators.CompareString(key, "}", TextCompare: false) != 0)
				{
					break;
				}
				thePhyFileData.theSourcePhyRagdollConstraintDescs.Add(aSourceRagdollConstraintDesc.theChildIndex, aSourceRagdollConstraintDesc);
				thereIsAValue = true;
			}
			while (line != null);
		}
		catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
		{
			throw;
		}
		finally
		{
		}
		if (fileOffsetStart < theInputFileReader.BaseStream.Position)
		{
		}
	}

	public void ReadSourcePhyCollisionRules()
	{
		long fileOffsetStart = theInputFileReader.BaseStream.Position;
		try
		{
			bool thereIsAValue = true;
			string key = "";
			string value = "";
			thePhyFileData.theSourcePhyCollisionPairs = new List<SourcePhyCollisionPair>();
			string line;
			do
			{
				long tempStreamOffset = theInputFileReader.BaseStream.Position;
				line = FileManager.ReadTextLine(theInputFileReader);
				if (line == null || Operators.CompareString(line, "collisionrules {", TextCompare: false) != 0)
				{
					theInputFileReader.BaseStream.Seek(tempStreamOffset, SeekOrigin.Begin);
					break;
				}
				char[] delimiters = new char[1] { ',' };
				string[] tokens = new string[1] { "" };
				while (thereIsAValue)
				{
					thereIsAValue = FileManager.ReadKeyValueLine(theInputFileReader, ref key, ref value);
					if (!thereIsAValue)
					{
						continue;
					}
					if (Operators.CompareString(key, "collisionpair", TextCompare: false) == 0)
					{
						tokens = value.Split(delimiters, StringSplitOptions.RemoveEmptyEntries);
						if (tokens.Length == 2)
						{
							SourcePhyCollisionPair aSourcePhyCollisionPair = new SourcePhyCollisionPair();
							aSourcePhyCollisionPair.obj0 = int.Parse(tokens[0], StudioDefaults.InternalNumberFormat);
							aSourcePhyCollisionPair.obj1 = int.Parse(tokens[1], StudioDefaults.InternalNumberFormat);
							thePhyFileData.theSourcePhyCollisionPairs.Add(aSourcePhyCollisionPair);
						}
					}
					else if (Operators.CompareString(key, "selfcollisions", TextCompare: false) == 0)
					{
						thePhyFileData.theSourcePhySelfCollides = false;
					}
				}
				if (key == null || Operators.CompareString(key, "}", TextCompare: false) != 0)
				{
					break;
				}
				thereIsAValue = true;
			}
			while (line != null);
		}
		catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
		{
			throw;
		}
		finally
		{
		}
		if (fileOffsetStart < theInputFileReader.BaseStream.Position)
		{
		}
	}

	public void ReadSourcePhyAnimatedFrictionSection()
	{
		long fileOffsetStart = theInputFileReader.BaseStream.Position;
		try
		{
			bool thereIsAValue = true;
			string key = "";
			string value = "";
			thePhyFileData.theSourcePhyAnimatedFrictionSection = new SourcePhyAnimatedFrictionSection();
			string line;
			do
			{
				long tempStreamOffset = theInputFileReader.BaseStream.Position;
				line = FileManager.ReadTextLine(theInputFileReader);
				if (line == null || Operators.CompareString(line, "animatedfriction {", TextCompare: false) != 0)
				{
					theInputFileReader.BaseStream.Seek(tempStreamOffset, SeekOrigin.Begin);
					break;
				}
				while (thereIsAValue)
				{
					thereIsAValue = FileManager.ReadKeyValueLine(theInputFileReader, ref key, ref value);
					if (thereIsAValue)
					{
						switch (key)
						{
						case "animfrictionmin":
							thePhyFileData.theSourcePhyAnimatedFrictionSection.animFrictionMin = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "animfrictionmax":
							thePhyFileData.theSourcePhyAnimatedFrictionSection.animFrictionMax = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "animfrictiontimein":
							thePhyFileData.theSourcePhyAnimatedFrictionSection.animFrictionTimeIn = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "animfrictiontimeout":
							thePhyFileData.theSourcePhyAnimatedFrictionSection.animFrictionTimeOut = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						case "animfrictiontimehold":
							thePhyFileData.theSourcePhyAnimatedFrictionSection.animFrictionTimeHold = float.Parse(value, StudioDefaults.InternalNumberFormat);
							break;
						}
					}
				}
				if (key == null || Operators.CompareString(key, "}", TextCompare: false) != 0)
				{
					break;
				}
				thereIsAValue = true;
			}
			while (line != null);
		}
		catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
		{
		}
		finally
		{
		}
		if (fileOffsetStart < theInputFileReader.BaseStream.Position)
		{
		}
	}

	public void ReadSourcePhyEditParamsSection()
	{
		long fileOffsetStart = theInputFileReader.BaseStream.Position;
		try
		{
			bool thereIsAValue = true;
			string key = "";
			string value = "";
			thePhyFileData.theSourcePhyEditParamsSection = new SourcePhyEditParamsSection();
			string line;
			do
			{
				long tempStreamOffset = theInputFileReader.BaseStream.Position;
				line = FileManager.ReadTextLine(theInputFileReader);
				if (line == null || Operators.CompareString(line, "editparams {", TextCompare: false) != 0)
				{
					theInputFileReader.BaseStream.Seek(tempStreamOffset, SeekOrigin.Begin);
					break;
				}
				char[] delimiters = new char[1] { ',' };
				string[] tokens = new string[1] { "" };
				while (thereIsAValue)
				{
					thereIsAValue = FileManager.ReadKeyValueLine(theInputFileReader, ref key, ref value);
					if (Operators.CompareString(key, "rootname", TextCompare: false) == 0)
					{
						thereIsAValue = true;
						if (Operators.CompareString(key, value, TextCompare: false) != 0)
						{
							thePhyFileData.theSourcePhyEditParamsSection.rootName = value;
						}
					}
					else if (thereIsAValue)
					{
						if (Operators.CompareString(key, "concave", TextCompare: false) == 0)
						{
							thePhyFileData.theSourcePhyEditParamsSection.concave = value;
						}
						else if (Operators.CompareString(key, "totalmass", TextCompare: false) == 0)
						{
							thePhyFileData.theSourcePhyEditParamsSection.totalMass = float.Parse(value, StudioDefaults.InternalNumberFormat);
						}
					}
				}
				if (key == null || Operators.CompareString(key, "}", TextCompare: false) != 0)
				{
					break;
				}
				thereIsAValue = true;
			}
			while (line != null);
		}
		catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
		{
		}
		finally
		{
		}
		if (fileOffsetStart < theInputFileReader.BaseStream.Position)
		{
		}
	}

	public void ReadCollisionTextSection()
	{
		long fileOffsetStart = theInputFileReader.BaseStream.Position;
		checked
		{
			try
			{
				long endOffset = ((thePhyEndOffset != 0) ? thePhyEndOffset : (theInputFileReader.BaseStream.Length - 1));
				thePhyFileData.theSourcePhyCollisionText = Common.ReadPhyCollisionTextSection(theInputFileReader, endOffset);
			}
			catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
			{
			}
			finally
			{
			}
			if (fileOffsetStart < theInputFileReader.BaseStream.Position)
			{
			}
		}
	}

	private void CalculateFaceNormal(SourcePhyConvexMesh faceSection, SourcePhyFace aTriangle)
	{
		SourceVector[] vertex = new SourceVector[4];
		SourceVector vector0 = new SourceVector();
		SourceVector vector1 = new SourceVector();
		SourceVector normalVector = new SourceVector();
		int vertexIndex = 0;
		checked
		{
			do
			{
				vertex[vertexIndex] = faceSection.theVertices[aTriangle.vertexIndex[vertexIndex]].vertex;
				vertexIndex++;
			}
			while (vertexIndex <= 2);
			vector0.x = vertex[0].x - vertex[1].x;
			vector0.y = vertex[0].y - vertex[1].y;
			vector0.z = vertex[0].z - vertex[1].z;
			vector1.x = vertex[1].x - vertex[2].x;
			vector1.y = vertex[1].y - vertex[2].y;
			vector1.z = vertex[1].z - vertex[2].z;
			normalVector = vector0.CrossProduct(vector1);
			int vertexIndex2 = 0;
			do
			{
				SourcePhyVertex phyVertex = faceSection.theVertices[aTriangle.vertexIndex[vertexIndex2]];
				phyVertex.UnnormalizedNormal.x += normalVector.x;
				phyVertex.UnnormalizedNormal.y += normalVector.y;
				phyVertex.UnnormalizedNormal.z += normalVector.z;
				vertexIndex2++;
			}
			while (vertexIndex2 <= 2);
		}
	}
}
