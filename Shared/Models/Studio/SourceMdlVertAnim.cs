#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlVertAnim
{
	public ushort index;

	public byte speed;

	public byte side;

	private SourceFloat16bits[] theDelta;

	private SourceFloat16bits[] theNDelta;

	// C# has no syntax for parameterized property 'deltaUShort'.
	public ushort get_deltaUShort(int index)
	{
		return theDelta[index].the16BitValue;
	}

	public void set_deltaUShort(int index, ushort value)
	{
		theDelta[index].the16BitValue = value;
	}

	// C# has no syntax for parameterized property 'flDelta'.
	public SourceFloat16bits get_flDelta(int index)
	{
		return theDelta[index];
	}

	public void set_flDelta(int index, SourceFloat16bits value)
	{
		theDelta[index] = value;
	}

	// C# has no syntax for parameterized property 'nDeltaUShort'.
	public ushort get_nDeltaUShort(int index)
	{
		return theNDelta[index].the16BitValue;
	}

	public void set_nDeltaUShort(int index, ushort value)
	{
		theNDelta[index].the16BitValue = value;
	}

	// C# has no syntax for parameterized property 'flNDelta'.
	public SourceFloat16bits get_flNDelta(int index)
	{
		return theNDelta[index];
	}

	public void set_flNDelta(int index, SourceFloat16bits value)
	{
		theNDelta[index] = value;
	}

	public SourceMdlVertAnim()
	{
		theDelta = new SourceFloat16bits[3];
		theNDelta = new SourceFloat16bits[3];
		int x = 0;
		checked
		{
			do
			{
				theDelta[x] = new SourceFloat16bits();
				x++;
			}
			while (x <= 2);
			int x2 = 0;
			do
			{
				theNDelta[x2] = new SourceFloat16bits();
				x2++;
			}
			while (x2 <= 2);
		}
	}
}
