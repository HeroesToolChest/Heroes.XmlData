namespace Heroes.StormData.Xml.Elements;

/// <summary>
/// Represents a top level XML element.
/// </summary>
[DebuggerDisplay("{DebuggerDisplay,nq}")]
public class StormXmlElement
{
    private readonly StormXmlMember _stormXmlMembers;

    // the file of this element's own definition (the file of the first definition for a merged element)
    private readonly StormFile _stormFile;

    // the definitions (as parsed, never changed) merged into this element, in the order they were merged.
    // null if this element is a definition itself, as parsed and not merged into
    private List<StormXmlElement>? _definitions;

    private string? _id;

    internal StormXmlElement(StormXmlMember stormXmlMember, StormFile stormFile)
    {
        _stormXmlMembers = stormXmlMember;
        _stormFile = stormFile;

        Initialize(stormXmlMember);
        InitializeAttributes(stormXmlMember);
    }

    private protected StormXmlElement(StormXmlElement other)
    {
        _stormXmlMembers = other._stormXmlMembers.Clone();
        _stormFile = other._stormFile;

        // a copy is made to be merged into, so it starts with the definitions of the element it is copied from
        _definitions = other._definitions is null ? [other] : [.. other._definitions];

        _id = other._id;
        Parent = other.Parent;
        IsDefault = other.IsDefault;
        HasId = other.HasId;
        HasParent = other.HasParent;
        ElementName = other.ElementName;
        ElementNameWithDeclaration = other.ElementNameWithDeclaration;
        ElementType = other.ElementType;
    }

    /// <summary>
    /// Gets the members of the XML element.
    /// </summary>
    public StormXmlMember Members => _stormXmlMembers;

    /// <summary>
    /// Gets the value of the <c>id</c> attribute.
    /// </summary>
    public virtual string? Id => _id;

