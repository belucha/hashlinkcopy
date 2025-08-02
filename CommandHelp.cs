using System.Reflection;

namespace de.intronik.backup;

[Command("help",
    Syntax = "[command]",
    Description = "list all available commands, or show detailed help for one command",
    MinParameterCount = 0,
    MaxParameterCount = 1
    )]
class CommandHelp : ICommand
{
    string[] parameters = [];
    public string[] Parameters
    {
        set { parameters = value; }
    }

    public int Run()
    {
        AnsiConsole.WriteLine();
        var commandGroups = Assembly.GetExecutingAssembly().GetTypes().SelectMany(t =>
        {
            var a = t.GetCustomAttributes(typeof(CommandAttribute), true).Cast<CommandAttribute>().ToArray();
            foreach (var e in a)
                e.Type = t;
            return a;
        });
        var command = parameters.Length > 0 ? commandGroups.FirstOrDefault(c => c.IsMatch(parameters[0])) : null;
        if (command == null)
        {
            if (parameters.Length > 0)
                AnsiConsole.Write($"Unknown command \"{parameters[0]}\", ");
            AnsiConsole.WriteLine("possible commands are:");
            foreach (var c in commandGroups)
                AnsiConsole.WriteLine($"\t{c.Name + " " + c.Syntax,-40} - {c.Description}");
            return parameters.Length == 0 ? 0 : -1;     // in case of unknown command return error
        }
        // get help for a specific command
        AnsiConsole.WriteLine($"Help for command \"{command.Name}\":");
        AnsiConsole.WriteLine($"Syntax: \"{OptionParser.ExeName} {String.Join("|", command.Names)} {command.Syntax}");
        AnsiConsole.WriteLine($"Parameters: {command.MinParameterCount}..{command.MaxParameterCount}");
        AnsiConsole.WriteLine($"Description: {command.Description}");
        AnsiConsole.WriteLine("Options:");
        foreach (var option in OptionAttribute.GetOptions(
            Activator.CreateInstance(command.Type ??
                   throw new InvalidOperationException($"Missing type for {command}!")) ??
                throw new InvalidOperationException($"Failed to create {command.Type}!")))
        {
            foreach (var line in option.GetHelpText(true))
                AnsiConsole.WriteLine("\t" + line);
            AnsiConsole.WriteLine();
        }
        return 0;
    }
}
