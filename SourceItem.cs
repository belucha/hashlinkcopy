namespace de.intronik.backup;

public class SourceItem
{
    public SourceItem(string sourceString)
    {
        var splitted = sourceString.Split(new char[] { '=', }, 2);
        var newSourceString = splitted[0];
        FileSystemInfo = Directory.Exists(newSourceString) ? (FileSystemInfo)new DirectoryInfo(newSourceString) : (FileSystemInfo)new FileInfo(newSourceString);
        Name = splitted.Length == 2 ? splitted[1] : FileSystemInfo.Name;
    }
    public SourceItem(FileSystemInfo fileSystemInfo, string name = null)
    {
        FileSystemInfo = fileSystemInfo;
        Name = String.IsNullOrEmpty(name) ? FileSystemInfo.Name : name;
    }
    public string Name { get; private set; }
    public FileSystemInfo FileSystemInfo { get; private set; }

    public override string ToString()
    {
        return String.Format("{0}={1}", FileSystemInfo.FullName, Name);
    }
}