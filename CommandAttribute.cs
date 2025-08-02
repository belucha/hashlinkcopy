namespace de.intronik.backup;

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false)]
public class CommandAttribute : Attribute
{
    public string Name { get { return Names.First(); } }
    public string[] Names { get; private set; }
    public CommandAttribute(string name, params string[] alternateNames)
    {
        Names = new string[] { name, }.Concat(alternateNames).ToArray();
        MinParameterCount = 0;
        MaxParameterCount = int.MaxValue;
    }
    public string Syntax { get; set; }
    public string Description { get; set; }
    public int MinParameterCount { get; set; }
    public int MaxParameterCount { get; set; }
    public bool IsMatch(string command)
    {
        return Names.Any(name => String.Compare(command, name, StringComparison.InvariantCultureIgnoreCase) == 0);
    }
    public Type Type { get; set; }
}

