#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlLinearBone
{
	public int boneCount;

	public int flagsOffset;

	public int parentOffset;

	public int posOffset;

	public int quatOffset;

	public int rotOffset;

	public int poseToBoneOffset;

	public int posScaleOffset;

	public int rotScaleOffset;

	public int qAlignmentOffset;

	public int[] unused;

	public List<int> theFlags;

	public List<int> theParents;

	public List<SourceVector> thePositions;

	public List<SourceQuaternion> theQuaternions;

	public List<SourceVector> theRotations;

	public List<SourceVector> thePoseToBoneDataColumn0s;

	public List<SourceVector> thePoseToBoneDataColumn1s;

	public List<SourceVector> thePoseToBoneDataColumn2s;

	public List<SourceVector> thePoseToBoneDataColumn3s;

	public List<SourceVector> thePositionScales;

	public List<SourceVector> theRotationScales;

	public List<SourceQuaternion> theQAlignments;

	public SourceMdlLinearBone()
	{
		unused = new int[6];
		theFlags = new List<int>();
		theParents = new List<int>();
		thePositions = new List<SourceVector>();
		theQuaternions = new List<SourceQuaternion>();
		theRotations = new List<SourceVector>();
		thePoseToBoneDataColumn0s = new List<SourceVector>();
		thePoseToBoneDataColumn1s = new List<SourceVector>();
		thePoseToBoneDataColumn2s = new List<SourceVector>();
		thePoseToBoneDataColumn3s = new List<SourceVector>();
		thePositionScales = new List<SourceVector>();
		theRotationScales = new List<SourceVector>();
		theQAlignments = new List<SourceQuaternion>();
	}
}
