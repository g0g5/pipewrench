#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

[StandardModule]
internal sealed class SourceFileNamesModule
{
	public static string CreateBodyGroupSmdFileName(string givenBodyGroupSmdFileName, int bodyPartIndex, int modelIndex, int lodIndex, string modelName, string bodyModelName, int extraUvChannelIndex = -1)
	{
		string bodyGroupSmdFileName = "";
		string bodyModelFileName = "";
		string bodyModelFileNameWithoutExtension = "";
		if (!string.IsNullOrEmpty(givenBodyGroupSmdFileName))
		{
			bodyGroupSmdFileName = givenBodyGroupSmdFileName;
			if (lodIndex == 0 && extraUvChannelIndex >= 0)
			{
				bodyGroupSmdFileName = Path.GetFileNameWithoutExtension(givenBodyGroupSmdFileName);
				bodyGroupSmdFileName += "_uv";
				bodyGroupSmdFileName += extraUvChannelIndex;
				bodyGroupSmdFileName += Path.GetExtension(givenBodyGroupSmdFileName);
			}
		}
		else
		{
			try
			{
				bodyModelFileName = Path.GetFileName(bodyModelName.Trim(new char[1]));
				if (FileManager.FilePathHasInvalidChars(bodyModelFileName))
				{
					bodyModelFileName = "body";
					bodyModelFileName += Conversions.ToString(bodyPartIndex);
					bodyModelFileName += "_model";
					bodyModelFileName += Conversions.ToString(modelIndex);
				}
			}
			catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
			{
				bodyModelFileName = "body";
				bodyModelFileName += Conversions.ToString(bodyPartIndex);
				bodyModelFileName += "_model";
				bodyModelFileName += Conversions.ToString(modelIndex);
			}
			bodyModelFileNameWithoutExtension = Path.GetFileNameWithoutExtension(bodyModelFileName);
			if (StudioDefaults.DecompilePrefixFileNamesWithModelNameIsChecked && !bodyModelFileName.ToLower(StudioDefaults.InternalCultureInfo).StartsWith(modelName.ToLower(StudioDefaults.InternalCultureInfo)))
			{
				bodyGroupSmdFileName = bodyGroupSmdFileName + modelName + "_";
			}
			bodyGroupSmdFileName += bodyModelFileNameWithoutExtension;
			if (lodIndex == 0)
			{
				if (extraUvChannelIndex >= 0)
				{
					bodyGroupSmdFileName += "_uv";
					bodyGroupSmdFileName += extraUvChannelIndex;
				}
			}
			else
			{
				bodyGroupSmdFileName += "_lod";
				bodyGroupSmdFileName += lodIndex;
			}
			bodyGroupSmdFileName = FileManager.GetCleanFileNameWithoutExtension(bodyGroupSmdFileName);
			bodyGroupSmdFileName = GetUniqueSmdFileName(bodyGroupSmdFileName);
			bodyGroupSmdFileName += ".smd";
		}
		return bodyGroupSmdFileName;
	}

	public static string GetAnimationSmdRelativePath(string modelName)
	{
		string path = "";
		if (StudioDefaults.DecompileBoneAnimationPlaceInSubfolderIsChecked)
		{
			path = modelName + "_anims";
		}
		return path;
	}

	public static string CreateAnimationSmdRelativePathFileName(string givenAnimationSmdRelativePathFileName, string modelName, string iAnimationName, int blendIndex = -2)
	{
		string animationSmdRelativePathFileName;
		if (!string.IsNullOrEmpty(givenAnimationSmdRelativePathFileName))
		{
			animationSmdRelativePathFileName = givenAnimationSmdRelativePathFileName;
		}
		else
		{
			try
			{
				iAnimationName = iAnimationName.Trim(new char[1]);
				char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
				foreach (char invalidChar in invalidFileNameChars)
				{
					iAnimationName = iAnimationName.Replace(Conversions.ToString(invalidChar), "");
				}
				if (FileManager.FilePathHasInvalidChars(iAnimationName))
				{
					iAnimationName = "anim";
				}
			}
			catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
			{
				iAnimationName = "anim";
			}
			string animationName;
			if (blendIndex >= 0)
			{
				animationName = iAnimationName + "_blend" + checked(blendIndex + 1).ToString("00");
			}
			else if (blendIndex == -1)
			{
				animationName = iAnimationName;
			}
			else if (string.IsNullOrEmpty(iAnimationName))
			{
				animationName = "";
			}
			else
			{
				animationName = ((iAnimationName[0] != '@') ? iAnimationName : iAnimationName.Substring(1));
			}
			if (!StudioDefaults.DecompileBoneAnimationPlaceInSubfolderIsChecked)
			{
				animationName = modelName + "_anim_" + iAnimationName;
			}
			animationSmdRelativePathFileName = Path.Combine(GetAnimationSmdRelativePath(modelName), animationName);
			animationSmdRelativePathFileName = GetUniqueSmdFileName(animationSmdRelativePathFileName);
			if (Operators.CompareString(Path.GetExtension(animationSmdRelativePathFileName), ".smd", TextCompare: false) != 0)
			{
				animationSmdRelativePathFileName += ".smd";
			}
		}
		return animationSmdRelativePathFileName;
	}

