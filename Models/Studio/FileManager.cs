#nullable disable
using System;
using System.IO;
using System.Text;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal static class FileManager
{
	public static void Align(BinaryReader reader, long end, int alignment)
	{
		reader.BaseStream.Position = MathModule.AlignLong(end + 1, alignment);
	}

	public static string ReadText(BinaryReader reader, int length)
	{
		if (length < 0 || length > reader.BaseStream.Length - reader.BaseStream.Position)
			throw new InvalidDataException("Invalid string length.");
		return new string(reader.ReadChars(length));
	}

	public static string ReadNullTerminatedString(BinaryReader inputFileReader)
	{
		StringBuilder text = new StringBuilder();
		text.Length = 0;
		while (inputFileReader.PeekChar() > 0)
		{
			text.Append(inputFileReader.ReadChar());
		}
		inputFileReader.ReadChar();
		return text.ToString();
	}

	public static bool ReadKeyValueLine(BinaryReader inputFileReader, ref string oKey, ref string oValue)
	{
		char[] delimiters = new char[1] { '"' };
		string[] tokens = new string[1] { "" };
		string line = ReadTextLine(inputFileReader);
		if (line != null)
		{
			tokens = line.Split(delimiters, StringSplitOptions.RemoveEmptyEntries);
			if (tokens.Length == 3)
			{
				oKey = tokens[0];
				oValue = tokens[2];
				return true;
			}
			if (tokens.Length == 2)
			{
				oKey = tokens[0];
				oValue = tokens[1];
				return true;
			}
			if (tokens.Length == 1)
			{
				oKey = tokens[0];
				oValue = tokens[0];
				return false;
			}
		}
		oKey = line;
		oValue = line;
		return false;
	}

	public static string ReadTextLine(BinaryReader inputFileReader)
	{
		StringBuilder line = new StringBuilder();
		char aChar = ' ';
		{
			while (true)
			{
				aChar = inputFileReader.ReadChar();
				if (aChar == '\0' || aChar == '\n')
				{
					break;
				}
				line.Append(aChar);
			}
		}
		if (line.Length > 0)
		{
			return line.ToString();
		}
		return null;
	}

	public static bool FilePathHasInvalidChars(string path)
	{
		bool ret = false;
		if (string.IsNullOrEmpty(path))
		{
			ret = true;
		}
		else
		{
			try
			{
				string fileName = Path.GetFileName(path);
				string fileDirectory = Path.GetDirectoryName(path);
			}
			catch (ArgumentException)
			{
				ret = true;
			}
			ret = path.IndexOfAny(Path.GetInvalidPathChars()) >= 0;
			if (!ret)
			{
				ret = path.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0;
			}
		}
		return ret;
	}

	public static string GetPathFileNameWithoutExtension(string pathFileName)
	{
		string GetPathFileNameWithoutExtension;
		try
		{
			GetPathFileNameWithoutExtension = Path.Combine(GetPath(pathFileName), Path.GetFileNameWithoutExtension(pathFileName));
		}
		catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
		{
			GetPathFileNameWithoutExtension = string.Empty;
		}
		return GetPathFileNameWithoutExtension;
	}

	public static string GetPath(string pathFileName)
	{
		string GetPath;
		try
		{
			pathFileName = GetNormalizedPathFileName(pathFileName);
			int length = pathFileName.LastIndexOf(Path.DirectorySeparatorChar);
			if (length < 1)
			{
				pathFileName = "";
			}
			else if (length > 0)
			{
				pathFileName = pathFileName.Substring(0, length);
			}
			if (pathFileName.Length == 2 && pathFileName[1] == ':')
			{
				pathFileName += Conversions.ToString(Path.DirectorySeparatorChar);
			}
			GetPath = pathFileName;
		}
		catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
		{
			GetPath = string.Empty;
		}
		return GetPath;
	}
	public static string GetCleanPathFileName(string givenPathFileName, bool returnFullPathFileName)
	{
		string cleanedPathGivenPathFileName = givenPathFileName;
		char[] invalidPathChars = Path.GetInvalidPathChars();
		foreach (char invalidChar in invalidPathChars)
		{
			cleanedPathGivenPathFileName = cleanedPathGivenPathFileName.Replace(Conversions.ToString(invalidChar), "");
		}
		if (returnFullPathFileName)
		{
			try
			{
				cleanedPathGivenPathFileName = Path.GetFullPath(cleanedPathGivenPathFileName);
			}
			catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
			{
				cleanedPathGivenPathFileName = cleanedPathGivenPathFileName.Replace(":", "");
			}
		}
		string cleanedGivenFileName = Path.GetFileName(cleanedPathGivenPathFileName);
		char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
		foreach (char invalidChar2 in invalidFileNameChars)
		{
			cleanedGivenFileName = cleanedGivenFileName.Replace(Conversions.ToString(invalidChar2), "");
		}
		string cleanedGivenPath = GetPath(cleanedPathGivenPathFileName);
		string cleanPathFileName = ((Operators.CompareString(cleanedGivenFileName, "", TextCompare: false) != 0) ? Path.Combine(cleanedGivenPath, cleanedGivenFileName) : cleanedPathGivenPathFileName);
		cleanPathFileName = cleanPathFileName.TrimEnd(Path.DirectorySeparatorChar);
		return cleanPathFileName.TrimEnd(Path.AltDirectorySeparatorChar);
	}
	public static string GetNormalizedPathFileName(string givenPathFileName)
	{
		string cleanPathFileName = givenPathFileName;
		if (Path.DirectorySeparatorChar != Path.AltDirectorySeparatorChar)
		{
			cleanPathFileName = givenPathFileName.Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
		}
		return cleanPathFileName;
	}

	public static string GetCleanFileNameWithoutExtension(string fileName)
	{
		string[] ReservedWords = new string[24]
		{
			"con", "prn", "aux", "nul", "com0", "com1", "com2", "com3", "com4", "com5",
			"com6", "com7", "com8", "com9", "lpt0", "lpt1", "lpt2", "lpt3", "lpt4", "lpt5",
			"lpt6", "lpt7", "lpt8", "lpt9"
		};
		string GetCleanFileNameWithoutExtension;
		try
		{
			string[] array = ReservedWords;
			foreach (string reservedWord in array)
			{
				if (Operators.CompareString(fileName.ToLower(), reservedWord, TextCompare: false) == 0)
				{
					fileName = "temp";
				}
			}
			GetCleanFileNameWithoutExtension = fileName;
		}
		catch (Exception ex) when (ex is not IOException and not OperationCanceledException and not OutOfMemoryException)
		{
			GetCleanFileNameWithoutExtension = string.Empty;
		}
		return GetCleanFileNameWithoutExtension;
	}
}
