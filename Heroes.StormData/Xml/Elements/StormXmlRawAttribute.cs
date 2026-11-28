namespace Heroes.StormData.Xml.Elements;

/// <summary>
/// Represents an attribute of a <see cref="StormXmlRawElement"/>, as it is in the XML.
/// </summary>
/// <param name="ParentElementName">The name of the element that <paramref name="ElementName"/> is in, or <see langword="null"/> if the attribute is on the root element.</param>
/// <param name="ElementName">The name of the element the attribute is on.</param>
/// <param name="Name">The name of the attribute.</param>
/// <param name="Value">The value of the attribute, as it is in the XML.</param>
internal readonly record struct StormXmlRawAttribute(string? ParentElementName, string ElementName, string Name, string Value);
