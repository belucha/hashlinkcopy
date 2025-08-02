using System.Diagnostics;
using System.Security.Cryptography;

namespace de.intronik.backup;

public sealed class UncachedSha1HashProvider: IHashProvider
{
    readonly HashAlgorithm _sha1 = SHA1.Create();
    readonly Stopwatch _stopwatch = new Stopwatch();
    long _filesHashed;
    long _foldersHashed;
    long _bytesHashed;
    long _hashTimeTicks;
    public long FilesHashed => _filesHashed;
    public long FoldersHashed => _foldersHashed;
    public long FilesCached => 0;
    public long BytesHashed => _bytesHashed;
    public TimeSpan HashTime => TimeSpan.FromTicks(_hashTimeTicks);
    public byte[] Hash(FileInfo file)
    {
        _stopwatch.Start();
        using var stream = file.OpenRead();        
        var hash = _sha1.ComputeHash(stream);
        _filesHashed++;
        _bytesHashed += file.Length;
        _stopwatch.Stop();
        _hashTimeTicks += _stopwatch.ElapsedTicks;
        return hash;
    }
    public byte[] Hash(IDictionary<string, HashEntry> entries)
    {
        _stopwatch.Start();
        using var m = new MemoryStream();
        using var w = new BinaryWriter(m);
        foreach (var subEntry in entries)
        {
            w.Write(subEntry.Value.IsDirectory);
            w.Write(subEntry.Value.Hash);
            w.Write(subEntry.Key);
        }
        var hash = _sha1.ComputeHash(m.ToArray());
        _stopwatch.Stop();
        _hashTimeTicks += _stopwatch.ElapsedTicks;
        return hash;
    }

}

