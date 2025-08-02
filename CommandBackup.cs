namespace de.intronik.backup;

using System.ComponentModel;

[Command("backup", "copy", "cp", Description = "Creates a backup of all source folders", MinParameterCount = 2)]
public class CommandBackup : CommandBase
{
    #region private fields
    string _destinationDirectory = "";
    long copiedBytes;
    long copiedFiles;
    long excludedCount;
    string[] excludeList = new string[0];
    #endregion

    #region public options
    [Option(Name = "DateTimeFormat", ShortDescription = "target directory date time format string", LongDescription = "YYYY...4 digits year")]
    public string TimeStampFormatString { get; set; }

    [Option(Name = "ExcludeList", ShortDescription = "name of file with list of excludes")]
    public string? ExcludeListFileName { get; set; }

    [Option(Name = "pcf", ShortDescription = "print copied file names", LongDescription = "If set all files that will copied will be printed on console", EmptyValue = "true")]
    public bool PrintCopiedFilenames { get; set; }
    #endregion

    #region public methods
    public CommandBackup()
    {
        TimeStampFormatString = @"yyyy-MM-dd_HH-mm";
    }

    public string DestinationDirectory
    {
        get { return _destinationDirectory; }
        set
        {
            // make sure destination path is rooted
            if (!Path.IsPathRooted(value))
            {
                var root = Path.GetPathRoot(Directory.GetCurrentDirectory());
                value = Path.GetFullPath(root != null ? Path.Combine(root, value) : value);
            }
            _destinationDirectory = Path.GetFullPath(value);
            // check for empty hash directories -> use default if none was given
            if (string.IsNullOrEmpty(HashFolder))
                HashFolder = GetDefaultHashDir(_destinationDirectory);
        }
    }
    #endregion

    #region protected methods
    protected override void SetParameters(string[] value)
    {
        // destination folder
        DestinationDirectory = value.Last().Replace("*", DateTime.Now.ToString(TimeStampFormatString));
        base.SetParameters(value.Take(value.Length - 1).ToArray());
    }

