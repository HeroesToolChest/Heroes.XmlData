using System.Collections.Frozen;

namespace Heroes.StormData.Xml.Parsing;

internal sealed class StormXmlFileParser
{
    private readonly LayeredElementCache _layeredElementCache;
    private readonly LayeredTextCache _layeredTextCache;

    // reused for each file, so its lists keep their size, it is taken while a file is parsed.
    private StormXmlRawElement? _rawElement;

    public StormXmlFileParser(LayeredElementCache layeredElementCache, LayeredTextCache layeredTextCache)
    {
        _layeredElementCache = layeredElementCache;
        _layeredTextCache = layeredTextCache;
    }

    /// <summary>
    /// Parses the XML file and returns a collection of <see cref="StormXmlElement"/> objects.
    /// </summary>
    /// <param name="reader">The XML reader to read from.</param>
    /// <param name="stormFile">The file associated with the XML elements.</param>
    /// <param name="abilLinkCollector">An optional <see cref="AbilLinkCollector"/> that collects the ability links of the elements as they are parsed. Each element is passed to it as a <see cref="StormXmlRawElement"/>.</param>
    /// <returns>A collection of <see cref="StormXmlElement"/> objects.</returns>
    public IEnumerable<StormXmlElement> Parse(XmlReader reader, StormFile stormFile, AbilLinkCollector? abilLinkCollector = null)
    {
        // reused for each root element
        StormXmlRawElement? rawElement = null;

        if (abilLinkCollector is not null)
        {
            // taken while this file is parsed, so a file that is parsed before this one is done (the elements are parsed as they are enumerated) gets its own
            rawElement = _rawElement ?? new StormXmlRawElement();
            _rawElement = null;
        }

        try
        {
            reader.MoveToContent(); // <Catalog>
            reader.Read();

            while (!reader.EOF && reader.NodeType != XmlNodeType.EndElement)
            {
                if (reader.NodeType != XmlNodeType.Element)
                {
                    reader.Read();
                    continue;
                }

                rawElement?.Begin(reader.LocalName);

                StormXmlMember stormXmlMember = ParseElement(reader, rawElement: rawElement);

                if (rawElement is not null)
                    abilLinkCollector!.Collect(rawElement);

                if (stormXmlMember.Name.Equals(StormXmlConstants.ConstElementName, StringComparison.Ordinal))
                    yield return new StormXmlConstElement(stormXmlMember, stormFile);
                else
                    yield return new StormXmlElement(stormXmlMember, stormFile);
            }
        }
        finally
        {
            // for the next file
            if (rawElement is not null)
                _rawElement = rawElement;
        }
    }

    /// <summary>
    /// Parses a <c>.stormstyle</c> file and returns its <c>Constant</c> and <c>Style</c> elements. All other elements are skipped.
    /// <para>
    /// Attribute values are kept as-is; <c>@</c> asset texts and <c>$</c> constants are not resolved.
    /// </para>
    /// </summary>
    /// <param name="reader">The XML reader to read from.</param>
    /// <param name="stormFile">The file associated with the XML elements.</param>
    /// <returns>A collection of <see cref="StormXmlStyleConstantElement"/> and <see cref="StormXmlStyleElement"/> objects.</returns>
    public IEnumerable<StormXmlElement> ParseStyleFile(XmlReader reader, StormFile stormFile)
    {
        reader.MoveToContent(); // <StyleFile>
        reader.Read();

        while (!reader.EOF && reader.NodeType != XmlNodeType.EndElement)
        {
            if (reader.NodeType != XmlNodeType.Element)
            {
                reader.Read();
                continue;
            }

            string elementName = reader.LocalName;

            if (elementName.Equals(StormXmlConstants.StyleConstantElementName, StringComparison.Ordinal))
                yield return new StormXmlStyleConstantElement(ParseElement(reader, resolveValues: false), stormFile);
            else if (elementName.Equals(StormXmlConstants.StyleElementName, StringComparison.Ordinal))
                yield return new StormXmlStyleElement(ParseElement(reader, resolveValues: false), stormFile);
            else
                reader.Skip();
        }
    }

