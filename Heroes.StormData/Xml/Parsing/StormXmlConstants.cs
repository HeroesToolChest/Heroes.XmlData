using System.Collections.Frozen;
using System.Collections.Immutable;

namespace Heroes.StormData.Xml.Parsing;

internal sealed class StormXmlConstants
{
    public const string IdAttributeName = "id";
    public const string ParentAttributeName = "parent";
    public const string DefaultAttributeName = "default";
    public const string IndexAttributeName = "index";
    public const string ValueAttributeName = "value";
    public const string RemovedAttributeName = "removed";
    public const string ConstElementName = "const";
    public const string TokenInstructionName = "token";
    public const string TokenTypeAttributeName = "type";
    public const string UnitNameAttributeName = "unitName";
    public const string TokenDelimiter = "##";

    // ability links
    public const string AbilElementNamePrefix = "CAbil";
    public const string AbilReferencePrefix = "Abil,";
    public const string LinkFieldName = "Link";
    public const string ReferenceFieldName = "Reference";
    public const string AbilFieldName = "Abil";
    public const string AbilArrayFieldName = "AbilArray";
    public const string CountFieldName = "Count";
    public const string RequirementCountAbilElementName = "CRequirementCountAbil";
    public const string RequirementAllowAbilElementName = "CRequirementAllowAbil";
    public const string SubmenuAbilStateFieldName = "SubmenuAbilState";

    // .stormstyle files
    public const string StyleConstantElementName = "Constant";
    public const string StyleElementName = "Style";
    public const string NameAttributeName = "name";
    public const string ValAttributeName = "val";
    public const string TemplateAttributeName = "template";

    // catalogs
    public const string RequirementCatalogName = "Requirement";
    public const string RequirementNodeCatalogName = "RequirementNode";

    // the catalogs of the game data (the <name>data.xml files), with the casing their class elements use
    public static readonly ImmutableArray<string> CatalogNames =
    [
        "Abil", "Accumulator", "Achievement", "AchievementTerm", "Actor", "ActorSupport", "Alert", "Announcement", "AnnouncerPack", "Armor", "AttachMethod",
        "Banner", "Beam", "Behavior", "Boost", "Bundle", "Button", "Camera", "Character", "Cliff", "CliffMesh", "CollectionCategory", "ColorSpec", "ColorStyle",
        "Config", "Conversation", "ConversationState", "Cursor", "DSP", "Effect", "Emoticon", "EmoticonPack", "Error", "Footprint", "FoW", "Game", "GameQuestUI",
        "GameUI", "GemPack", "Goal", "Hero", "HeroMastery", "HeroRole", "Item", "ItemClass", "ItemContainer", "Kinetic", "LensFlareSet", "Light", "LootChest",
        "Map", "Model", "Mount", "Mover", "PhysicsMaterial", "Ping", "PortraitPack", "Preload", "ProductSet", "Race", RequirementCatalogName, RequirementNodeCatalogName,
        "Reverb", "Reward", "ScoreResult", "ScoreValue", "ShardBundle", "Shape", "Skin", "Sound", "SoundExclusivity", "SoundMixSnapshot", "Soundtrack", "Spray",
        "Stat", "Talent", "TalentProfile", "TargetSort", "Terrain", "TerrainObject", "TerrainTex", "Texture", "TextureSheet", "Tile", "Trophy", "Turret",
        "TypeDescription", "Unit", "Upgrade", "User", "Validator", "VODefinition", "VoiceLine", "VoiceOver", "VOSound", "Water", "Weapon",
    ];

