namespace de.intronik.backup;

/// <summary>
/// HashEntry for a FileInfo object
/// the hash is either calculated or read from an ADS data stream
/// </summary>
public class FileHashEntry : HashEntry
{
    readonly FileInfo _fileInfo;
    readonly byte[] _hash;
    protected override bool GetIsDirectory() => false;
    protected override byte[] GetHash() => _hash;
    public string FullName => _fileInfo.FullName;
    public long Length => _fileInfo.Length;
    public FileHashEntry(FileInfo info, IHashProvider hashProvider)
    {
        _fileInfo = info;
        _hash = hashProvider.Hash(_fileInfo);
    }
}
