using System.Globalization;

namespace Pipewrench.Assets.Studio;

// Crowbar 0.74, AppSettings: default reconstruction options.
internal static class StudioDefaults
{
    internal static readonly CultureInfo InternalCultureInfo = new("en-US", useUserOverride: false);
    internal static NumberFormatInfo InternalNumberFormat => InternalCultureInfo.NumberFormat;
    internal static bool DecompileBoneAnimationPlaceInSubfolderIsChecked => true;
    internal static bool DecompileDebugInfoFilesIsChecked => false;
    internal static bool DecompilePrefixFileNamesWithModelNameIsChecked => false;
    internal static bool DecompileQcIncludeDefineBoneLinesIsChecked => true;
    internal static bool DecompileQcOnlyChangedMaterialsInTextureGroupLinesIsChecked => true;
    internal static bool DecompileQcSkinFamilyOnSingleLineIsChecked => true;
    internal static bool DecompileQcUseMixedCaseForKeywordsIsChecked => false;
    internal static bool DecompileRemovePathFromSmdMaterialFileNamesIsChecked => true;
    internal static bool DecompileStricterFormatIsChecked => false;
    internal static bool DecompileUseNonValveUvConversionIsChecked => false;

    // Decompilation and filename allocation are synchronous for each model.
    [ThreadStatic] private static HashSet<string>? names;
    internal static HashSet<string> SmdFileNames => names ??= [];
}
