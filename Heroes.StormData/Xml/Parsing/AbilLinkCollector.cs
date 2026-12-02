namespace Heroes.StormData.Xml.Parsing;

/// <summary>
/// Collects the ability links of the XML elements as they are parsed, in the order the game first sees them, and adds them to an <see cref="AbilLinkCache"/>.
/// </summary>
/// <remarks>
/// <para>
/// The game gives an ability link its index the first time it sees it while loading the XML data, in the order the files are loaded and the order within a file.
/// It is seen as the <c>id</c> of an ability element (e.g. <c>&lt;CAbilEffectTarget id="AlarakDiscordStrike"&gt;</c>), or as the value of a field
/// that is an ability link (e.g. <c>&lt;AbilArray Link="AlarakDiscordStrike" /&gt;</c>), whether or not the ability is defined.
/// The default element (the element with no <c>id</c>) of an ability class also takes an index.
/// </para>
/// <para>
/// A field of a <c>parent</c> that has a token (e.g. <c>&lt;Abil Link="##abil##" /&gt;</c>) is seen at each element that has that parent, with the element's token value.
/// </para>
/// <para>
/// A token that has no value (e.g. <c>&lt;?token id="abil" type="CAbilLink"?&gt;</c>) is kept as it is, so the ability link is the text of the token (e.g. <c>##abil##</c>).
/// The game sees that too: the core <c>CActorRange</c> <c>RangeAbil</c> has <c>&lt;Abil Link="##abil##" /&gt;</c> with no value for its token,
/// and <c>##abil##</c> takes the index between <c>move</c> and <c>attack</c>.
/// </para>
/// </remarks>
internal sealed class AbilLinkCollector
{
    // the number of times the tokens in the token values are replaced, for a token value that has another token
    private const int TokenValueDepth = 3;

    private readonly AbilLinkCache _abilLinkCache;

    // the caches of the data storages that are loaded before this one, the last one loaded first
    private readonly AbilLinkCache[] _earlierAbilLinkCaches;

    // of the current root element
    private readonly List<AbilLinkField> _fields = [];

    // the templates of the catalog of the current root element, of this cache first, then the earlier caches, null for a cache that has none in the catalog
    private readonly IReadOnlyDictionary<string, AbilLinkTemplate>?[] _catalogTemplates;

    private readonly List<AbilLinkTemplate> _templates = [];
    private readonly HashSet<string> _parentIds = new(StringComparer.Ordinal);
    private readonly HashSet<string> _tokenIds = new(StringComparer.Ordinal);
    private readonly List<AbilLinkField> _tokenFields = [];
    private readonly Dictionary<string, string> _catalogNameByElementName = new(StringComparer.Ordinal);

    // the current root element, and its tokens
    private StormXmlRawElement? _element;
    private IReadOnlyList<KeyValuePair<string, string>> _tokens = [];

    private Dictionary<string, string> _tokenValues = new(StringComparer.Ordinal);
    private Dictionary<string, string> _replacedTokenValues = new(StringComparer.Ordinal);
    private bool _hasTokenValues;

    /// <summary>
    /// Initializes a new instance of the <see cref="AbilLinkCollector"/> class.
    /// </summary>
    /// <param name="abilLinkCache">The cache to add the ability links to.</param>
    /// <param name="earlierAbilLinkCaches">The caches of the data storages that are loaded before this one, the last one loaded first. Their elements can be a <c>parent</c>.</param>
    public AbilLinkCollector(AbilLinkCache abilLinkCache, params AbilLinkCache[] earlierAbilLinkCaches)
    {
        _abilLinkCache = abilLinkCache;
        _earlierAbilLinkCaches = earlierAbilLinkCaches;
        _catalogTemplates = new IReadOnlyDictionary<string, AbilLinkTemplate>?[earlierAbilLinkCaches.Length + 1];
    }

