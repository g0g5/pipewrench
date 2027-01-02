#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class BitmapFile
{
	public uint theWidth;

	public uint theHeight;

	public List<byte> theData;

	public BitmapFile(uint width, uint height, List<byte> data)
	{
		theWidth = width;
		theHeight = height;
		theData = data;
	}

	public void Write(Stream outputFileStream)
	{
		checked
		{
			using var outputFileWriter = new BinaryWriter(outputFileStream, Encoding.ASCII, leaveOpen: true);
			uint alignedWidthUsedInFile = (uint)MathModule.AlignLong(theWidth, 4L);
			uint fileHeaderSize = 14u;
			uint infoHeaderSize = 40u;
			uint paletteSize = 1024u;
			uint dataSize = alignedWidthUsedInFile * theHeight;
			outputFileWriter.Write('B');
			outputFileWriter.Write('M');
			outputFileWriter.Write(fileHeaderSize + infoHeaderSize + paletteSize + dataSize);
			outputFileWriter.Write((ushort)0);
			outputFileWriter.Write((ushort)0);
			outputFileWriter.Write(fileHeaderSize + infoHeaderSize + paletteSize);
			outputFileWriter.Write(infoHeaderSize);
			outputFileWriter.Write(alignedWidthUsedInFile);
			outputFileWriter.Write(theHeight);
			outputFileWriter.Write((ushort)1);
			outputFileWriter.Write((ushort)8);
			outputFileWriter.Write(0u);
			outputFileWriter.Write(0u);
			outputFileWriter.Write(0u);
			outputFileWriter.Write(0u);
			outputFileWriter.Write(256u);
			outputFileWriter.Write(0u);
			int num = theData.Count - 768;
			int num2 = theData.Count - 1;
			for (int dataIndex = num; dataIndex <= num2; dataIndex += 3)
			{
				outputFileWriter.Write(theData[dataIndex + 2]);
				outputFileWriter.Write(theData[dataIndex + 1]);
				outputFileWriter.Write(theData[dataIndex]);
				outputFileWriter.Write((byte)0);
			}
			int startOfLastRowOffset = (int)(theData.Count - 768 - theWidth);
			int dataStoredIndex = startOfLastRowOffset;
			uint num3 = theHeight - 1;
			for (uint rowIndex = 0u; rowIndex <= num3; rowIndex++)
			{
				int num4 = dataStoredIndex;
				int num5 = (int)(dataStoredIndex + theWidth - 1);
				for (int i = num4; i <= num5; i++)
				{
					outputFileWriter.Write(theData[i]);
				}
				int num6 = (int)(dataStoredIndex + theWidth);
				int num7 = (int)(dataStoredIndex + alignedWidthUsedInFile - 1);
				for (int paddingIndex = num6; paddingIndex <= num7; paddingIndex++)
				{
					outputFileWriter.Write((byte)0);
				}
				dataStoredIndex -= (int)theWidth;
			}
		}
	}
}
