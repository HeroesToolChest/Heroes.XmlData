# Heroes Storm Data
[![Build](https://github.com/HeroesToolChest/Heroes.StormData/actions/workflows/build.yml/badge.svg?branch=main)](https://github.com/HeroesToolChest/Heroes.StormData/actions/workflows/build.yml)
[![Release](https://img.shields.io/github/release/HeroesToolChest/Heroes.StormData.svg)](https://github.com/HeroesToolChest/Heroes.StormData/releases/latest)
[![NuGet](https://img.shields.io/nuget/v/Heroes.StormData.svg)](https://www.nuget.org/packages/Heroes.StormData/)

Heroes Storm Data is a .NET library that loads the Heroes of the Storm game data (the `stormmods`, battleground `mapmods`, and gamestrings) and gives read access to it the way the game sees it.

The data can be loaded from a local Heroes of the Storm installation, from Blizzard's online servers, or from extracted files. CASC storage is read with [Heroes.TACTLib](https://github.com/HeroesToolChest/Heroes.TACTLib).

Once loaded, the `StormCatalog` provides:
- XML elements merged across the base, map, and custom layers, including their `parent` elements and default elements
- raw and parsed gamestrings, with their data references (`<d ref="..." />` and `<d const="..." />`) calculated from the loaded data
- per-level scaling values
- `.stormstyle` styles and constants
- layout and asset files
- ability link indexes, as used by a replay's game events

## Usage
```C#
using Heroes.LocaleText;
using Heroes.StormData;
using Heroes.StormData.CASC;
using Heroes.StormData.Xml.Elements;

CASCStorageConfig cascConfig = HeroesLoader.GetCASCConfig(@"C:\Program Files (x86)\Heroes of the Storm");

using CASCStorage cascStorage = HeroesLoader.OpenCASCStorage(cascConfig);

HeroesLoader heroesLoader = HeroesLoader.LoadWithCASC(cascStorage, new HeroesLoaderOptions
{
    GameStringsLocale = StormLocale.ENUS,
});

StormCatalog stormCatalog = heroesLoader.StormCatalog;

StormXmlElement abathur = stormCatalog.GetElement("Unit", "HeroAbathur");
double lifeMax = abathur.Members["LifeMax"].Value.GetDouble();

string name = stormCatalog.GetGameString("Unit/Name/HeroAbathur");
```

## Loading the source
A `HeroesLoader` is created from a CASC storage (a local installation or online), from extracted files, or with no source.

### Local installation
```C#
CASCStorageConfig cascConfig = HeroesLoader.GetCASCConfig(@"Path\to\Heroes of the Storm");

using CASCStorage cascStorage = HeroesLoader.OpenCASCStorage(cascConfig);

HeroesLoader heroesLoader = HeroesLoader.LoadWithCASC(cascStorage);
```

The path is the directory that has the `.build.info` file; it may be the live or the PTR installation. Set `cascConfig.DownloadMissingLocalFiles = true` to download any file missing from the installation (this needs an `HttpClient`).

### Online
```C#
CASCStorageConfig cascConfig = HeroesLoader.GetOnlineCASCConfig(isPtr: false);

// optional: keep the downloaded files, so they are read from disk the next time
cascConfig.CacheDirectory = Path.Combine(Environment.CurrentDirectory, "cdncache");

using HttpClient httpClient = new();
using CASCStorage cascStorage = await HeroesLoader.OpenCASCStorageAsync(cascConfig, httpClient);

HeroesLoader heroesLoader = HeroesLoader.LoadWithCASC(cascStorage);
```

Opening an online storage downloads about 150 MB, and loading the `stormmods`, gamestrings, and maps downloads more as the files are read. The cache directory is pruned when the storage is disposed, by `CacheMaxUnusedAge` (30 days by default) and `CacheMaxSize` (1 GiB by default).

The storage keeps using the `HttpClient`, so dispose of it only after the storage.

### Extracted files
```C#
// the mods directory of extracted data
HeroesLoader heroesLoader = HeroesLoader.LoadWithFile(@"Path\to\mods");
```

The files can be extracted with a tool such as [Heroes Data Parser](https://github.com/HeroesToolChest/HeroesDataParser). If the directory has an `hdp.info` file, its version and PTR flag are read into `HeroesVersion` and `IsPtr`.

On Linux and macOS, every directory and file under the `mods` directory must have a lowercase name.

### No source
`HeroesLoader.LoadWithEmpty()` creates a loader with no `stormmods` and no maps, for data that only comes from [custom mods](#custom-mods), such as in tests.

### Version and progress
The version of a CASC storage is known before it is opened:
```C#
string? version = await HeroesLoader.GetCASCVersionAsync(cascConfig, httpClient); // e.g. 2.57.1.98785
```

After loading, `heroesLoader.HeroesVersion` and `heroesLoader.IsPtr` give the version of the loaded data.

Opening a CASC storage reports its progress, one `ProgressStage` after another, to an optional `IProgress<ProgressInfo>`.
```C#
using TACTLib.Client;

Progress<ProgressInfo> progress = new(p => Console.WriteLine($"[{p.Stage}] {p.Message} {p.Percentage}%"));

using CASCStorage cascStorage = await HeroesLoader.OpenCASCStorageAsync(cascConfig, httpClient, progress, cancellationToken);
```

Set `cascConfig.LogFilePath` to write TACTLib's log to a file while the storage is open.

### Storage ownership
The caller owns the `CASCStorage`. A `HeroesLoader` only reads from it, so keep the storage open for as long as the loader is used, and dispose of it afterwards. More than one loader can share one storage.

## Loading the data
Without options, creating a loader loads nothing. The load methods load whatever they depend on themselves (such as the base `stormmods`), so they can be called in any order, and they do nothing when the requested data is already loaded.

```C#
// the base stormmods (core, heroes, heroesdata, and their dependencies)
heroesLoader.LoadStormMods();

// a battleground mapmod, by its enUS title
heroesLoader.LoadMapMod("Cursed Hollow");

// the gamestrings of a locale, enUS by default
heroesLoader.LoadGameStrings(StormLocale.ENUS);
```

`LoadMapMod` and `LoadGameStrings` can be called as many times as needed to switch between maps and locales. If gamestrings are loaded, loading a different map reloads them to include the map's. `UnloadMapMod()` removes the map's data, its gamestrings included, and leaves the base data and the locale as they are.

To change the map and the locale at once, use `Load` (or pass the options to `LoadWithCASC` or `LoadWithFile`), which reloads the gamestrings only once:
```C#
heroesLoader.Load(new HeroesLoaderOptions
{
    MapTitle = "Braxis Holdout",
    GameStringsLocale = StormLocale.KOKR,
});
```

A `null` option leaves that part as it is.

The loader's state is in `IsStormModsLoaded`, `LoadedMapTitle`, `IsStormMapModLoaded`, and `GameStringsLocale`.

### Maps
The maps come from the depot cache, which is loaded the first time a map is needed.

```C#
IReadOnlyList<string> mapTitles = heroesLoader.GetMapTitles();

bool exists = heroesLoader.StormMapExists("Alterac Pass");

// returns false, instead of throwing, if the map is not found
bool isLoaded = heroesLoader.TryLoadMapMod("Alterac Pass");

StormMap stormMap = heroesLoader.GetStormMap("Alterac Pass");
Console.WriteLine($"{stormMap.MapId} {stormMap.MapSize} {stormMap.NameByLocale[StormLocale.DEDE]}");

// the stormmods of the loaded map, in load order
IReadOnlyList<StormMapDependency> dependencies = heroesLoader.GetLoadedStormMapDependencies();
```

## Reading the data
All the loaded data is read through `heroesLoader.StormCatalog`. It is the same instance for the lifetime of the loader and always reflects what is currently loaded, so its results change as a map or gamestrings are loaded.

### XML elements
Elements are looked up by their catalog name (e.g. `Unit`, `Effect`, `Abil`) and `id`. The returned element is merged from every loaded layer (base, then map, then custom), its `parent` elements, and its default element, so inherited values are included.

```C#
StormXmlElement element = stormCatalog.GetElement("Unit", "HeroAbathur");

// a single value
double lifeMax = element.Members["LifeMax"].Value.GetDouble();
string? parent = element.Parent;

// a nested member: the Energy item of the Vital array in Cost
StormXmlElement abil = stormCatalog.GetElement("Abil", "AlarakDiscordStrike");
string energyCost = abil.Members["Cost"].ByMember["Vital"].ByIndex["Energy"].Value.GetString();

if (stormCatalog.TryGetElement("Effect", "GuldanHorrifyDamage", out StormXmlElement? effect))
{
    string amount = effect.Members["Amount"].Value.RawValue;
}

// every id in a catalog
IReadOnlyList<string> unitIds = stormCatalog.GetElementIds("Unit");

// catalog and element names
string catalogName = stormCatalog.GetCatalogName("CEffectDamage"); // Effect
IReadOnlyList<string> elementNames = stormCatalog.GetElementNames("Effect"); // CEffect, CEffectAbortChannelOrders, ... (sorted)

// the default element of an element name (the element with no id)
StormXmlElement defaultElement = stormCatalog.GetDefaultElement("CUnit");
```

`ElementExists` checks for an element without merging it. `StormFiles` on an element lists the files it was defined in.

Catalog names are case-insensitive; `id`s are case-sensitive.

### Gamestrings
```C#
// the raw gamestring, as written in the gamestrings.txt file
string raw = stormCatalog.GetGameString("Unit/Name/HeroAbathur");

// parsed: the data references are replaced with their values from the loaded data
GameStringText parsed = stormCatalog.GetParsedGameString("Button/Tooltip/AbathurSymbiote");

// for display text, write each level expression as just its value
parsed.IncludeLevelExpressionsInPlainText = false;
parsed.IncludeLevelExpressionsInPlainTextWithScaling = false;
parsed.IncludeLevelExpressionsInColoredText = false;

Console.WriteLine(parsed.PlainText);
Console.WriteLine(parsed.PlainTextWithScaling);
Console.WriteLine(parsed.ColoredText);

// any gamestring text can be parsed, from any source, in the loaded locale
GameStringText text = stormCatalog.ParseGameString(raw);

// all the loaded gamestrings, by id
IReadOnlyDictionary<string, string> gameStrings = stormCatalog.GetGameStrings();
```

`GameStringText` is from [Heroes.LocaleText](https://github.com/HeroesToolChest/Heroes.LocaleText). In a parsed gamestring, a value that changes with the hero's level is written as a level expression, `{{value:formula:precision}}`, followed by a scaling token in its own tag:

```
restores <c val="#TooltipNumbers">{{55:scaled(55.3,0.0400390625):0}}<c val="#ColorGray">~~0.04~~</c></c> Health per second
```

The value (`55`) is what the tooltip shows at level 0, and the scaling token (`~~0.04~~`) is how much the whole value changes from level 0 to level 1, as a fraction (`0.04` is 4%). The formula and precision are for working out the value at any level, as described in Heroes.LocaleText's [Calculating the Value at a Level](https://github.com/HeroesToolChest/Heroes.LocaleText#calculating-the-value-at-a-level). A value is only written as a level expression when its formula is known; otherwise the value is written on its own, before the scaling token.

Every `GameStringText` property keeps the level expressions by default. Each property has its own option to write just the value instead (see [Level Expressions](https://github.com/HeroesToolChest/Heroes.LocaleText#level-expressions)). Each call to `GetParsedGameString` or `ParseGameString` returns a new `GameStringText`, so setting its options doesn't affect any other.

To parse text of another locale, pass its locale (e.g. `ParseGameString(text, StormLocale.FRFR)`). The values are written in the locale's number format, and the scaling text (e.g. `(+4% per level)`) in its language. A level expression's formula and precision, and the scaling token, are always in the invariant culture, whatever the locale.

Pass `extractFontValues: true` to save the `val` values of the text's font style and constant tags in `FontStyleValues` and `FontConstantValues`.

The asset texts (from the `assets.txt` files) are read by id, as raw strings, with `GetAssetString` and `TryGetAssetString`.

### Level scaling
```C#
// the per-level scaling of a field, from a LevelScalingArray modification
StormNumber scaling = stormCatalog.GetScaling("Unit", "HeroMuradin", "LifeMax");

Console.WriteLine(scaling.Value);      // 0.04, as written in the data
Console.WriteLine(scaling.FixedValue); // 0.0400390625, as the game stores it
```

`FixedValue` is the scaling in a level expression's `scaled(base,scaling)`, e.g. the `0.0400390625` in `scaled(base,0.0400390625)`. When a data tag refers to just one field, such as `<d ref="Unit,HeroMuradin,LifeMax"/>`, its scaling token is the `Value` that `GetScaling` returns for that field, e.g. `~~0.04~~`.

### Styles
```C#
using Heroes.StormData.Xml.Elements.Style;

// <Constant name="ColorGray" val="a7a7a7" />
if (stormCatalog.TryGetStyleConstantValue("ColorGray", out string? color))
    Console.WriteLine(color);

StormXmlStyleElement style = stormCatalog.GetStyle("StandardTooltipHeader");
string textColor = style.Members["textcolor"].Value.RawValue;
```

### Layout and asset files
Layout paths are relative to the `base.stormdata` directory (they start with `ui`). Asset paths are relative to the `base.stormassets` directory (they start with `assets`), the same as they are written in the XML. Both are case-insensitive, and either `/` or `\` works.

```C#
StormFile layoutFile = stormCatalog.GetStormLayoutFile("ui/layout/ui/herotalenttreeselectionpanel.stormlayout");
StormFile assetFile = stormCatalog.GetAssetFile("assets/textures/storm_ui_icon_abathur_symbiote.dds");

using Stream stream = heroesLoader.GetFile(assetFile);
```

A `StormFile` may be an entry in an MPQ archive (`IsInMpqArchive`); `heroesLoader.GetFile` opens it either way.

### Ability links
A replay's game events refer to abilities by index (`m_abilLink`). The catalog gives the same indexes as the game, from the loaded data:

```C#
string abilId = stormCatalog.GetAbilLinkId(1234);
int abilLink = stormCatalog.GetAbilLink("AlarakDiscordStrike");

// every id, in index order (an index with no id is an empty string)
IReadOnlyList<string> abilLinkIds = stormCatalog.GetAbilLinkIds();
```

A map's ability links come after the base ones, so load the replay's map first.

## Files
The loader opens any file of its source, or an entry in an MPQ archive file (such as a map's `.s2ma` file). Paths are relative to the `mods` directory.

```C#
string filePath = @"heromods\alarak.stormmod\base.stormdata\gamedata.xml";

if (heroesLoader.TryGetFile(filePath, out Stream? stream))
{
    using (stream)
    {
        // ...
    }
}

string mapFilePath = stormMap.S2MAFilePath;
bool exists = heroesLoader.FileExists(mapFilePath, @"enus.stormdata\localizeddata\gamestrings.txt");
```

The caller disposes of the returned `Stream`.

## Custom mods
A `ManualModLoader` builds a `stormmod` from data given in code. It loads into the custom layer, which overrides the base and map layers, and stays loaded when a map or gamestrings are loaded.

> [!NOTE]
> The custom layer is mainly for testing. The game itself never loads it, so it is a way to give your code known data, or to override a few values of the real data, without changing any files. Together with `HeroesLoader.LoadWithEmpty()`, a test can run with no game data at all.

```C#
ManualModLoader customMod = new ManualModLoader("MyMod")
    .AddElements("""
        <CUnit id="HeroAbathur">
          <LifeMax value="1000" />
        </CUnit>
        """)
    .AddGameStrings(["Unit/Name/HeroAbathur=Custom Abathur"], StormLocale.ENUS);

heroesLoader.LoadCustomMod(customMod);

// later
heroesLoader.UnloadCustomMods();
```

A custom mod can also add style elements, asset texts, asset and layout file paths, and maps (`StormMap`).

## Threading and cancellation
- The load and unload methods, and the map methods (which may load the depot cache), must not be called at the same time as each other.
- The `StormCatalog` can be read from more than one thread, but not while the loader is loading or unloading. Load first, then read.
- The file methods (`FileExists`, `GetFile`, `TryGetFile`) only read from the source, so they can be called from more than one thread.
- The methods that may load from the source, and `OpenCASCStorageAsync`, take an optional `CancellationToken`. A canceled method throws an `OperationCanceledException`.
- If loading the base `stormmods` fails after it has started (a cancel included), they cannot be loaded again by that instance: create a new `HeroesLoader`.

## Developing
To build and compile the code, it is recommended to use the latest version of [Visual Studio 2026 or Visual Studio Code](https://visualstudio.microsoft.com/downloads/).

Another option is to use the dotnet CLI tools from the latest [.NET SDK](https://dotnet.microsoft.com/download).

[Heroes.TACTLib](https://github.com/HeroesToolChest/Heroes.TACTLib) is a git submodule, so clone the repository with its submodules:
```
git clone --recurse-submodules https://github.com/HeroesToolChest/Heroes.StormData.git
```

or, in an existing clone:
```
git submodule update --init
```

## License
[MIT license](https://github.com/HeroesToolChest/Heroes.StormData/blob/main/LICENSE)
