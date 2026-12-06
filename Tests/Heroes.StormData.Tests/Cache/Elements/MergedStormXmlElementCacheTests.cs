using System.Collections.Concurrent;

namespace Heroes.StormData.Cache.Elements.Tests;

[TestClass]
public class MergedStormXmlElementCacheTests
{
    [TestMethod]
    public void GetOrMerge_ElementHasParent_ReturnsMergedElement()
    {
        // arrange
        MergedStormXmlElementCache cache = new(new StormXmlElementMerger(CreateStorage().Elements));

        // act
        StormXmlElement? result = cache.GetOrMerge("ChildDamage", "Effect");

        // assert
        result.Should().NotBeNull();
        result.Members.GetMember("Amount").Value.RawValue.Should().Be("120");
        result.Members.GetMember("Kind").Value.RawValue.Should().Be("Spell");
    }

    [TestMethod]
    public void GetOrMerge_CalledTwice_ReturnsSameInstance()
    {
        // arrange
        MergedStormXmlElementCache cache = new(new StormXmlElementMerger(CreateStorage().Elements));

        // act
        StormXmlElement? first = cache.GetOrMerge("ChildDamage", "Effect");
        StormXmlElement? second = cache.GetOrMerge("ChildDamage", "Effect");

        // assert
        first.Should().NotBeNull();
        second.Should().BeSameAs(first);
    }

    [TestMethod]
    public void GetOrMerge_DataAddedNotCleared_ReturnsCachedElement()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = CreateStorage();
        MergedStormXmlElementCache cache = new(new StormXmlElementMerger(layeredDataStorage.Elements));
        StormXmlElement? before = cache.GetOrMerge("ChildDamage", "Effect");

        layeredDataStorage.GetDataStorage(StormModType.Custom).AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectDamage id="ChildDamage">
                  <Amount value="150" />
                </CEffectDamage>
                """),
            "Effect");

        // act
        StormXmlElement? after = cache.GetOrMerge("ChildDamage", "Effect");

        // assert
        after.Should().BeSameAs(before);
        after.Members.GetMember("Amount").Value.RawValue.Should().Be("120");
    }

    [TestMethod]
    public void GetOrMerge_NotFoundThenAddedAndCleared_ReturnsElement()
    {
        // arrange
        LayeredDataStorage layeredDataStorage = CreateStorage();
        MergedStormXmlElementCache cache = new(new StormXmlElementMerger(layeredDataStorage.Elements));
        StormXmlElement? before = cache.GetOrMerge("NewDamage", "Effect");

        layeredDataStorage.GetDataStorage(StormModType.Custom).AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectDamage id="NewDamage">
                  <Amount value="5" />
                </CEffectDamage>
                """),
            "Effect");

        // act - the not found is cached until the cache is cleared
        StormXmlElement? notCleared = cache.GetOrMerge("NewDamage", "Effect");
        cache.Clear();
        StormXmlElement? cleared = cache.GetOrMerge("NewDamage", "Effect");

        // assert
        before.Should().BeNull();
        notCleared.Should().BeNull();
        cleared.Should().NotBeNull();
    }

    [TestMethod]
    public void GetOrMerge_CatalogNameWithDifferentCasing_ReturnsSameInstance()
    {
        // arrange
        MergedStormXmlElementCache cache = new(new StormXmlElementMerger(CreateStorage().Elements));

        // act
        StormXmlElement? first = cache.GetOrMerge("ChildDamage", "Effect");
        StormXmlElement? second = cache.GetOrMerge("ChildDamage", "EFFECT");

        // assert
        first.Should().NotBeNull();
        second.Should().BeSameAs(first);
    }

    [TestMethod]
    public void GetOrMerge_IdWithDifferentCasing_ReturnsNull()
    {
        // arrange
        MergedStormXmlElementCache cache = new(new StormXmlElementMerger(CreateStorage().Elements));
        cache.GetOrMerge("ChildDamage", "Effect");

        // act
        StormXmlElement? result = cache.GetOrMerge("CHILDDAMAGE", "Effect");

        // assert
        result.Should().BeNull();
    }

    [TestMethod]
    public void Clear_AfterCaching_ReturnsNewlyMergedInstance()
    {
        // arrange
        MergedStormXmlElementCache cache = new(new StormXmlElementMerger(CreateStorage().Elements));
        StormXmlElement? before = cache.GetOrMerge("ChildDamage", "Effect");

        // act
        cache.Clear();
        StormXmlElement? after = cache.GetOrMerge("ChildDamage", "Effect");

        // assert
        after.Should().NotBeSameAs(before);
        after.Members.GetMember("Amount").Value.RawValue.Should().Be("120");
    }

    [TestMethod]
    public void GetOrMerge_ManyThreadsAtTheSameTime_EachElementIsMergedIntoOneInstance()
    {
        // arrange - many elements in a few catalogs, so the threads add catalogs and elements at the same time
        const int elementCount = 300;
        string[] catalogNames = ["Effect", "Behavior", "Validator"];

        LayeredDataStorage layeredDataStorage = CreateStorage();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        for (int i = 0; i < elementCount; i++)
        {
            dataStorage.AddElementWithId(
                XmlReaderHelper.GetStormXmlElement($"""<CEffectDamage id="Damage{i}" parent="ParentDamage"><Amount value="{i}" /></CEffectDamage>"""),
                catalogNames[i % catalogNames.Length]);
        }

        MergedStormXmlElementCache cache = new(new StormXmlElementMerger(layeredDataStorage.Elements));
        ConcurrentDictionary<int, ConcurrentBag<StormXmlElement?>> resultsByElement = new();

        // act - each element is asked for many times, with the catalog name in different casings
        Parallel.For(0, elementCount * 20, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(4, Environment.ProcessorCount) }, i =>
        {
            int element = i % elementCount;
            string catalogName = catalogNames[element % catalogNames.Length];

            if (i % 2 == 0)
                catalogName = catalogName.ToUpperInvariant();

            resultsByElement.GetOrAdd(element, _ => []).Add(cache.GetOrMerge($"Damage{element}", catalogName));
        });

        // assert
        resultsByElement.Should().HaveCount(elementCount);

        foreach ((int element, ConcurrentBag<StormXmlElement?> results) in resultsByElement)
        {
            StormXmlElement? first = results.First();

            first.Should().NotBeNull();
            first.Members.GetMember("Amount").Value.RawValue.Should().Be(element.ToString(CultureInfo.InvariantCulture));
            results.Should().AllSatisfy(result => result.Should().BeSameAs(first));
        }
    }

    // Effect,ChildDamage (Amount 120) with parent Effect,ParentDamage (Kind Spell)
    private static LayeredDataStorage CreateStorage()
    {
        LayeredDataStorage layeredDataStorage = new();
        DataStorage dataStorage = layeredDataStorage.GetDataStorage(StormModType.Base);

        dataStorage.AddBaseClassCatalogName(XmlReaderHelper.GetStormXmlElement("<CEffectDamage />"), "Effect");
        dataStorage.AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectDamage default="1" id="ParentDamage">
                  <Kind value="Spell" />
                </CEffectDamage>
                """),
            "Effect");
        dataStorage.AddElementWithId(
            XmlReaderHelper.GetStormXmlElement(
                """
                <CEffectDamage id="ChildDamage" parent="ParentDamage">
                  <Amount value="120" />
                </CEffectDamage>
                """),
            "Effect");

        return layeredDataStorage;
    }
}
