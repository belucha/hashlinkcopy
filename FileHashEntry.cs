namespace de.intronik.backup;

/// <summary>
/// HashEntry for a FileInfo object
/// the hash is either calculated or read from an ADS data stream
/// </summary>
public class FileHashEntry : HashEntry
{
    const string STREAM = @"de.Intronik.HashInfo"; // name of the ADS Stream used to store the cached hashed info
    const int SIZE = 8 + 8 + 20;
    const long CacheLimit = 4 << 10;
    byte[] _cachedHash;

    protected override bool GetIsDirectory() { return false; }
    protected override byte[] GetHash() { return _cachedHash; }

    public FileInfo Info { get; private set; }
    public DateTime LastWriteTimeUtc { get { return Info.LastWriteTimeUtc; } }
    public Int64 Length { get { return Info.Length; } }
    public string FullName { get { return Info.FullName; } }

    public enum HashAction
    {
        CacheHit,
        CalcStart,
        CalcEnd,
    };

    public delegate void HashActionDelegate(HashAction action, FileInfo file, long processedBytes);

    public FileHashEntry(FileInfo info, HashActionDelegate action)
    {
        Info = info;
        // check if info is still valid
        DateTime cachedLastWriteTime;
        long cachedLength;
        byte[] hash;
        if (Length > CacheLimit)
            ReadHashInfo(info.FullName, out cachedLastWriteTime, out cachedLength, out hash);
        else
        {
            hash = null;
            cachedLength = long.MinValue;
            cachedLastWriteTime = DateTime.MinValue;
        }
        if (hash == null || hash.Length != 20 || cachedLastWriteTime != LastWriteTimeUtc || cachedLength != Length)
        {
            if (action != null)
                action(HashAction.CalcStart, info, 0);
            using (var inputStream = File.OpenRead(info.FullName))
                _cachedHash = hash = HashProvider.ComputeHash(inputStream);
            if (action != null)
                action(HashAction.CalcEnd, info, 0);
            if (Length > CacheLimit)
                SaveHashInfo();
        }
        else
        {
            _cachedHash = hash;
            if (action != null)
                action(HashAction.CacheHit, info, cachedLength);
        }
    }

    static void ReadHashInfo(string filename, out DateTime lastWriteTime, out long length, out byte[] hash)
    {
        try
        {
            using (var r = new BinaryReader(new FileStream(Win32.CreateFile(filename + ":" + STREAM,
                    FileAccess.Read,
                    FileShare.Read,
                    IntPtr.Zero,
                    FileMode.Open,
                    0,
                    IntPtr.Zero), FileAccess.Read)))
            {
                lastWriteTime = new DateTime(r.ReadInt64());
                length = r.ReadInt64();
                hash = r.ReadBytes(20);
            }

        }
        catch (Exception)
        {
            hash = null;
            lastWriteTime = DateTime.MinValue;
            length = long.MinValue;
        }
    }

    void SaveHashInfo()
    {
        try
        {
            // remove RO attribute
            var ro = (Info.Attributes & FileAttributes.ReadOnly) == FileAttributes.ReadOnly;
            if (ro)
                File.SetAttributes(Info.FullName, Info.Attributes & (~FileAttributes.ReadOnly));
            using (var w = new BinaryWriter(new FileStream(Win32.CreateFile(Info.FullName + ":" + STREAM,
                FileAccess.Write, FileShare.Write, IntPtr.Zero,
                FileMode.Create, 0, IntPtr.Zero), FileAccess.Write)))
            {
                w.Write(LastWriteTimeUtc.Ticks);
                w.Write(Length);
                w.Write(Hash);
            }
            // fix last write time, since the ADS write changes the value
            File.SetLastWriteTimeUtc(Info.FullName, LastWriteTimeUtc);
            // restore RO attribute
            if (ro)
                File.SetAttributes(Info.FullName, Info.Attributes);
        }
        catch (Exception)
        {
        }
    }
}
