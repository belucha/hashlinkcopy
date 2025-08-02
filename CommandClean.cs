namespace de.intronik.backup;

[Command("clean", Syntax = "folders to scan", Description = "Removes unused hash entries from the hash folder.", MinParameterCount = 1, MaxParameterCount = int.MaxValue)]
public class CommandClean : CommandBase
{
    Dictionary<HashEntry, bool> usedHashs = new Dictionary<HashEntry, bool>();
    int typeIndex;
    long deleteDirCount;
    long deleteFileCount;
    long totalBytesDeleted;

    [Option(EmptyValue = "true", ShortDescription = "Enable delete operation")]
    public bool EnableDelete { get; set; }

    string? PromptInput(string prompt, params object[] args)
    {
        return PromptInput(null, prompt, args);
    }

    string? PromptInput(Func<string?, bool>? inputOkPredicate, string prompt, params object[] args)
    {
        while (true)
        {
            var formattedPrompt = String.Format(prompt, args);
            AnsiConsole.Write(formattedPrompt);
            var answer = Console.ReadLine()?.Trim();
            if (inputOkPredicate?.Invoke(answer) ?? true)
            {
                return answer;
            }
        }
    }

    bool MarkHashEntryAsUsed(string hashEntryPath, int level = 0)
    {
        bool marked = true;
        if (hashEntryPath == null) return true;
        if (!hashEntryPath.StartsWith(HashFolder, StringComparison.InvariantCultureIgnoreCase))
        {
            AnsiConsole.WriteLine($"\"{hashEntryPath}\" does not target hash folder \"{HashFolder}\" and it is ignored!");
            return false;
        }
        var hashEntry = new PathHashEntry(hashEntryPath, typeIndex);
        if (hashEntry.IsDirectory)
        {
            //
            // directory entry
            //
            if (!usedHashs.ContainsKey(hashEntry))
            {
                usedHashs[hashEntry] = true;
                var hashDir = new DirectoryInfo(hashEntryPath);
                foreach (var fileSystemInfo in hashDir.GetFileSystemInfos())
                {
                    var link = fileSystemInfo.LinkTarget;
                    if (link != null)
                    {
                        marked &= MarkHashEntryAsUsed(link, level + 1);
                    }
                }
            }
            return marked;
        }
        else
        {
            //
            // file entry
            //
            usedHashs[hashEntry] = true;
            return true;
        }
    }

    public void CheckDirectories(DirectoryInfo directory, int level = 0)
    {
        try
        {
            foreach (var entry in directory.GetFileSystemInfos())
            {
                if (level < MaxLevel)
                {
                    AnsiConsole.WriteLine(entry.FullName);
                }
                // ignore hash folder                
                if (entry.FullName.StartsWith(HashFolder, StringComparison.InvariantCultureIgnoreCase))
                    continue;
                if ((entry.Attributes & FileAttributes.System) == FileAttributes.System)
                    continue;
                if ((entry.Attributes & FileAttributes.Hidden) == FileAttributes.Hidden)
                    continue;
                // check if the folder is a symbolic link
                var t = entry.LinkTarget;
                if (t != null)
                {
                    // yes mark as used and we are done, when it could be marked
                    if (MarkHashEntryAsUsed(t, level + 1))
                    {
                        continue;
                    }
                }
                // descend in directories
                if (entry is DirectoryInfo directoryInfo)
                {
                    CheckDirectories(directoryInfo, level + 1);
                }
            }
        }
        catch
        {
        }
    }

    public void CheckDirectories(string path)
    {
        CheckDirectories(new DirectoryInfo(path), 0);
    }

    void DeleteUnused(DirectoryInfo directory, int typeIndex)
    {
        foreach (var entry in directory.GetFileSystemInfos())
        {
            if (!entry.FullName.StartsWith(HashFolder, StringComparison.InvariantCultureIgnoreCase))
            {
                AnsiConsole.WriteLine($"\"{entry.FullName}\" does not target hash folder \"{HashFolder}\" and it is ignored!");
                return;
            }
            var h = new PathHashEntry(entry.FullName, typeIndex);
            if (!usedHashs.ContainsKey(h))
            {
                if (h.IsDirectory)
                {
                    if (EnableDelete)
                    {
                        foreach (var subEntry in ((DirectoryInfo)entry).GetFileSystemInfos())
                            subEntry.Delete();
                        ((DirectoryInfo)entry).Delete();
                    }
                    deleteDirCount++;
                }
                else
                {
                    deleteFileCount++;
                    totalBytesDeleted += ((FileInfo)entry).Length;
                    if (EnableDelete)
                        entry.Delete();
                }
            }
        }
    }

    public void DeleteUnused()
    {
        for (var i = 0; i < 4096; i++)
            DeleteUnused(new DirectoryInfo(Path.Combine(HashFolder, "d", i.ToString("x3"))), typeIndex);
        for (var i = 0; i < 4096; i++)
            DeleteUnused(new DirectoryInfo(Path.Combine(HashFolder, "f", i.ToString("x3"))), typeIndex);
    }

    protected override void SetParameters(string[] value)
    {
        // use current dir as default argument
        base.SetParameters(value.Length > 0 ? value : new string[] {
                Directory.GetCurrentDirectory(),
         });
        // set default hash folder
        HashFolder = GetDefaultHashDir(Parameters.First());
    }


    protected override int DoOperation()
    {
        // update hash folder
        if (!Directory.Exists(HashFolder))
            throw new ArgumentException($"Invalid hashfolder \"{HashFolder}\"!");
        typeIndex = HashFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Length + 1;
        // check on hash dir
        foreach (var dir in Parameters)
        {
            AnsiConsole.WriteLine($"Scanning: \"{dir}\"");
            CheckDirectories(dir);
        }
        print("Used hashs", usedHashs.Count);
        if (usedHashs.Count == 0)
        {
            AnsiConsole.WriteLine("No has files where marked as used! There is propably an error in the parameters!");
            EnableDelete = false;
            if (String.Compare(PromptInput("Continue anyway (this will erase the entire Hash directory)? [yes/NO] "), "yes", true) != 0)
            {
                AnsiConsole.WriteLine("aborted");
                return 1;
            }
        }
        if (!EnableDelete)
            AnsiConsole.WriteLine("Counting unused files and directories in hash folder...");
        else
            AnsiConsole.WriteLine("Deleting files and directories from hash folder...");
        DeleteUnused();
        print(EnableDelete ? "deleted files" : "unused files", deleteFileCount);
        print(EnableDelete ? "deleted folders" : "unused folders", deleteDirCount);
        print(EnableDelete ? "space gained" : "possible space", FormatBytes(totalBytesDeleted));
        if ((deleteDirCount > 0 || deleteFileCount > 0) && !EnableDelete)
        {
            if (String.Compare(PromptInput("Do you want to delete these data (type \"yes\" completely or use command line option --enableDelete)? [yes/NO] "), "yes", true) != 0)
            {
                AnsiConsole.WriteLine("aborted");
                return 1;
            }
            EnableDelete = true;
            AnsiConsole.WriteLine("Deleting marked files and directories from hash folder...");
            DeleteUnused();
            if (usedHashs.Count == 0)
            {
                AnsiConsole.WriteLine("Deleting hash root folder!");
                Directory.Delete(HashFolder, true);
            }
        }
        AnsiConsole.WriteLine("done");
        return 0;
    }

    protected override void ShowStatistics()
    {
        base.ShowStatistics();
        print("deleted files", deleteFileCount);
        print("deleted folders", deleteDirCount);
        print("space gained", FormatBytes(totalBytesDeleted));
    }
}
