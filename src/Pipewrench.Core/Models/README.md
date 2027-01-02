# Studio model readers

The readers and data structures in `Studio/` and the reading order in `StudioReader.Main.cs` are adapted from
[ZeqMacaw’s Crowbar 0.74](https://github.com/ZeqMacaw/Crowbar/tree/0d46f3b6a694b74453db407c72c12a9685d8eb1d/Crowbar/Core/GameModel)
under [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/).
Pipewrench contributors ported the code to C# and separated reading from
[conversion and file generation](Decompilation/README.md) in the same library.
The shared reader now accepts seekable streams, checks model and companion
ranges, and resolves external IK rules relative to the animation descriptor's block.
The modified code is distributed under the same license.
