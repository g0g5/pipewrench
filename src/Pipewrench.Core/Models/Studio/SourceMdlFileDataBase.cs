#nullable disable
using System.Collections.Generic;

namespace Pipewrench.Assets.Studio;

internal class SourceMdlFileDataBase : SourceFileData
{
	public char[] id;

	public int version;

	public int fileSize;

	public int checksum;

	public long theActualFileSize;

	public string theID;

	public string theModelName;

	public string theFileName;

	public List<string> theModifiedTexturePaths;

	public List<string> theModifiedTextureFileNames;

	public bool theChecksumIsValid;

	public bool theMdlFileOnlyHasAnimations;

	public bool theUpAxisYCommandWasUsed;

	public SourceMdlFileDataBase()
	{
		id = new char[4];
		theModifiedTexturePaths = new List<string>();
		theModifiedTextureFileNames = new List<string>();
		fileSize = -1;
		theChecksumIsValid = true;
		theMdlFileOnlyHasAnimations = false;
		theUpAxisYCommandWasUsed = false;
	}
}
