#nullable disable
namespace Pipewrench.Assets.Studio;

internal class SourceMdlEvent
{
	public double cycle;

	public int eventIndex;

	public int eventType;

	public char[] options;

	public int nameOffset;

	public string theName;

	public const int NEW_EVENT_STYLE = 1024;

	public SourceMdlEvent()
	{
		options = new char[64];
	}
}
