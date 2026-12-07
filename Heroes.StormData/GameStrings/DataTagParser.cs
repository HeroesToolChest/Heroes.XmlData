using U8Xml;

namespace Heroes.StormData.GameStrings;

internal sealed class DataTagParser
{
    public const string AttributeNameConst = "const";
    public const string AttributeNameRef = "ref";
    public const string AttributeNamePrecision = "precision";

    private const int MaxStackAllocLength = 256;

    private readonly LayeredElementCache _layeredElementCache;
    private readonly DataRefAttributeParser _dataRefAttributeParser;

    public DataTagParser(LayeredDataStorage layeredDataStorage)
    {
        _layeredElementCache = layeredDataStorage.Elements;
        _dataRefAttributeParser = new DataRefAttributeParser(layeredDataStorage, this);
    }

    // <d const=\"$YrelSacredGroundArmorBonus\" precision=\"2\"/>
    // <d ref=\"Validator,ChromieFastForwardDistanceCheck,Range/Effect,ChromieSandBlastLaunchMissile,ImpactLocation.ProjectionDistanceScale*100\"/>
    public ValueScale ParseDataTag(ReadOnlySpan<char> dataTag)
    {
        // a simple tag has its attributes read directly, which is much faster than parsing it as xml.
        if (dataTag.Length >= 4 && dataTag[0] == '<' && dataTag.EndsWith("/>") &&
            SimpleDataTagReader.TryRead(dataTag[1..^2], out DataTagAttributes attributes))
        {
            return GetValueScale(attributes);
        }

        return ParseXmlDataTag(dataTag);
    }

    // [d ref='Behavior,AbathurToxicNestEnvenomedNest,PeriodCount' player='0'/], a data tag inside a dref
    public ValueScale ParseBracketDataTag(ReadOnlySpan<char> bracketDataTag)
    {
        if (bracketDataTag.IsEmpty)
            return new ValueScale(0);

        if (bracketDataTag.Length >= 4 && bracketDataTag[0] == '[' && bracketDataTag.EndsWith("/]") &&
            SimpleDataTagReader.TryRead(bracketDataTag[1..^2], out DataTagAttributes attributes))
        {
            return GetValueScale(attributes);
        }

        // not simple, so parse it as the xml tag it would be, [d .../] to <d .../>
        char[]? rentedXmlDataTag = null;

        Span<char> xmlDataTag = bracketDataTag.Length <= MaxStackAllocLength
            ? stackalloc char[bracketDataTag.Length]
            : (rentedXmlDataTag = ArrayPool<char>.Shared.Rent(bracketDataTag.Length));

        try
        {
            // a rented array can be longer
            xmlDataTag = xmlDataTag[..bracketDataTag.Length];

            bracketDataTag.CopyTo(xmlDataTag);
            xmlDataTag[0] = '<';
            xmlDataTag[^1] = '>';

            return ParseXmlDataTag(xmlDataTag);
        }
        finally
        {
            if (rentedXmlDataTag is not null)
                ArrayPool<char>.Shared.Return(rentedXmlDataTag);
        }
    }

    // parses the tag as xml, for the tags that aren't simple.
    // like SimpleDataTagReader, attribute names ignore case and the first attribute of a name is used
    internal ValueScale ParseXmlDataTag(ReadOnlySpan<char> dataTag)
    {
        try
        {
            using XmlObject xmlDataTag = XmlParser.Parse(dataTag);

            RawString constValue = default;
            RawString refValue = default;
            bool hasConst = false;
            bool hasRef = false;
            bool hasPrecision = false;
            int precision = 0;

            foreach (U8Xml.XmlAttribute attribute in xmlDataTag.Root.Attributes)
            {
                // the name is utf-8, which Ascii compares with the char constants directly
                ReadOnlySpan<byte> name = attribute.Name.AsSpan();

                if (!hasConst && Ascii.EqualsIgnoreCase(name, AttributeNameConst))
                {
                    constValue = attribute.Value;
                    hasConst = true;
                }
                else if (!hasRef && Ascii.EqualsIgnoreCase(name, AttributeNameRef))
                {
                    refValue = attribute.Value;
                    hasRef = true;
                }
                else if (!hasPrecision && Ascii.EqualsIgnoreCase(name, AttributeNamePrecision))
                {
                    if (!attribute.Value.TryToInt32(out precision))
                        precision = 0;

                    hasPrecision = true;
                }
            }

            if (!hasConst && !hasRef)
                return new ValueScale(0);

            // the const is used over the ref, so only one of them is decoded from utf-8
            RawString value = hasConst ? constValue : refValue;
            int charCount = value.GetCharCount();

            char[]? rentedBuffer = null;

            Span<char> buffer = charCount <= MaxStackAllocLength
                ? stackalloc char[charCount]
                : (rentedBuffer = ArrayPool<char>.Shared.Rent(charCount));

            try
            {
                Encoding.UTF8.TryGetChars(value.AsSpan(), buffer, out int charsWritten);

                ReadOnlySpan<char> decodedValue = buffer[..charsWritten];

                return GetValueScale(hasConst ? DataTagAttributes.FromConst(decodedValue, precision) : DataTagAttributes.FromRef(decodedValue, precision));
            }
            finally
            {
                if (rentedBuffer is not null)
                    ArrayPool<char>.Shared.Return(rentedBuffer);
            }
        }
        catch (Exception)
        {
            return new ValueScale(0);
        }
    }

    // the const is used over the ref when a tag has both
    private ValueScale GetValueScale(DataTagAttributes attributes)
    {
        try
        {
            if (attributes.HasConst)
            {
                double value = 0;

                // the const is evaluated here, as consts are stored as they are written. A const that isn't a number is 0
                if (StormConstant.TryGetValue(_layeredElementCache, attributes.ConstId, out string? constValue) &&
                    !double.TryParse(constValue, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                {
                    value = 0;
                }

                return new ValueScale(Math.Round(value, attributes.Precision));
            }

            if (attributes.HasRef)
            {
                ValueScale valueScale = _dataRefAttributeParser.Parse(attributes.Ref);

                // the precision and formula are kept, since the game works out the value at a level from the formula and only then rounds it
                if (valueScale.Scaling.HasValue)
                    return new ValueScale(Math.Round(valueScale.Value, attributes.Precision), Math.Round(valueScale.Scaling.Value, StormCalculator.MaxFractionalDigits), attributes.Precision, valueScale.Formula);
                else
                    return new ValueScale(Math.Round(valueScale.Value, attributes.Precision));
            }

            return new ValueScale(0);
        }
        catch (Exception)
        {
            // e.g. a precision that Math.Round doesn't allow, or a ref that isn't a valid expression
            return new ValueScale(0);
        }
    }
}