    /// <summary>
    /// Adds the ability links of a root element (e.g. <c>&lt;CUnit id="HeroAlarak"&gt;</c>) to the <see cref="AbilLinkCache"/>.
    /// </summary>
    /// <param name="element">The root element, as it is in the XML. Its lists are not kept.</param>
    public void Collect(StormXmlRawElement element)
    {
        string elementName = element.Name;

        if (elementName.Equals(StormXmlConstants.ConstElementName, StringComparison.Ordinal))
            return;

        _fields.Clear();
        _element = element;
        _tokens = element.Tokens;

        string? id = null;
        string? parent = null;

        foreach (ref readonly StormXmlRawAttribute attribute in element.Attributes)
        {
            if (attribute.ParentElementName is null)
            {
                if (attribute.Name.Equals(StormXmlConstants.IdAttributeName, StringComparison.Ordinal))
                    id = attribute.Value;
                else if (attribute.Name.Equals(StormXmlConstants.ParentAttributeName, StringComparison.Ordinal))
                    parent = attribute.Value;

                AddRootAttribute(attribute.Name, attribute.Value);
            }
            else
            {
                AddAttribute(attribute.ParentElementName, attribute.ElementName, attribute.Name, attribute.Value);
            }
        }

        bool hasId = !string.IsNullOrEmpty(id);
        bool hasParent = !string.IsNullOrEmpty(parent);

        if (elementName.StartsWith(StormXmlConstants.AbilElementNamePrefix, StringComparison.Ordinal))
        {
            if (hasId)
                AddAbilLink(id!, StormXmlConstants.IdAttributeName);
            else
                _abilLinkCache.AddDefaultElement(elementName);
        }

        // most elements, nothing in it can be an ability link
        if (_fields.Count == 0 && _tokens.Count == 0 && !hasParent)
            return;

        string catalogName = GetCatalogName(elementName);

        SetCatalogTemplates(catalogName);

        _templates.Clear();

        if (hasParent)
            AddParentTemplates(parent!);

        _tokenIds.Clear();
        _hasTokenValues = false;

        if (_templates.Count > 0 || _tokens.Count > 0)
            SetTokenValues(id);

        // the fields of the parents first, then the fields of this element
        foreach (AbilLinkTemplate template in _templates)
        {
            foreach (AbilLinkField tokenField in template.TokenFields)
            {
                AddAbilLinkOfField(elementName, tokenField, ReplaceTokens(tokenField.Value));
            }
        }

        _tokenFields.Clear();

        foreach (AbilLinkField field in _fields)
        {
            // an attribute of the root element that is the value of a token, it is not a field
            if (field.ParentName is null && _tokenIds.Contains(field.Name))
                continue;

            if (field.Value.Contains(StormXmlConstants.TokenDelimiter, StringComparison.Ordinal))
            {
                // ##id## is always a token
                if (!_hasTokenValues)
                    SetTokenValues(id);

                _tokenFields.Add(field);

                AddAbilLinkOfField(elementName, field, ReplaceTokens(field.Value));
            }
            else
            {
                AddAbilLinkOfField(elementName, field, field.Value);
            }
        }

        if (hasId)
            SetTemplate(catalogName, id!, hasParent ? parent : null);
    }

    private static bool IsAbilLinkFieldName(string name) =>
        StormXmlConstants.AbilLinkFieldNames.Contains(name) || name.Equals(StormXmlConstants.LinkFieldName, StringComparison.Ordinal) || name.Equals(StormXmlConstants.ReferenceFieldName, StringComparison.Ordinal);

    // whether a field is an ability link, Link is one of many kinds of links so it depends on what it is in
    private static bool IsAbilLinkField(string elementName, AbilLinkField field)
    {
        if (!field.Name.Equals(StormXmlConstants.LinkFieldName, StringComparison.Ordinal))
            return StormXmlConstants.AbilLinkFieldNames.Contains(field.Name);

        return field.ParentName switch
        {
            StormXmlConstants.AbilArrayFieldName or StormXmlConstants.AbilFieldName => true,
            StormXmlConstants.CountFieldName => elementName.Equals(StormXmlConstants.RequirementCountAbilElementName, StringComparison.Ordinal),
            _ => elementName.Equals(StormXmlConstants.RequirementAllowAbilElementName, StringComparison.Ordinal),
        };
    }