    // elements that are arrays that don't have the "array" suffix in their name, in every element (they are lists wherever they are written,
    // so a repeated element or one with no index adds an item rather than replacing the earlier one)
    public static readonly FrozenSet<string> ElementArrays = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "AchievementTags",
        "Adaptions",
        "Aliases",
        "AltSoundtrack",
        "AnimAliases",
        "AnimBrackets",
        "Aspects",
        "AtMaxEvents",
        "AtMinEvents",
        "AttachProps",
        "BlendTextures",
        "BodySquibs",
        "BounceData",
        "Buttons",
        "CameraMarginAspectAdjust",
        "CameraShakeAmplitudes",
        "CameraShakeFrequencies",
        "CardLayouts",
        "CatalogModifications",
        "Children",
        "Classes",
        "CliffSets",
        "Comments",
        "ConditionalEvents",
        "Conditions",
        "CreepHeightClasses",
        "CreepRates",
        "CursorEffect",
        "CustomColors",
        "DeathCustomData",
        "DeathCustomPriorityList",
        "DeathCustoms",
        "DecreaseEvents",
        "DefaultCategories",
        "DefaultVariants",
        "DeltaEvents",
        "Deltas",
        "DisplayModel",
        "Do",
        "DupeFadeIn",
        "DupeFadeOut",
        "DupeThresholdPoints",
        "DurationOverride",
        "EventDataFootprint",
        "EventDataSound",
        "Events",
        "ExcludedVODefinitions",
        "ExternalAngle",
        "FacialAnims",
        "Fields",
        "FilterResults",
        "Flags",
        "Flare",
        "FogFadeIn",
        "FogFadeOut",
        "GameCategories",
        "Groups",
        "HeaderTable",
        "HeightCodes",
        "HeightTests",
        "HelpControlCategories",
        "HelpControls",
        "HelpGameMechanics",
        "HostedAttaches",
        "ImpactPhysics",
        "IncreaseEvents",
        "Indices",
        "Instances",
        "InterruptFade",
        "Jumps",
        "Keys",
        "Layers",
        "LayoutButtons",
        "Lines",
        "ListenerAngleRolloff",
        "ListenerDistanceRolloff",
        "LoadingBars",
        "LoadingScreenHelp",
        "LookAtTypes",
        "Macros",
        "MaxFadeOut",
        "MinimapRenderPriorityList",
        "ModelAspectSets",
        "ModelGroups",
        "ModelMacroRun",
        "ModelMaterialPriorityList",
        "ModelOverrides",
        "Models",
        "Modes",
        "Modifications",
        "MotionPhases",
        "Movers",
        "MuteFadeIn",
        "MuteFadeOut",
        "ObjectGroupData",
        "OffsetFadeIn",
        "OffsetFadeInLocalAlly",
        "OffsetFadeInNonLocal",
        "OffsetFadeOut",
        "OffsetShiftIn",
        "OffsetShiftOut",
        "On",
        "OnResponse",
        "Overlays",
        "PeriodicDisplayEffect",
        "PhysicsImpacts",
        "Preload",
        "QuestComponents",
        "Remove",
        "RequiredAnims",
        "RequiredVODefinitions",
        "ReverbRolloffPoints",
        "Rewards",
        "RewardTable",
        "RoleScoreValueOverride",
        "RolesMultiClass",
        "RootItems",
        "SlaveLayers",
        "Slots",
        "SoundQuality",
        "SpawnOffset",
        "SubjectResponses",
        "SuppressGroups",
        "SustainFade",
        "SyncPoints",
        "Targets",
        "TeamColors",
        "TerminateEvents",
        "TexSets",
        "TextureDeclares",
        "TextureSwap",
        "ThresholdPoints",
        "TooltipAppender",
        "TriggerLibs",
        "Validators",
        "ValueTable",
        "Variations",
        "VolumeRolloffFadeIn",
        "VolumeRolloffFadeOut",
        "VolumeRolloffLocalAllyPoints",
        "VolumeRolloffNonLocalPoints",
        "VolumeRolloffPoints",
        "ZoomTable",
        "ZoomTableObserver",
    }
    .ToFrozenSet();

    // elements that are arrays only inside the given root element types (at any depth), e.g. Cost is an array in CEffectModifyUnit but not in CAbil elements,
    // and the Int, Fixed, GameLink, Unit, String and Text values of CUser Instances (a value for each field)
    public static readonly FrozenDictionary<string, FrozenSet<string>> ElementArraysByRootElementType = CreateNameSets(new Dictionary<string, string[]>
    {
        { "Cost", ["CEffectModifyUnit"] },
        { "Fixed", ["CUser"] },
        { "GameLink", ["CUser"] },
        { "Int", ["CUser"] },
        { "Offsets", ["CBehaviorPathingTypeProbes"] },
        { "String", ["CUser"] },
        { "Text", ["CUser"] },
        { "Unit", ["CUser"] },
    });

    // elements that are arrays only inside the given parent elements, e.g. Image is an array in GroupIcon and Wireframe (an image for each team or view)
    // but a single element directly in CModel or CEmoticon elements, and Rows is an array in CFootprint Layers but a single value in CTextureSheet elements.
    // Sets (the characters used in those Rows) is a generic name, so it is kept to Layers as well
    public static readonly FrozenDictionary<string, FrozenSet<string>> ElementArraysByParentElement = CreateNameSets(new Dictionary<string, string[]>
    {
        { "Anim", ["ModelOverrides"] },
        { "Image", ["GroupIcon", "Wireframe"] },
        { "Model", ["ModelOverrides"] },
        { "Rows", ["Layers"] },
        { "Sets", ["Layers"] },
        { "Start", ["LookAtTypes", "Types"] },
        { "Stop", ["LookAtTypes", "Types"] },
        { "Tags", ["Groups", "Lines"] },
        { "Transition", ["ModelOverrides"] },

        // a root element's direct children have the root element's name as their parent, so this is the Weapon items of CEffectModifyUnit,
        // not the Weapon value element inside each of them
        { "Weapon", ["CEffectModifyUnit"] },
    });

    // elements whose index attribute is a value rather than an array index, only inside the given root element types,
    // e.g. <Image Index="5" Width="29" /> in CEmoticon elements is a single element, not item 5 of an array
    public static readonly FrozenDictionary<string, FrozenSet<string>> NonIndexElementsByRootElementType = CreateNameSets(new Dictionary<string, string[]>
    {
        { "Image", ["CEmoticon"] },
        { "RewardIcon", ["CTypeDescription"] },
    });

    // the fields that are an ability link (or an ability command, which starts with the ability link) in every element
    public static readonly FrozenSet<string> AbilLinkFieldNames = new HashSet<string>(StringComparer.Ordinal)
    {
        AbilFieldName,
        "AbilCmd",
        "AbilCommandArray",
        "Ability",
        "AbilLink",
        "AbilLinkDisableArray",
        "AbilLinkEnableArray",
        "BuildMorphAbil",
        "CaptureAbility",
        "CooldownDisplay",
        "FinishCommand",
        "IdleCommand",
        "MagazineAbil",
        "ModifyAbil",
        "ParentAbil",
        "QueryAbilCmd",
        "SelectAbilCmd",
        SubmenuAbilStateFieldName,
        "TauntAbil",
        "UnlinkMorphAbil",
    }
    .ToFrozenSet(StringComparer.Ordinal);

    // attribute names that StormXmlMember reads back from its members; a token with one of these ids would overwrite the real attribute
    public static readonly FrozenSet<string> ReservedTokenIds = new HashSet<string>(StringComparer.Ordinal)
    {
        IdAttributeName,
        ParentAttributeName,
        DefaultAttributeName,
        ValueAttributeName,
    }
    .ToFrozenSet();

    // an element name to the names (of root element types or parent elements) it applies in, all compared ignoring case
    private static FrozenDictionary<string, FrozenSet<string>> CreateNameSets(Dictionary<string, string[]> namesByElementName)
    {
        return namesByElementName.ToFrozenDictionary(x => x.Key, x => x.Value.ToFrozenSet(StringComparer.OrdinalIgnoreCase), StringComparer.OrdinalIgnoreCase);
    }
}
