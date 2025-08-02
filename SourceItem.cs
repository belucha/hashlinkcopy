namespace de.intronik.backup;

public class SourceItem
{
    public SourceItem(string sourceString)
    {
        var splitted = sourceString.Split(new char[] { '=', }, 2);
        var newSourceString = splitted[0];
        FileSystemInfo = Directory.Exists(newSourceString) ? new DirectoryInfo(newSourceString) : new FileInfo(newSourceString);
        Name = splitted.Length == 2 ? splitted[1] : FileSystemInfo.Name;
    }
    public SourceItem(FileSystemInfo fileSystemInfo, string? name = null)
    {
        FileSystemInfo = fileSystemInfo;
        Name = String.IsNullOrEmpty(name) ? FileSystemInfo.Name : name;
    }
    public string Name { get; }
    public FileSystemInfo FileSystemInfo { get; }

    public override string ToString() => $"{FileSystemInfo.FullName}={Name}";
}