	public static string CreateCorrectiveAnimationName(string givenAnimationSmdRelativePathFileName)
	{
		return givenAnimationSmdRelativePathFileName + "_corrective_animation";
	}

	public static string CreateCorrectiveAnimationSmdRelativePathFileName(string givenAnimationSmdRelativePathFileName, string modelName)
	{
		string animationSmdRelativePathFileName = CreateCorrectiveAnimationName(givenAnimationSmdRelativePathFileName) + ".smd";
		return Path.Combine(GetAnimationSmdRelativePath(modelName), animationSmdRelativePathFileName);
	}

	public static string GetVrdFileName(string modelName)
	{
		return modelName + ".vrd";
	}

	public static string GetVtaFileName(string modelName, int bodyPartIndex)
	{
		string vtaFileName = modelName;
		vtaFileName += "_";
		vtaFileName += checked(bodyPartIndex + 1).ToString("00");
		return vtaFileName + ".vta";
	}

	public static string CreatePhysicsSmdFileName(string givenPhysicsSmdFileName, string modelName)
	{
		if (!string.IsNullOrEmpty(givenPhysicsSmdFileName))
		{
			return givenPhysicsSmdFileName;
		}
		string physicsSmdFileName = modelName;
		physicsSmdFileName += "_physics";
		physicsSmdFileName = GetUniqueSmdFileName(physicsSmdFileName);
		return physicsSmdFileName + ".smd";
	}

	public static string GetDeclareSequenceQciFileName(string modelName)
	{
		return modelName + "_DeclareSequence.qci";
	}

	public static void MovePathsFromTextureFileNamesToTexturePaths(ref List<string> texturePaths, ref List<string> texturePathFileNames)
	{
		List<string> texturePathsLowercase = new List<string>(texturePaths.Count);
		foreach (string aTexturePath in texturePaths)
		{
			texturePathsLowercase.Add(aTexturePath.ToLower());
		}
		checked
		{
			int num = texturePathFileNames.Count - 1;
			for (int fileNameIndex = 0; fileNameIndex <= num; fileNameIndex++)
			{
				string aTexturePathFileName = texturePathFileNames[fileNameIndex];
				aTexturePathFileName = FileManager.GetCleanPathFileName(aTexturePathFileName, returnFullPathFileName: false);
				string aTexturePath2 = FileManager.GetPath(aTexturePathFileName);
				string aTextureFileName = Path.GetFileName(aTexturePathFileName);
				string aTexturePathFileNameLowercase = aTexturePathFileName.ToLower();
				string aTexturePathLowercase = FileManager.GetPath(aTexturePathFileNameLowercase);
				if (Operators.CompareString(aTexturePathLowercase, "", TextCompare: false) != 0)
				{
					if (!texturePathsLowercase.Contains(aTexturePathLowercase) && !texturePathsLowercase.Contains(aTexturePathLowercase + Conversions.ToString(Path.DirectorySeparatorChar)) && !texturePathsLowercase.Contains(aTexturePathLowercase + Conversions.ToString(Path.AltDirectorySeparatorChar)))
					{
						texturePaths.Insert(0, aTexturePath2);
						texturePathsLowercase.Insert(0, aTexturePathLowercase);
					}
					texturePathFileNames[fileNameIndex] = aTextureFileName;
				}
			}
		}
	}

	private static string GetUniqueSmdFileName(string givenSmdFileName)
	{
		string smdFileName = givenSmdFileName;
		int nameNumber = 1;
		while (StudioDefaults.SmdFileNames.Contains(smdFileName.ToLower(StudioDefaults.InternalCultureInfo)))
		{
			nameNumber = checked(nameNumber + 1);
			smdFileName = givenSmdFileName + "_" + nameNumber;
		}
		StudioDefaults.SmdFileNames.Add(smdFileName.ToLower(StudioDefaults.InternalCultureInfo));
		return smdFileName;
	}
}
