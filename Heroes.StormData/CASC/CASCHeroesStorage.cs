namespace Heroes.StormData.CASC;

internal sealed class CASCHeroesStorage : ICASCHeroesStorage
{
    public CASCHeroesStorage(CASCStorage cascStorage)
    {
        CASCHandlerWrapper = new CASCHandlerWrapper(cascStorage);
        CASCFolderRoot = cascStorage.Root;
    }

    public ICASCHandlerWrapper CASCHandlerWrapper { get; }

    public CASCFolder CASCFolderRoot { get; }
}
