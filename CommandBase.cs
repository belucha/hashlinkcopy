using System.Diagnostics;
using System.Text;

namespace de.intronik.backup;

public abstract class CommandBase : ICommand
{
    protected readonly IHashProvider HashProvider = new UncachedSha1HashProvider();
    protected const string DefaultHashDir = @"Hash";
    protected int debugSleepTime = 500;
    protected string[] parameters = [];
    protected string _hashDir = "";
    protected DateTime StartTime;
    protected DateTime EndTime;
    protected TimeSpan Duration { get { return EndTime.Subtract(StartTime); } }
    protected long ErrorCount;
    protected long ProcessedFiles;
    protected long ProcessedFolders;
    protected long ProcessedObjects { get { return ProcessedFiles + ProcessedFolders; } }
    protected long FolderLinks;
    protected long FileLinks;
    protected long LinkedObjects { get { return FileLinks + FolderLinks; } }
    protected long TotalBytes;


    public CommandBase()
    {
        MaxLevel = 3;
    }

    [Option(Name = "Level", ShortDescription = "Number of directory levels to print")]
    public uint MaxLevel { get; set; }


    [Option(ShortDescription = "HashFolder", ValueText = "FolderName", LongDescription = "Location of the hash folder", DefaultValue = "\"\\Hash\"\\ on the target drive")]
    public string HashFolder
    {
        get { return _hashDir; }
        set
        {
            if (String.IsNullOrEmpty(value))
                throw new ArgumentNullException();
            _hashDir = Path.GetFullPath(value);
            var c = _hashDir.LastOrDefault();
            if (c != Path.DirectorySeparatorChar && c != Path.AltDirectorySeparatorChar)
                _hashDir = $"{_hashDir}{Path.DirectorySeparatorChar}";
        }
    }

    protected void print(string name, object value)
    {
        AnsiConsole.WriteLine($"{name,-20}: {value}");
    }

    protected virtual void ShowStatistics()
    {
        print("Start", StartTime);
        print("End", EndTime);
        print("Duration", EndTime.Subtract(StartTime));
        print("Errors", ErrorCount);
        print("Processed Files", ProcessedFiles);
        print("Processed Folders", ProcessedFolders);
        print("Processed Objects", ProcessedObjects);
        print("Processed Bytes", FormatBytes(TotalBytes));
        print("Linked Files", FileLinks);
        print("Linked Folders", FolderLinks);
        print("Linked Objects", LinkedObjects);
        print("Hashed Bytes", FormatBytes(HashProvider.BytesHashed));
        print("Hashed Files", HashProvider.FilesHashed);
        print("Cached Hash Files", HashProvider.FilesCached);
        print("Hashtime", HashProvider.HashTime.TotalSeconds);
        print("%Operations saved", (1d - (double)LinkedObjects / (double)ProcessedObjects).ToString("0.0%"));
    }

    protected void EnterSourceDirectory(DirectoryInfo directory, int level)
    {
        ProcessedFolders++;
        if (level <= MaxLevel)
            AnsiConsole.WriteLine(directory.FullName);
        SetTitle(directory.FullName);
    }

    protected void HandleError(FileSystemInfo? source, Exception exception)
    {
        if (source != null)
        {
            ErrorCount++;
            AnsiConsole.WriteLine($"\"{source}\": {exception.GetType().Name}, Message: \"{exception.Message}\"");
        }
    }

    [Conditional("DEBUG")]
    private void DebugDelay()
    {
        if (debugSleepTime != 0)
            Thread.Sleep(debugSleepTime);
        if (Console.KeyAvailable)
        {
            switch (Char.ToLower(Console.ReadKey(true).KeyChar))
            {
                case 's':   // toggle sleep
                    debugSleepTime = debugSleepTime == 0 ? 500 : 0;
                    break;
                case '0':
                    debugSleepTime = 0;
                    break;
                case '1':
                    debugSleepTime = 10;
                    break;
                case '2':
                    debugSleepTime = 50;
                    break;
                case '3':
                    debugSleepTime = 100;
                    break;
                case '4':
                    debugSleepTime = 250;
                    break;
                case '5':
                    debugSleepTime = 500;
                    break;
            }
        }
    }

    protected void ProcessSourceFile(FileInfo file, int level)
    {
        DebugDelay();
        ProcessedFiles++;
        TotalBytes += file.Length;
    }

    protected void SetTitle(string format, params object[] args)
    {
        Console.Title = $"[{LinkedObjects}/{ProcessedObjects}]: {(args.Length > 0 ? String.Format(format, args) : format)}";
    }

    protected static string FormatBytes(long bytes)
    {
        var units = new string[] { "Byte", "Kb", "Mb", "Gb", };
        if (bytes < 1024)
            return $"{bytes}{units[0]}";
        var b = new StringBuilder();
        for (var p = units.Length - 1; p >= 0; p--)
        {
            var c = (bytes >> (p * 10)) & 1023;
            if (c > 0)
                b.AppendFormat($"{c}{units[p]} ");
        }
        return b.ToString();
    }

    public string[] Parameters
    {
        get { return parameters; }
        set { SetParameters(value); }
    }

    protected virtual void SetParameters(string[] value)
    {
        parameters = value;
    }

    public int Run()
    {
        StartTime = DateTime.Now;
        var res = DoOperation();
        EndTime = DateTime.Now;
        ShowStatistics();
        return res;
    }

    protected abstract int DoOperation();

    protected void PrepareHashDirectory()
    {
        //Console.WriteLine("Preparing hash folder \"{0}\"", this.HashFolder);
        // create new hash directory, with default attributes
        if (!Directory.Exists(HashFolder))
        {
            var di = Directory.CreateDirectory(HashFolder);
            di.Attributes = di.Attributes | FileAttributes.Hidden | FileAttributes.Compressed | FileAttributes.NotContentIndexed;
        }
        // make sure all hash directories exist!
        for (var i = 0; i < (1 << 12); i++)
        {
            Directory.CreateDirectory(Path.Combine(HashFolder, "f", i.ToString("X3")));
            Directory.CreateDirectory(Path.Combine(HashFolder, "d", i.ToString("X3")));
        }
        // delete temp directory content
        var tempDir = Path.Combine(HashFolder, "t");
        if (Directory.Exists(tempDir))
            Directory.Delete(tempDir, true);
        // recreate temp directory
        Directory.CreateDirectory(Path.Combine(HashFolder, "t"));
        //Console.WriteLine("Hash folder preparation completed!");
    }

    protected static string GetDefaultHashDir(string destinationPath)
        => $"{Path.Combine(Path.GetPathRoot(Path.GetFullPath(destinationPath)) ?? throw new InvalidOperationException($"Failed to obtain root for {destinationPath}!"), DefaultHashDir)}{Path.DirectorySeparatorChar}";

    protected string GetFullHashPath(HashEntry entry, bool tempfolder = false) => _hashDir + entry.ToString(tempfolder);

    protected void CreateLink(string linkName, HashEntry entry, int level)
    {
        var hashTargetPath = GetFullHashPath(entry);
        // remove target drive
        hashTargetPath = (hashTargetPath.Length > 2 && hashTargetPath[1] == ':') ? hashTargetPath.Substring(2) : hashTargetPath;
        if (entry.IsDirectory)
        {
            var link = Directory.CreateSymbolicLink(linkName, hashTargetPath);
            FolderLinks++;
        }
        else
        {
            var link = File.CreateSymbolicLink(linkName, hashTargetPath);
            FileLinks++;
        }
    }

}
