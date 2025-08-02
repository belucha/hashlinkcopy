namespace de.intronik.backup;

public class PathHashEntry : HashEntry
{
    bool _directory;
    byte[] _hash;

    public PathHashEntry(HashEntry hash)
    {
        _hash = hash.Hash;
        _directory = hash.IsDirectory;
    }

    /// <summary>
    /// Creates a HashEntry from the given directory path
    /// </summary>
    /// <param name="path"></param>
    /// <param name="entryTypeIndex"></param>
    public PathHashEntry(string path, int entryTypeIndex = 0)
    {
        _hash = new byte[20];
        switch (Char.ToLower(path[entryTypeIndex]))
        {
            case 'd': _directory = true; break;
            case 'f': _directory = false; break;
            default:
                throw new InvalidOperationException($"Unsupported hash filename \"{path}\" entry type '{path[entryTypeIndex]}' at index {entryTypeIndex} is unknown!");
        }
        entryTypeIndex += 2;
        _hash[0] = Byte.Parse(path.Substring(entryTypeIndex, 2), System.Globalization.NumberStyles.HexNumber);
        _hash[1] = Byte.Parse(new string(new char[] { path[entryTypeIndex + 2], path[entryTypeIndex + 4] }), System.Globalization.NumberStyles.HexNumber);
        entryTypeIndex += 5;
        for (var i = 2; i < 20; i++, entryTypeIndex += 2)
            _hash[i] = Byte.Parse(path.Substring(entryTypeIndex, 2), System.Globalization.NumberStyles.HexNumber);
    }

    protected override bool GetIsDirectory() => _directory;
    protected override byte[] GetHash() => _hash;
}
