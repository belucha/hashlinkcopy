namespace de.intronik.backup;

public sealed class FileRoutines
{
    /// <summary>
    /// Move directory and retry, if the dir is locked...
    /// </summary>
    /// <param name="source"></param>
    /// <param name="dest"></param>
    public static void MoveDirectory(string source, string dest)
    {
        IOException? saved = null;
        for (int i = 0; i < 20; i++)
            try
            {
                Directory.Move(source, dest);
                return;
            }
            catch (IOException e)
            {
                Thread.Sleep(50);
                saved = e;
            }
        throw new InvalidOperationException($"Failed to move directory {source} to {dest}. {saved?.Message}", saved);
    }

    public static void CopyFile(string source, string destination, bool overwrite = false, Action<FileCopyProgress>? progressReporter = default)
    {
        progressReporter?.Invoke(new FileCopyProgress(source, destination, 0, 1));
        File.Copy(source, destination, overwrite: overwrite);
        progressReporter?.Invoke(new FileCopyProgress(source, destination, 1, 1));
    }
}
