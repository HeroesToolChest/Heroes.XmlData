using System.Runtime.InteropServices;

namespace Heroes.StormData.Xml.Elements;

/// <summary>
/// Represents a root XML element (e.g. <c>&lt;CUnit id="HeroAlarak"&gt;</c>) as it is in the XML: its attributes, and the attributes of the elements in it, in document order,
/// and its tokens. Values are kept as-is; <c>@</c> asset texts and <c>$</c> constants are not resolved, and nothing is merged.
/// </summary>
/// <remarks>
/// A <see cref="StormXmlElement"/> cannot be used for this, because it keeps its members by name, merges a repeated member, and resolves its values.
/// One instance is used for each root element in turn, across files, so its lists must not be kept after the next root element is started.
/// </remarks>
internal sealed class StormXmlRawElement
{
    private readonly List<StormXmlRawAttribute> _attributes = [];
    private readonly List<KeyValuePair<string, string>> _tokens = [];

    /// <summary>
    /// Gets the name of the root element (e.g. <c>CUnit</c>).
    /// </summary>
    public string Name { get; private set; } = string.Empty;

    /// <summary>
    /// Gets the attributes of the root element and of the elements in it, in document order. The attributes of the root element are first.
    /// <para>
    /// The span is only valid until the next attribute is added or the next root element is started.
    /// </para>
    /// </summary>
    public ReadOnlySpan<StormXmlRawAttribute> Attributes => CollectionsMarshal.AsSpan(_attributes);

    /// <summary>
    /// Gets the tokens of the root element (e.g. <c>&lt;?token id="abil" type="CAbilLink"?&gt;</c>), each as its <c>id</c> and default value, in document order.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> Tokens => _tokens;

    /// <summary>
    /// Starts a root element, which clears the attributes and tokens of the previous one.
    /// </summary>
    /// <param name="name">The name of the root element.</param>
    public void Begin(string name)
    {
        Name = name;

        _attributes.Clear();
        _tokens.Clear();
    }

    /// <summary>
    /// Adds an attribute.
    /// </summary>
    /// <param name="parentElementName">The name of the element that <paramref name="elementName"/> is in, or <see langword="null"/> if the attribute is on the root element.</param>
    /// <param name="elementName">The name of the element the attribute is on.</param>
    /// <param name="name">The name of the attribute.</param>
    /// <param name="value">The value of the attribute, as it is in the XML.</param>
    public void AddAttribute(string? parentElementName, string elementName, string name, string value)
    {
        _attributes.Add(new StormXmlRawAttribute(parentElementName, elementName, name, value));
    }

    /// <summary>
    /// Adds a token.
    /// </summary>
    /// <param name="id">The <c>id</c> of the token.</param>
    /// <param name="value">The default value of the token.</param>
    public void AddToken(string id, string value)
    {
        _tokens.Add(new KeyValuePair<string, string>(id, value));
    }
}
