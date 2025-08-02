namespace de.intronik.backup;

public class DirectoryHashEntry : HashEntry
{
    readonly IHashProvider _hashProvider;
    byte[]? _cachedHash;
    public Dictionary<string, HashEntry> Entries { get; private set; }
    public string Name { get; private set; }
    public DirectoryHashEntry(string name, int capacity, IHashProvider hashProvider)
    {
        _hashProvider = hashProvider;
        Name = name;
        Entries = new Dictionary<string, HashEntry>(capacity, StringComparer.Ordinal);
    }
    protected override bool GetIsDirectory() { return true; }
    protected override byte[] GetHash() => _cachedHash ??= _hashProvider.Hash(Entries);
}