    // an attribute of the root element
    private void AddRootAttribute(string name, string value)
    {
        if (IsAbilLinkFieldName(name))
            _fields.Add(new AbilLinkField(null, name, value));
    }

    // an attribute of an element inside the root element
    private void AddAttribute(string parentElementName, string elementName, string name, string value)
    {
        // <AbilLinkEnableArray value="X" /> is the field AbilLinkEnableArray, <AbilArray Link="X" /> is the field Link in AbilArray
        if (name.Equals(StormXmlConstants.ValueAttributeName, StringComparison.Ordinal))
        {
            if (IsAbilLinkFieldName(elementName))
                _fields.Add(new AbilLinkField(parentElementName, elementName, value));
        }
        else if (IsAbilLinkFieldName(name))
        {
            _fields.Add(new AbilLinkField(elementName, name, value));
        }
    }

    private void AddAbilLinkOfField(string elementName, AbilLinkField field, string value)
    {
        if (field.Name.Equals(StormXmlConstants.ReferenceFieldName, StringComparison.Ordinal))
        {
            // a catalog reference, Abil,<id>,<field> (e.g. Abil,AlarakDiscordStrike,Cost[0].Cooldown.TimeUse)
            if (value.StartsWith(StormXmlConstants.AbilReferencePrefix, StringComparison.Ordinal))
                AddAbilLink(value.AsSpan(StormXmlConstants.AbilReferencePrefix.Length), field.Name);
        }
        else if (IsAbilLinkField(elementName, field))
        {
            AddAbilLink(value, field.Name);
        }
    }

    private void AddAbilLink(ReadOnlySpan<char> value, string fieldName)
    {
        // an ability command is the ability link and its command (e.g. AlarakDiscordStrike,Execute)
        if (!fieldName.Equals(StormXmlConstants.SubmenuAbilStateFieldName, StringComparison.Ordinal))
        {
            int commandIndex = value.IndexOf(',');

            if (commandIndex >= 0)
                value = value[..commandIndex];
        }

        value = value.Trim();

        // no value
        if (value.IsEmpty)
            return;

        _abilLinkCache.AddId(value);
    }

    // replaces the tokens of an ability link field with their values, a token that has no value (an empty value) is kept as it is
    private string ReplaceTokens(string value) => StormXmlTokenReplacer.Replace(value, new NonEmptyTokenValueLookup(_tokenValues.GetAlternateLookup<ReadOnlySpan<char>>()));

    // the catalog of the element (e.g. Actor for CActorRange), the parent of an element is in the same catalog
    private string GetCatalogName(string elementName)
    {
        if (_catalogNameByElementName.TryGetValue(elementName, out string? catalogName))
            return catalogName;

        // without the type letter declaration
        if (elementName.Length < 2 || !ElementCatalogNames.TryGetCatalogName(elementName.AsSpan(1), out catalogName))
            catalogName = elementName;

        _catalogNameByElementName[elementName] = catalogName;

        return catalogName;
    }

    // looks up the templates of the catalog once for the element, so each template is then looked up by its id only
    private void SetCatalogTemplates(string catalogName)
    {
        _abilLinkCache.TryGetTemplates(catalogName, out _catalogTemplates[0]);

        for (int i = 0; i < _earlierAbilLinkCaches.Length; i++)
            _earlierAbilLinkCaches[i].TryGetTemplates(catalogName, out _catalogTemplates[i + 1]);
    }

    // the template in the catalog of the current root element, from this cache, or else the earlier caches
    private bool TryGetTemplate(string id, [NotNullWhen(true)] out AbilLinkTemplate? template)
    {
        foreach (IReadOnlyDictionary<string, AbilLinkTemplate>? templatesById in _catalogTemplates)
        {
            if (templatesById is not null && templatesById.TryGetValue(id, out template))
                return true;
        }

        template = null;
        return false;
    }

