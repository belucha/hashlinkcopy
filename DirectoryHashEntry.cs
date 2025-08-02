namespace de.intronik.backup;

public class DirectoryHashEntry : HashEntry
{
    byte[] _cachedHash;
    public Dictionary<string, HashEntry> Entries { get; private set; }
    public string Name { get; private set; }
    public DirectoryHashEntry(string name, int capacity)
    {
        Name = name;
        Entries = new Dictionary<string, HashEntry>(capacity, StringComparer.Ordinal);
    }
    protected override bool GetIsDirectory() { return true; }

    protected override byte[] GetHash()
    {
        if (_cachedHash != null)
            return _cachedHash;
        using (var m = new MemoryStream())
        {
            var w = new BinaryWriter(m);
            // write virtual folder structure
            foreach (var subEntry in Entries)
            {
                w.Write(subEntry.Value.IsDirectory);
                w.Write(subEntry.Value.Hash);
                w.Write(subEntry.Key);
            }
            // compute hash
            return _cachedHash = HashProvider.ComputeHash(m.ToArray());
        }
    }
}
