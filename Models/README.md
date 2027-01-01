# Studio model conversion

The C# readers and model structures in [Shared](../Shared/Models/Studio/) and the
conversion and writing code in `Studio/` are adapted from
[ZeqMacaw’s Crowbar 0.74](https://github.com/ZeqMacaw/Crowbar/tree/0d46f3b6a694b74453db407c72c12a9685d8eb1d/Crowbar/Core/GameModel)
under [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/).
Modified by the Pipewrench contributors and distributed under the same license.

The port retains Crowbar’s version-specific layout and reconstruction code.
`ModelHandler` groups GoldSrc companions and dispatches by the stored MDL version.
`SourceModel.cs` selects and checks dependencies and sends each output through
`AssetTask.Write`. QC generation allocates names used by the other writers, so
preview runs the QC writer against a null stream. `StudioDefaults` fixes the
fresh-install conversion options for this synchronous pipeline.