    // sets the templates of the parent, and its parents, the first parent last
    private void AddParentTemplates(string parent)
    {
        // most parents have no template
        if (!TryGetTemplate(parent, out AbilLinkTemplate? template))
            return;

        _templates.Add(template);

        // a parent of a parent can be the element again, so each one is only added once
        _parentIds.Clear();
        _parentIds.Add(parent);

        string? parentId = template.Parent;

        while (!string.IsNullOrEmpty(parentId) && _parentIds.Add(parentId) && TryGetTemplate(parentId, out template))
        {
            _templates.Add(template);
            parentId = template.Parent;
        }

        _templates.Reverse();
    }

    // sets the values of the tokens of this element, which are the default values of the tokens of its parents and itself, and its attributes that are a token
    private void SetTokenValues(string? id)
    {
        _hasTokenValues = true;

        _tokenIds.Clear();
        _tokenValues.Clear();

        foreach (AbilLinkTemplate template in _templates)
        {
            foreach (KeyValuePair<string, string> token in template.Tokens)
            {
                _tokenIds.Add(token.Key);
                _tokenValues[token.Key] = token.Value;
            }
        }

        for (int i = 0; i < _tokens.Count; i++)
        {
            KeyValuePair<string, string> token = _tokens[i];

            _tokenIds.Add(token.Key);
            _tokenValues[token.Key] = token.Value;
        }

        // the attributes of the root element are first
        foreach (ref readonly StormXmlRawAttribute attribute in _element!.Attributes)
        {
            if (attribute.ParentElementName is not null)
                break;

            if (_tokenIds.Contains(attribute.Name))
                _tokenValues[attribute.Name] = attribute.Value;
        }

        _tokenValues[StormXmlConstants.IdAttributeName] = id ?? string.Empty;

        // a token value can have another token (e.g. abil="##id##Cast")
        for (int i = 0; i < TokenValueDepth; i++)
        {
            bool hasToken = false;

            _replacedTokenValues.Clear();

            foreach (KeyValuePair<string, string> tokenValue in _tokenValues)
            {
                string replacedValue = StormXmlTokenReplacer.Replace(tokenValue.Value, _tokenValues);

                hasToken |= !ReferenceEquals(replacedValue, tokenValue.Value);

                _replacedTokenValues[tokenValue.Key] = replacedValue;
            }

            if (!hasToken)
                break;

            (_tokenValues, _replacedTokenValues) = (_replacedTokenValues, _tokenValues);
        }
    }

    // sets the template of this element for the elements that have it as their parent,
    // it is only kept if it, an earlier definition of it, or one of its parents, has something for them
    private void SetTemplate(string catalogName, string id, string? parent)
    {
        // a later definition of an element adds to the element (in this layer or an earlier one), the same way the element's definitions are merged,
        // and a parent it sets replaces the earlier one
        if (TryGetTemplate(id, out AbilLinkTemplate? template))
        {
            AbilLinkTemplate mergedTemplate = template.With(parent, [.. _tokens], [.. _tokenFields]);

            // unchanged, so the lookup already finds it
            if (!ReferenceEquals(mergedTemplate, template))
                _abilLinkCache.SetTemplate(catalogName, id, mergedTemplate);

            return;
        }

        if (_tokens.Count > 0 || _tokenFields.Count > 0 || _templates.Count > 0)
            _abilLinkCache.SetTemplate(catalogName, id, new AbilLinkTemplate(parent, [.. _tokens], [.. _tokenFields]));
    }

    // a token that has an empty value has no value, <?token id="abil" type="CAbilLink"?> has an empty value
    private readonly struct NonEmptyTokenValueLookup(Dictionary<string, string>.AlternateLookup<ReadOnlySpan<char>> tokenValues) : IStormXmlTokenValueLookup
    {
        public bool TryGetValue(ReadOnlySpan<char> name, [NotNullWhen(true)] out string? value) => tokenValues.TryGetValue(name, out value) && value.Length > 0;
    }
}