    protected override int DoOperation()
    {
        // check destination directory
        if (string.IsNullOrEmpty(DestinationDirectory))
            throw new InvalidOperationException("Destination folder is not set!");

        // process source list
        var inputList = new List<string>();
        foreach (var source in Parameters)
        {
            if (source.StartsWith("@") && File.Exists(source.Substring(1)))
                inputList.AddRange(File.ReadAllLines(source.Substring(1))
                                    .Select(line => line.Trim())
                                    .Where(line => line.Length > 0 && !line.StartsWith(";"))
                                    .ToArray());
            else
                inputList.Add(source);
        }
        // create dictionary with new names and folder sources
        var sources = inputList
            .Select(s => new SourceItem(s))
            .Where(info =>
            {
                if (!info.FileSystemInfo.Exists)
                {
                    HandleError(info.FileSystemInfo, new FileNotFoundException("The source folder or file does not exist!"));
                    return false;
                }
                else
                    return true;
            }).ToList();

        // load exclude list from file
        var eclList = new List<string>();
        if (File.Exists(ExcludeListFileName))
            eclList.AddRange(File.ReadAllLines(ExcludeListFileName)
                                    .Select(line => line.Trim())
                                    .Where(line => line.Length > 0 && !line.StartsWith(";"))
                                    .ToArray());
        excludeList = eclList.ToArray();

        // check for duplicates
        foreach (var group in sources.GroupBy(s => s.Name, StringComparer.InvariantCultureIgnoreCase))
        {
            var items = group.ToArray();
            if (items.Length > 1)
                throw new ArgumentException($"The following directories have all the same name \"{group.Key}\" in the target folder:\n{String.Join("\n", items.Select(i => i.FileSystemInfo.FullName))}");
        }

        // check if we have at least one item
        if (sources.Count == 0)
            throw new InvalidOperationException("At least one existing source is required!");

        // prepare hash directory
        PrepareHashDirectory();

        // prepare target directory
        var target = new DirectoryInfo(DestinationDirectory);
        //Console.WriteLine("checking target directory: \"{0}\"", target.FullName);
        if (target.Exists)
        {
            // TARGET has to be a FOLDER and can NOT be a LINK or FILE
            var path = new DirectoryInfo(DestinationDirectory);
            while (path != null)
            {
                if ((path.Attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint)
                {
                    AnsiConsole.WriteLine($"error: target path \"{target.FullName}\" contains a ReparsePoint!");
                    throw new InvalidOperationException($"target path \"{target.FullName}\" contains a ReparsePoint!");
                }
                if ((path.Attributes & FileAttributes.Directory) != FileAttributes.Directory)
                {
                    AnsiConsole.WriteLine($"error: target \"{target.FullName}\" allready exists but is not a Directory!");
                    throw new InvalidOperationException($"target \"{target.FullName}\" exists but is not a Directory!");
                }
                path = Directory.GetParent(path.ToString());
            }
            var ts = DateTime.Now.ToString(TimeStampFormatString);
            AnsiConsole.WriteLine($"target directory \"{target.FullName}\" already exists! appending current time stamp ({ts})!");
            target = new DirectoryInfo(Path.Combine(target.FullName, ts));
            if (target.Exists)
            {
                AnsiConsole.WriteLine($"error: target directory \"{target.FullName}\" allready exists but is not a Directory!");
                throw new InvalidOperationException($"New target directory \"{target.FullName}\" also already exists!");
            }
        }
        else
        {
            var path = new DirectoryInfo(DestinationDirectory);
            path = Directory.GetParent(path.ToString());
            while (path != null)
            {
                if ((path.Attributes & FileAttributes.ReparsePoint) == FileAttributes.ReparsePoint)
                {
                    AnsiConsole.WriteLine($"error: target path \"{target.FullName}\" contains a ReparsePoint!");
                    throw new InvalidOperationException($"target path \"{target.FullName}\" contains a ReparsePoint!");
                }
                path = Directory.GetParent(path.ToString());
            }
            AnsiConsole.WriteLine($"using directory \"{target.FullName}\" as target");
        }
        // make sure the target parent folder exists
        (target.Parent ?? throw new InvalidOperationException($"Target {target} has no parent folder!")).Create();
        var hashEntry = sources.Count == 1 ? BuildHashEntry(sources.First()) : BuildHashEntry(target.Name, sources);
        if (hashEntry == null)
            throw new ApplicationException($"Failed to create link \"{target.FullName}\"!");
        // make link
        CreateLink(target.FullName, hashEntry, 1);
        AnsiConsole.WriteLine($"Linking of \"{target.FullName}\"=>\"{hashEntry}\" completed");
        return 0;
    }

    protected override void ShowStatistics()
    {
        base.ShowStatistics();
        print("Copied Bytes", FormatBytes(copiedBytes));
        print("Copied Files", copiedFiles);
        print("Execluded Files", excludedCount);
        print("%Space saved", (1d - (double)copiedBytes / (double)TotalBytes).ToString("0.0%"));
    }
    #endregion

    #region private methods
    void Excluded(FileSystemInfo info, int level)
    {
        excludedCount++;
        if (level <= MaxLevel)
        {
            AnsiConsole.WriteLine($"\"{info.FullName}\" (excluded)");
        }
    }

    bool FileSystemFilter(FileSystemInfo fileSystemInfo, int level) => excludeList.Any(exclude => fileSystemInfo.FullName.ToLower().EndsWith(exclude.ToLower()));

    void ReportProgressAsTitle(FileCopyProgress progress) => SetTitle(progress.ToString());

    FileHashEntry ProvideHash(FileHashEntry missingHash, int level)
    {
        var targetName = GetFullHashPath(missingHash);
        if (!File.Exists(targetName))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(targetName) ?? throw new InvalidOperationException($"Unable to determine directory for {targetName}!"));
            FileRoutines.CopyFile(missingHash.FullName, targetName, progressReporter: ReportProgressAsTitle);
            copiedBytes += missingHash.Length;
            copiedFiles++;
            if (PrintCopiedFilenames)
                AnsiConsole.WriteLine($"Copied file #{copiedFiles}: \"{missingHash.FullName}\"=>{missingHash}");
            File.SetAttributes(targetName, FileAttributes.Normal);
        }
        return missingHash;
    }

    HashEntry ProvideHash(DirectoryHashEntry missingHash, int level)
    {
        var targetName = GetFullHashPath(missingHash, false);
        if (!Directory.Exists(targetName))
        {
            // create link structure in temp directory first                    
            var tmpDirName = GetFullHashPath(missingHash, true) + "\\";
            if (Directory.Exists(tmpDirName))
                Directory.Delete(tmpDirName, true);
            Directory.CreateDirectory(tmpDirName);
            foreach (var kvp in missingHash.Entries)
            {
                CreateLink(tmpDirName + kvp.Key, kvp.Value, level + 1);
            }
            // we are done, rename directory
            FileRoutines.MoveDirectory(tmpDirName, targetName);
        }
        return missingHash;
    }

    HashEntry? BuildHashEntry(SourceItem sourceItem, int level = 0)
    {
        // check if the entry should be filtered
        if (FileSystemFilter(sourceItem.FileSystemInfo, level))
        {
            Excluded(sourceItem.FileSystemInfo, level);
            return null;
        }
        try
        {
            switch (sourceItem.FileSystemInfo)
            {
                case DirectoryInfo directoryInfo:
                    EnterSourceDirectory(directoryInfo, level);
                    return BuildHashEntry(sourceItem.Name, directoryInfo.GetFileSystemInfos().Select(f => new SourceItem(f)), level + 1);
                case FileInfo fileInfo:
                    ProcessSourceFile(fileInfo, level);
                    return new PathHashEntry(ProvideHash(new FileHashEntry(fileInfo, HashProvider), level));
                default:
                    throw new InvalidOperationException($"{sourceItem.FileSystemInfo} is neither Directory nor File!");
            }
        }
        catch (ArgumentException e)
        {
            // Illegales Zeichen im Pfad.
            HandleError(sourceItem.FileSystemInfo, e);
            AnsiConsole.WriteLine($"{sourceItem.FileSystemInfo.FullName} excluded because it contains inaccessable data");
            return null;
        }
        catch (IOException e)
        {
            HandleError(sourceItem.FileSystemInfo, e);
            return null;
        }
        catch (Win32Exception e)
        {
            HandleError(sourceItem.FileSystemInfo, e);
            return null;
        }
        catch (UnauthorizedAccessException e)
        {
            HandleError(sourceItem.FileSystemInfo, e);
            return null;
        }
        catch (Exception e)
        {
            // print some details, on source of error
            HandleError(sourceItem.FileSystemInfo, e);
            throw;
        }
    }

    HashEntry BuildHashEntry(string name, IEnumerable<SourceItem> sourceItems, int level = 0)
    {
        // required to throw error on correct entry
        FileSystemInfo? currentEntry = null;
        try
        {
            var directoryEntry = new DirectoryHashEntry(name, 100, HashProvider);
            foreach (var sourceItem in sourceItems)
            {
                // start link generation in first directory level
                currentEntry = sourceItem.FileSystemInfo;
                // build hash for that folder
                var subEntry = BuildHashEntry(sourceItem, level + 1);
                // check if the sub entry is invalid or has been filtered!
                if (subEntry == null) continue;
                // store hash and sub entry
                directoryEntry.Entries.Add(sourceItem.Name, subEntry);
            }
            return new PathHashEntry(ProvideHash(directoryEntry, level + 1));
        }
        catch (IOException e)
        {
            HandleError(currentEntry, e);
            return null;
        }
        catch (Win32Exception e)
        {
            HandleError(currentEntry, e);
            return null;
        }
    }
    #endregion

}