    private static StormXmlToken ParseTokenInstruction(ReadOnlySpan<char> content, StormXmlMember rootMember)
    {
        string? id = null;
        string? type = null;
        string? value = null;

        while (TryReadPseudoAttribute(ref content, out ReadOnlySpan<char> name, out string attributeValue))
        {
            if (name.SequenceEqual(StormXmlConstants.IdAttributeName))
                id = attributeValue;
            else if (name.SequenceEqual(StormXmlConstants.TokenTypeAttributeName))
                type = attributeValue;
            else if (name.SequenceEqual(StormXmlConstants.ValueAttributeName))
                value = attributeValue;
        }

        StormXmlToken token = new(id ?? string.Empty, type ?? string.Empty, value ?? string.Empty);

        rootMember.AddToken(token);

        return token;
    }

    // Reads the next name="value" pair and advances 'text' past it.
    private static bool TryReadPseudoAttribute(ref ReadOnlySpan<char> text, out ReadOnlySpan<char> name, out string value)
    {
        name = default;
        value = string.Empty;

        text = text.TrimStart();

        int equalsIndex = text.IndexOf('=');

        if (equalsIndex < 0)
            return false;

        ReadOnlySpan<char> remainingText = text[(equalsIndex + 1)..].TrimStart();

        if (remainingText.IsEmpty || (remainingText[0] != '"'))
            return false;

        char quote = remainingText[0];

        remainingText = remainingText[1..];

        int closingIndex = remainingText.IndexOf(quote);

        if (closingIndex < 0)
            return false;

        name = text[..equalsIndex].Trim();
        text = remainingText[(closingIndex + 1)..];
        value = remainingText[..closingIndex].ToString();

        return true;
    }

    private static bool IsElementArrayForRootElementType(string elementName, string rootElementName)
    {
        return StormXmlConstants.ElementArraysByRootElementType.TryGetValue(elementName, out FrozenSet<string>? rootElementTypes) && rootElementTypes.Contains(rootElementName);
    }

    private static bool IsElementArrayForParentElement(string elementName, string? parentElementName)
    {
        return parentElementName is not null && StormXmlConstants.ElementArraysByParentElement.TryGetValue(elementName, out FrozenSet<string>? parentElementNames) && parentElementNames.Contains(parentElementName);
    }

    private static bool IsNonIndexElementForRootElementType(string elementName, string rootElementName)
    {
        return StormXmlConstants.NonIndexElementsByRootElementType.TryGetValue(elementName, out FrozenSet<string>? rootElementTypes) && rootElementTypes.Contains(rootElementName);
    }

