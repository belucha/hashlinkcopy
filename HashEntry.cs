using System.Text;

namespace de.intronik.backup;

/// <summary>
/// Base class representing a hash entry
/// </summary>
public abstract class HashEntry
{
    protected abstract bool GetIsDirectory();
    protected abstract byte[] GetHash();

    /// <summary>
    /// True, when the entry is a directory, false when it is a file
    /// </summary>
    public bool IsDirectory => GetIsDirectory();

    /// <summary>
    /// Returns the HashCode for this Entry
    /// </summary>
    public byte[] Hash => GetHash();
    public override int GetHashCode() => BitConverter.ToInt32(Hash, 0);
    public override bool Equals(object? obj) => obj is HashEntry hv && hv.IsDirectory == IsDirectory && hv.Hash.SequenceEqual(Hash);
    public override string ToString() => ToString(false);
    public string ToString(bool tempFile)
    {
        var h = Hash;
        var s = new StringBuilder(45);
        s.Append(tempFile ? "t\\" : (IsDirectory ? "d\\" : "f\\"));
        for (var i = 0; i < 20; i++)
        {
            var b = h[i];
            var nibble = b >> 4;
            s.Append((Char)(nibble < 10 ? '0' + nibble : ('a' + nibble - 10)));
            if (i == 1 && !tempFile)
                s.Append('\\');
            nibble = b & 0xF;
            s.Append((Char)(nibble < 10 ? '0' + nibble : ('a' + nibble - 10)));
        }
        return s.ToString();
    }
}
