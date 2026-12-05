using System.Runtime.InteropServices;

namespace Heroes.StormData.Cache.Elements.AbilLinks;

/// <summary>
/// Represents a cache of the ability links of a data storage, in the order they were first seen while its XML files were loaded.
/// <para>
/// It also has the <see cref="AbilLinkTemplate"/>s of the elements of the data storage that <see cref="AbilLinkCollector"/> uses for the elements that have them as their <c>parent</c>,
/// including the elements of later data storages.
/// </para>
/// </summary>
internal sealed class AbilLinkCache
{
    private readonly List<AbilLinkEntry> _entries = [];

    // case-sensitive for ids
    private readonly HashSet<string>.AlternateLookup<ReadOnlySpan<char>> _ids = new HashSet<string>(StringComparer.Ordinal).GetAlternateLookup<ReadOnlySpan<char>>();
    private readonly HashSet<string> _defaultElementNames = new(StringComparer.Ordinal);

    // by catalog then id, with string keys so the faster non-randomized string hashing is used, a tuple key uses the randomized one
    private readonly Dictionary<string, Dictionary<string, AbilLinkTemplate>> _templatesByIdByCatalog = new(StringComparer.Ordinal);

    /// <summary>
    /// Gets the entries in the order they were first seen. An entry is only in here once.
    /// </summary>
    public IReadOnlyList<AbilLinkEntry> Entries => _entries;

    /// <summary>
    /// Gets a number that changes whenever the <see cref="Entries"/> change.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>
    /// Adds the <c>id</c> of an ability, if it was not already added and is not empty.
    /// </summary>
    /// <param name="id">The <c>id</c> of the ability. This is case-sensitive.</param>
    public void AddId(ReadOnlySpan<char> id)
    {
        // an empty id is how an index with no id (a default element) is stored, so it is never an id
        if (id.IsEmpty || !_ids.Add(id))
            return;

        _ids.TryGetValue(id, out string? value);

        _entries.Add(new AbilLinkEntry(value!, false));
        Version++;
    }

    /// <summary>
    /// Adds the default element (the element with no <c>id</c>) of an ability class, if it was not already added.
    /// </summary>
    /// <param name="elementName">The name of the element (e.g. <c>CAbilEffectTarget</c>). This is case-sensitive.</param>
    public void AddDefaultElement(string elementName)
    {
        if (!_defaultElementNames.Add(elementName))
            return;

        _entries.Add(new AbilLinkEntry(elementName, true));
        Version++;
    }

    /// <summary>
    /// Tries to get the template of an element.
    /// </summary>
    /// <param name="catalogName">The catalog name of the element (e.g. <c>Actor</c>), in the casing the game data uses. This is case-sensitive.</param>
    /// <param name="id">The <c>id</c> of the element. This is case-sensitive.</param>
    /// <param name="template">When this method returns, contains the template, if found; otherwise, <see langword="null"/>.</param>
    /// <returns><see langword="true"/> if the element has a template; otherwise, <see langword="false"/>.</returns>
    public bool TryGetTemplate(string catalogName, string id, [NotNullWhen(true)] out AbilLinkTemplate? template)
    {
        if (_templatesByIdByCatalog.TryGetValue(catalogName, out Dictionary<string, AbilLinkTemplate>? templatesById))
            return templatesById.TryGetValue(id, out template);

        template = null;
        return false;
    }

    /// <summary>
    /// Tries to get the templates of the elements of a catalog, for looking up the templates of more than one element of that catalog.
    /// </summary>
    /// <param name="catalogName">The catalog name (e.g. <c>Actor</c>), in the casing the game data uses. This is case-sensitive.</param>
    /// <param name="templatesById">When this method returns, contains the templates of the catalog by the <c>id</c> of their element (case-sensitive), if the catalog has any; otherwise, <see langword="null"/>.
    /// It is not a copy, so it changes when a template of the catalog is set.</param>
    /// <returns><see langword="true"/> if the catalog has templates; otherwise, <see langword="false"/>.</returns>
    public bool TryGetTemplates(string catalogName, [NotNullWhen(true)] out IReadOnlyDictionary<string, AbilLinkTemplate>? templatesById)
    {
        if (_templatesByIdByCatalog.TryGetValue(catalogName, out Dictionary<string, AbilLinkTemplate>? templates))
        {
            templatesById = templates;
            return true;
        }

        templatesById = null;
        return false;
    }

    /// <summary>
    /// Sets the template of an element, replacing the one it has. This does not change the <see cref="Entries"/> or the <see cref="Version"/>.
    /// </summary>
    /// <param name="catalogName">The catalog name of the element (e.g. <c>Actor</c>), in the casing the game data uses. This is case-sensitive.</param>
    /// <param name="id">The <c>id</c> of the element. This is case-sensitive.</param>
    /// <param name="template">The template.</param>
    public void SetTemplate(string catalogName, string id, AbilLinkTemplate template)
    {
        ref Dictionary<string, AbilLinkTemplate>? templatesById = ref CollectionsMarshal.GetValueRefOrAddDefault(_templatesByIdByCatalog, catalogName, out _);

        templatesById ??= new Dictionary<string, AbilLinkTemplate>(StringComparer.Ordinal);
        templatesById[id] = template;
    }

    /// <summary>
    /// Removes all the entries and templates.
    /// </summary>
    public void Clear()
    {
        _entries.Clear();
        _ids.Set.Clear();
        _defaultElementNames.Clear();
        _templatesByIdByCatalog.Clear();

        // the version only goes up (never reset), so the sum across the data storages can't land on an earlier value.
        Version++;
    }
}
