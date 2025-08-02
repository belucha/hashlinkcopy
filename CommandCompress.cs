namespace de.intronik.backup;

[Command("replace", "compress",
    Description = "replace existing folder structure by it's hash link",
    Syntax = "folderOrFile1 folderOrFile2 folderOrFileN",
    MinParameterCount = 1
    )]
public class CommandCompress : CommandBase
{
    #region private fields
    /// <summary>
    /// stores the position of the 'd' or 'f' character in the hash path string
    /// </summary>
    int typeIndex;
    long duplicateFiles;
    long duplicateBytes;
    long duplicateFolders;
    #endregion

    #region private methods
    HashEntry ReplaceByLink(FileSystemInfo fileSystemInfo, HashEntry hash, int level) => fileSystemInfo switch
    {
        DirectoryInfo directoryInfo => ReplaceByLink(directoryInfo, hash, level),
        FileInfo fileInfo => ReplaceByLink(fileInfo, hash, level),
        _ => throw new NotSupportedException($"{fileSystemInfo} is neither DirectoryInfo nor FileInfo!"),
    };

    HashEntry ReplaceByLink(DirectoryInfo dirInfo, HashEntry hash, int level)
    {
        if (hash.IsDirectory == false)
            throw new InvalidOperationException($"{dirInfo} is a directory, but {hash} is a file!");
        var hashPath = GetFullHashPath(hash);
        // either move current file to hash folder or delete it
        dirInfo.Attributes = FileAttributes.Normal;
        if (Directory.Exists(hashPath))
        {
            duplicateFolders++;
            dirInfo.Delete(true);
        }
        else
        {
            FileRoutines.MoveDirectory(dirInfo.FullName, hashPath);
        }
        // create link
        CreateLink(dirInfo.FullName, hash, level);
        // return new hash (that free's up memory)
        return hash;
    }

    HashEntry ReplaceByLink(FileInfo fileInfo, HashEntry hash, int level)
    {
        if (hash.IsDirectory == true)
            throw new InvalidOperationException($"{fileInfo} is a file, but {hash} a directory!");
        var hashPath = GetFullHashPath(hash);
        // either move current file to hash folder or delete it
        fileInfo.Attributes = FileAttributes.Normal;
        if (File.Exists(hashPath))
        {
            duplicateFiles++;
            duplicateBytes += fileInfo.Length;
            fileInfo.Delete();
        }
        else
        {
            // otherwise the fileInfo is updated
            File.Move(fileInfo.FullName, hashPath);
        }
        // create link
        CreateLink(fileInfo.FullName, hash, level);
        // return new hash (that free's up memory)
        return hash;
    }

    HashEntry Handle(FileSystemInfo fileSystemInfo, int level) => fileSystemInfo switch
    {
        DirectoryInfo directoryInfo => Handle(directoryInfo, level),
        FileInfo fileInfo => Handle(fileInfo, level),
        _ => throw new InvalidOperationException($"{fileSystemInfo} is neither a directory nor a file!"),
    };

    HashEntry Handle(FileInfo fileInfo, int level)
    {
        // first check if the file is already a symbolic hash link, if so we are done!
        var hashEntryPath = fileInfo.LinkTarget;
        if (hashEntryPath != null)
        {
            if (hashEntryPath.StartsWith(HashFolder, StringComparison.InvariantCultureIgnoreCase))
                return new PathHashEntry(hashEntryPath, typeIndex);
            AnsiConsole.WriteLine($"\"{hashEntryPath}\" does not target hash folder \"{HashFolder}\" and it is processed like a normal file!");
        }
        // build hash
        var hash = new FileHashEntry(fileInfo, HashProvider);
        // replace by symlink
        return new PathHashEntry(ReplaceByLink(fileInfo, hash, level));
    }

    HashEntry Handle(DirectoryInfo dirInfo, int level)
    {
        // first check if the file is already a symbolic hash link, if so we are done!
        var hashEntryPath = dirInfo.LinkTarget;
        if (hashEntryPath != null)
        {
            if (hashEntryPath.StartsWith(HashFolder, StringComparison.InvariantCultureIgnoreCase))
                return new PathHashEntry(hashEntryPath, typeIndex);
            AnsiConsole.WriteLine($"\"{hashEntryPath}\" does not target hash folder \"{HashFolder}\" and it is processed like a normal folder!");
        }
        // build hash
        var subItems = dirInfo.GetFileSystemInfos();
        var hash = new DirectoryHashEntry(dirInfo.Name, subItems.Length, HashProvider);
        foreach (var subItem in subItems)
        {
            // handle sub item
            var subHash = Handle(subItem, level + 1);
            // add it
            hash.Entries.Add(subItem.Name, subHash);
        }
        var hashPath = GetFullHashPath(hash);
        // replace by symlink
        return new PathHashEntry(ReplaceByLink(dirInfo, hash, level));
    }
    #endregion private methods

    #region protected methods
    protected override void SetParameters(string[] value)
    {
        base.SetParameters(value);
        // determine default hash folder from the first folder (make sure destination path is rooted)
        var firstFolder = Parameters.First();
        if (!Path.IsPathRooted(firstFolder))
        {
            var root = Path.GetPathRoot(Directory.GetCurrentDirectory());
            firstFolder = Path.GetFullPath(root != null ? Path.Combine(root, firstFolder) : firstFolder);
        }
        // check for empty hash directories -> use default if none was given
        if (string.IsNullOrEmpty(HashFolder))
            HashFolder = GetDefaultHashDir(firstFolder);
    }

    protected override int DoOperation()
    {
        // transform to FileSystemInfo
        var sources = Parameters.Select<string, FileSystemInfo>(p => Directory.Exists(p) ? new DirectoryInfo(p) : new FileInfo(p));

        // prep hash folder
        PrepareHashDirectory();

        typeIndex = HashFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Length + 1;

        foreach (var fi in sources)
        {
            // ignore non existing items
            if (!fi.Exists)
            {
                HandleError(fi, new FileNotFoundException("Ignoring non existing file/folder", fi.FullName));
                continue;
            }
            // ignore items that do not have the same root as the hash folder
            if (String.Compare(Path.GetPathRoot(fi.FullName), Path.GetPathRoot(HashFolder), true) != 0)
            {
                HandleError(fi, new InvalidOperationException("Folder is not on the same drive as the hash folder"));
                continue;
            }
            ReplaceByLink(fi, Handle(fi, 1), 1);
        }
        return 0;
    }

    protected override void ShowStatistics()
    {
        base.ShowStatistics();
        print("Duplicate Files", duplicateFiles);
        print("Duplicate Bytes", FormatBytes(duplicateBytes));
        print("Duplicate Folders", duplicateFolders);
    }
    #endregion
}