    private StormXmlMember ParseElement(XmlReader reader, StormXmlMember? rootMember = null, bool resolveValues = true, StormXmlRawElement? rawElement = null, string? parentElementName = null)
    {
        string elementName = reader.LocalName;
        bool isArray = false;

        StormXmlMember stormXmlMember = new(elementName);
        rootMember ??= stormXmlMember;

        if (elementName.EndsWith("array", StringComparison.OrdinalIgnoreCase) || StormXmlConstants.ElementArrays.Contains(elementName) || IsElementArrayForRootElementType(elementName, rootMember.Name) || IsElementArrayForParentElement(elementName, parentElementName))
            isArray = true;

        // its index attribute is a value, so it does not make the element an array item
        bool isNonIndexElement = IsNonIndexElementForRootElementType(elementName, rootMember.Name);

        // a const is stored as it is written, its constants are evaluated where it is used
        bool isConstElement = rootMember.Name.Equals(StormXmlConstants.ConstElementName, StringComparison.Ordinal);

        // for self-closing tags like <Element ... />
        bool isEmptyElement = reader.IsEmptyElement;

        if (reader.MoveToFirstAttribute())
        {
            do
            {
                bool isIdAttribute = false;
                string name = reader.LocalName;
                string value = reader.Value;

                // the value as it is in the XML, in the order of the XML
                rawElement?.AddAttribute(parentElementName, elementName, name, value);

                // removed="1" marks an array item that is removed from the earlier definitions this element is merged into; it is not a member itself
                if (resolveValues && name.Equals(StormXmlConstants.RemovedAttributeName, StringComparison.OrdinalIgnoreCase))
                {
                    stormXmlMember.IsRemoved = value == "1";
                    continue;
                }

                if (name.Equals(StormXmlConstants.IdAttributeName, StringComparison.Ordinal))
                    isIdAttribute = true;
                else if (!isArray && !isNonIndexElement && name.Equals(StormXmlConstants.IndexAttributeName, StringComparison.OrdinalIgnoreCase))
                    isArray = true;

                if (!resolveValues || isIdAttribute)
                    stormXmlMember.Add(name, value, rootMember);
                else if (value.Length > 0 && value[0] == '@')
                    stormXmlMember.Add(name, GetAssetTextValue(value), rootMember);
                else if (!isConstElement && value.IndexOf('$') is int indexOfConstant && indexOfConstant >= 0)
                    stormXmlMember.Add(name, ComputeConstantValue(value, indexOfConstant), rootMember);
                else
                    stormXmlMember.Add(name, value, rootMember);
            }
            while (reader.MoveToNextAttribute());

            reader.MoveToElement(); // back to the element node
        }

        stormXmlMember.IsArrayItem = isArray;

        if (isEmptyElement)
        {
            reader.Read(); // consume <Element ... />, done
            return stormXmlMember;
        }

        reader.Read(); // consume the start tag <Element ...>

        while (!reader.EOF && reader.NodeType != XmlNodeType.EndElement)
        {
            if (reader.NodeType == XmlNodeType.Element)
            {
                // Peek the child's index attribute without moving the reader. The index attribute of a non-index element is a value
                string? indexValue = reader.GetAttribute(StormXmlConstants.IndexAttributeName);

                if (indexValue is not null && IsNonIndexElementForRootElementType(reader.LocalName, rootMember.Name))
                    indexValue = null;

                stormXmlMember.Add(ParseElement(reader, rootMember, resolveValues, rawElement, elementName), indexValue, rootMember);
            }
            else if (reader.NodeType == XmlNodeType.ProcessingInstruction && reader.Name.Equals(StormXmlConstants.TokenInstructionName, StringComparison.Ordinal))
            {
                // <?token id="heroid" type="CHeroLink" value="Bogus"?>
                StormXmlToken token = ParseTokenInstruction(reader.Value, rootMember);

                rawElement?.AddToken(token.Id, token.Value);

                reader.Read();
            }
            else
            {
                reader.Read();
            }
        }

        reader.Read(); // consume the end tag </Element>

        return stormXmlMember;
    }

    // the value of an attribute of a non-const element, which is where the consts are evaluated
    // the evaluated consts are not stored, the const elements keep their values as written
    private string ComputeConstantValue(string value, int indexOfConstant)
    {
        if (indexOfConstant == 0)
        {
            if (StormConstant.TryGetValue(_layeredElementCache, value, out string? constValue))
            {
                return constValue;
            }
        }
        else if (indexOfConstant == 1 && value[0] == '-')
        {
            // a negated constant, e.g. -$ThrallEchooftheElementsStackLossOnDeath
            if (StormConstant.TryGetValue(_layeredElementCache, value.AsSpan(1), out string? constText) &&
                double.TryParse(constText, NumberStyles.Float, CultureInfo.InvariantCulture, out double constValue))
            {
                // 0 is not written as -0
                return constValue == 0 ? "0" : (-constValue).ToString(CultureInfo.InvariantCulture);
            }
        }

        return MathHelpers.ToStormFixedValue(StormPrefixNotation.Compute(_layeredElementCache, value)).ToString(CultureInfo.InvariantCulture);
    }

    private string GetAssetTextValue(string value)
    {
        if (_layeredTextCache.TryGetFirstAssetTextById(value.AsSpan(1), out string? stringValue))
            return stringValue;

        return string.Empty;
    }
}
