namespace Heroes.StormData.Cache.Elements;

/// <summary>
/// The definitions of an element in the base, map, and custom data storages, not merged.
/// <para>
/// Each one is the stored instance, so it must not be modified.
/// </para>
/// </summary>
internal readonly struct ElementLayers
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ElementLayers"/> struct.
    /// </summary>
    /// <param name="baseElement">The definition in the base data storage, or <see langword="null"/> if it has none.</param>
    /// <param name="mapElement">The definition in the map data storage, or <see langword="null"/> if it has none.</param>
    /// <param name="customElement">The definition in the custom data storage, or <see langword="null"/> if it has none.</param>
    public ElementLayers(StormXmlElement? baseElement, StormXmlElement? mapElement, StormXmlElement? customElement)
    {
        Base = baseElement;
        Map = mapElement;
        Custom = customElement;
    }

    /// <summary>
    /// Gets the definition in the base data storage, or <see langword="null"/> if it has none.
    /// </summary>
    public StormXmlElement? Base { get; }

    /// <summary>
    /// Gets the definition in the map data storage, or <see langword="null"/> if it has none.
    /// </summary>
    public StormXmlElement? Map { get; }

    /// <summary>
    /// Gets the definition in the custom data storage, or <see langword="null"/> if it has none.
    /// </summary>
    public StormXmlElement? Custom { get; }

    /// <summary>
    /// Merges the definitions, base, then map, then custom.
    /// </summary>
    /// <param name="isCopy">
    /// When this method returns, <see langword="true"/> if the returned element is a new copy (more than one data storage had it, so they were merged), which the caller can modify;
    /// <see langword="false"/> if it is the stored instance, which must not be modified.
    /// </param>
    /// <returns>The merged <see cref="StormXmlElement"/>, or <see langword="null"/> if none of the data storages have it.</returns>
    public StormXmlElement? Merge(out bool isCopy)
    {
        StormXmlElement? stormXmlElement = null;
        isCopy = false;

        LayerMerger.MergeInto(ref stormXmlElement, ref isCopy, Base);
        LayerMerger.MergeInto(ref stormXmlElement, ref isCopy, Map);
        LayerMerger.MergeInto(ref stormXmlElement, ref isCopy, Custom);

        return stormXmlElement;
    }

    /// <summary>
    /// Merges the definitions into the element's parent (or its default element): the first definition as its child, then each higher one as a later definition.
    /// <para>
    /// A higher data storage's definition is merged after the parent's values, so an <c>index</c> in it refers to the array with the inherited items,
    /// the same as a later definition in the same data storage.
    /// </para>
    /// </summary>
    /// <param name="parentElement">The parent, which must be a copy, as it is modified.</param>
    public void MergeAsChildInto(StormXmlElement parentElement)
    {
        bool isChildMerged = false;

        MergeLayerAsChildInto(parentElement, Base, ref isChildMerged);
        MergeLayerAsChildInto(parentElement, Map, ref isChildMerged);
        MergeLayerAsChildInto(parentElement, Custom, ref isChildMerged);
    }

    private static void MergeLayerAsChildInto(StormXmlElement parentElement, StormXmlElement? layerElement, ref bool isChildMerged)
    {
        if (layerElement is null)
            return;

        if (isChildMerged)
        {
            parentElement.Merge(layerElement);
        }
        else
        {
            parentElement.MergeChild(layerElement);
            isChildMerged = true;
        }
    }
}
