# Studio model conversion

The C# readers and model structures in [Studio](../Studio/) and the
conversion and writing code in `Studio/` are adapted from
[ZeqMacaw’s Crowbar 0.74](https://github.com/ZeqMacaw/Crowbar/tree/0d46f3b6a694b74453db407c72c12a9685d8eb1d/Crowbar/Core/GameModel)
under [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/).
Modified by the Pipewrench contributors and distributed under the same license.

The port retains Crowbar’s version-specific layout and reconstruction code.
`ModelHandler` groups GoldSrc companions. The [shared reader](../StudioReader.cs)
dispatches by MDL version, reads the model, and checks its dependencies.
`SourceModel.cs` binds the resulting data to the writers and sends each output through
`AssetTask.Write`. QC generation allocates names used by the other writers, so
preview runs the QC writer against a null stream. `StudioDefaults` fixes the
fresh-install conversion options for this synchronous pipeline.

[AssetOperations.Decompile](../../Assets/AssetOperations.cs) accepts a file or directory
and a separate output directory. It returns one item per grouped input, including
dependencies, planned names in a dry run, file counts and diagnostics. Cancellation
leaves published files in place and discards unpublished staging files.
The CLI formats those results separately. The viewer uses the reader directly.
