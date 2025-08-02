namespace de.intronik.backup;

public interface IHashProvider
{
    long FoldersHashed { get; }
    long FilesHashed {  get; }
    long FilesCached { get; }
    long BytesHashed { get; }
    TimeSpan HashTime { get; }
    byte[] Hash(FileInfo file);
    byte[] Hash(IDictionary<string, HashEntry> entries);
}

