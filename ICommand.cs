namespace de.intronik.backup;

public interface ICommand
{
    string[] Parameters { set; }
    int Run();
}