    /// <summary>
    /// Gets the value of the <c>parent</c> attribute.
    /// </summary>
    public string? Parent { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the <c>default</c> attribute is set to <c>1</c>.
    /// </summary>
    public bool IsDefault { get; private set; }

    /// <summary>
    /// Gets the name of the XML element (no type letter declaration).
    /// </summary>
    public string ElementName { get; private protected set; }

    /// <summary>
    /// Gets the name of the XML element (with type letter declaration, if available).
    /// </summary>
    public string ElementNameWithDeclaration { get; private protected set; }

    /// <summary>
    /// Gets the type of the XML element.
    /// </summary>
    public StormXmlElementType ElementType { get; private protected set; }

    /// <summary>
    /// Gets a value indicating whether the XML element has an <c>id</c> attribute.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Id))]
    public bool HasId { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the XML element has a <c>parent</c> attribute.
    /// </summary>
    [MemberNotNullWhen(true, nameof(Parent))]
    public bool HasParent { get; private set; }

    /// <summary>
    /// Gets a list of <see cref="StormFile"/>s that the element exists in, one for each of its definitions, in the order they were merged.
    /// <para>
    /// The list will contain more than one item if the element has been merged from multiple <see cref="StormXmlElement"/>s.
    /// </para>
    /// </summary>
    public IReadOnlyList<StormFile> StormFiles => _definitions is null ? [_stormFile] : [.. _definitions.Select(definition => definition._stormFile)];

    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    private string DebuggerDisplay
    {
        get
        {
            string id = HasId ? $", Id = \"{Id}\"" : string.Empty;
            string parent = HasParent ? $", Parent = \"{Parent}\"" : string.Empty;

            return $"{{{ElementName}{id}{parent}, Members = {_stormXmlMembers.Count}}}";
        }
    }

    /// <summary>
    /// Merges a later definition of the same element (from a later file or <c>stormmod</c>, or a higher data storage layer) into this instance.
    /// If <paramref name="other"/> was merged from more than one definition, each of them is merged in order, as in the game.
    /// <para>
    /// The <c>id</c>, <c>parent</c>, and <c>default</c> attributes that <paramref name="other"/> does not have keep their current values,
    /// so an override that leaves out the <c>parent</c> attribute keeps the element's parent.
    /// </para>
    /// </summary>
    /// <param name="other">The later definition of the element to merge into the current instance.</param>
    internal void Merge(StormXmlElement other)
    {
        MergeDefinitions(other, isChild: false);
    }

    /// <summary>
    /// Merges a child element into this instance, which is its parent (or its default element), so the child's values override the inherited ones.
    /// If <paramref name="child"/> was merged from more than one definition, its first definition is merged as the child, then each of the others in order as a later definition,
    /// so an <c>index</c> in a later definition refers to the array with the inherited items (as in the game).
    /// <para>
    /// Unlike <see cref="Merge(StormXmlElement)"/>, the <c>id</c>, <c>parent</c>, and <c>default</c> attributes are the child's,
    /// as they are not inherited (a child of a <c>default="1"</c> element is not a default element itself).
    /// </para>
    /// </summary>
    /// <param name="child">The child element to merge into the current instance.</param>
    internal void MergeChild(StormXmlElement child)
    {
        MergeDefinitions(child, isChild: true);
    }

    /// <summary>
    /// Creates a deep copy of the current StormXmlElement.
    /// </summary>
    /// <returns>A new <see cref="StormXmlElement"/> instance that is a copy of the current element.</returns>
    internal virtual StormXmlElement Clone() => new(this);

    [MemberNotNull(nameof(ElementName))]
    [MemberNotNull(nameof(ElementNameWithDeclaration))]
    private protected virtual void Initialize(StormXmlMember stormXmlMember)
    {
        ElementName = stormXmlMember.Name[1..];
        ElementNameWithDeclaration = stormXmlMember.Name;

        if (stormXmlMember.Name.StartsWith('C'))
            ElementType = StormXmlElementType.Class;
        else if (stormXmlMember.Name.StartsWith('S'))
            ElementType = StormXmlElementType.Struct;
        else if (stormXmlMember.Name.StartsWith('E'))
            ElementType = StormXmlElementType.Enum;
        else
            ElementType = StormXmlElementType.Unknown;
    }

    // merges the definitions of the other element one by one, rather than its members merged from them, as an index in a later definition refers to the items
    // of what it is merged into (e.g. the parent's items), not only to the items of the definitions before it
    private void MergeDefinitions(StormXmlElement other, bool isChild)
    {
        if (ReferenceEquals(this, other))
            return;

        // this element is about to change, so its own definition is kept as a copy first
        if (_definitions is null)
        {
            StormXmlElement definition = Clone();
            definition._definitions = null;

            _definitions = [definition];
        }

        if (other._definitions is null)
        {
            MergeDefinition(other, isChild);
            _definitions.Add(other);
            return;
        }

        for (int i = 0; i < other._definitions.Count; i++)
        {
            MergeDefinition(other._definitions[i], isChild && i == 0);
            _definitions.Add(other._definitions[i]);
        }
    }

    private void MergeDefinition(StormXmlElement other, bool isChild)
    {
        string? previousParent = Parent;

        // a non-default element is where ##id## is filled in, so the values a child inherits from it keep its id (e.g. Button/Tooltip/SummonMount
        // from <CButton default="1"> for a child of SummonMount), and only the child's own values use the child's id
        if (isChild && HasId && !IsDefault)
            _stormXmlMembers.FixIdTokens(Id);

        _stormXmlMembers.Merge(other._stormXmlMembers);

        // the id, parent, and default attributes are not inherited, so the members keep only the child's.
        // otherwise a later definition merged into this one would read them back (e.g. default="1" of the default element the child was merged into)
        if (isChild)
        {
            RemoveMemberNotIn(other, StormXmlConstants.IdAttributeName);
            RemoveMemberNotIn(other, StormXmlConstants.ParentAttributeName);
            RemoveMemberNotIn(other, StormXmlConstants.DefaultAttributeName);
        }

        Initialize(other._stormXmlMembers);

        // the merged members keep an attribute that the later definition leaves out, while a child's attributes replace its parent's
        InitializeAttributes(isChild ? other._stormXmlMembers : _stormXmlMembers);

        // If the merging element's parent equals its own id (case-sensitive),
        // it is a self-referential parent and should be ignored; preserve the current element's parent.
        if (other.HasParent && other.HasId && string.Equals(other.Parent, other.Id, StringComparison.Ordinal))
        {
            Parent = previousParent;
            HasParent = !string.IsNullOrWhiteSpace(Parent);

            if (previousParent is not null)
                _stormXmlMembers.Add(StormXmlConstants.ParentAttributeName, previousParent, _stormXmlMembers);
            else
                _stormXmlMembers.Remove(StormXmlConstants.ParentAttributeName);

            // a self-referential parent makes it a child of its earlier definition, so it does not inherit default="1" from it
            // (e.g. <CLootChest default="1" id="X"> followed by <CLootChest id="X" parent="X"> is a non-default element)
            if (!other._stormXmlMembers.ContainsMember(StormXmlConstants.DefaultAttributeName))
            {
                _stormXmlMembers.Remove(StormXmlConstants.DefaultAttributeName);
                IsDefault = false;
            }
        }
    }

    private void RemoveMemberNotIn(StormXmlElement other, string name)
    {
        if (!other._stormXmlMembers.ContainsMember(name))
            _stormXmlMembers.Remove(name);
    }

    private void InitializeAttributes(StormXmlMember stormXmlMember)
    {
        _id = stormXmlMember.TryGetMember(StormXmlConstants.IdAttributeName, out StormXmlArray? idProperty) ? idProperty.Value : null;
        Parent = stormXmlMember.TryGetMember(StormXmlConstants.ParentAttributeName, out StormXmlArray? parentProperty) ? parentProperty.Value : null;
        IsDefault = stormXmlMember.TryGetMember(StormXmlConstants.DefaultAttributeName, out StormXmlArray? defaultProperty) && defaultProperty.Value.HasValue && defaultProperty.Value == "1";

        HasId = !string.IsNullOrWhiteSpace(Id);
        HasParent = !string.IsNullOrWhiteSpace(Parent);
    }
}
