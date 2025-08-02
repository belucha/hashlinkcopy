using System.Reflection;

namespace de.intronik.backup;

public class OptionParser : ICommand
{
    public static string ExeName = "";
    public static ICommand ParseCommandLine(string[]? args = null)
    {
        args ??= Environment.GetCommandLineArgs();
        ExeName = Path.GetFileName(args[0]);
        var commandString = args.Skip(1).Where(arg => !arg.StartsWith("--")).FirstOrDefault();
        var parameters = args.Skip(1).Where(arg => !arg.StartsWith("--")).Skip(1).ToArray();
        var optionStrings = args.Skip(1).Where(arg => arg.StartsWith("--")).ToArray();
        var commandType = String.IsNullOrEmpty(commandString) ? typeof(OptionParser) : Assembly.GetExecutingAssembly().GetTypes()
            .FirstOrDefault(t => t.GetCustomAttributes(typeof(CommandAttribute), true).Cast<CommandAttribute>().Any(c => c.IsMatch(commandString)));
        if (commandType == null)
            throw new ArgumentException($"Unknown command \"{commandString}\" please run \"{ExeName} help\" to get a list of valid commands!");
        var commandAttribute = commandType.GetCustomAttributes(typeof(CommandAttribute), true).Cast<CommandAttribute>().FirstOrDefault(c => c.IsMatch(commandString));
        if (commandAttribute != null)
        {
            if (parameters.Length < commandAttribute.MinParameterCount)
                throw new ArgumentException($"The command {commandAttribute.Name} requires at least {commandAttribute.MinParameterCount} parameters!");
            if (parameters.Length > commandAttribute.MaxParameterCount)
                throw new ArgumentException($"The command {commandAttribute.Name} accepts not more than {commandAttribute.MaxParameterCount} parameters!");
        }
        var obj = Activator.CreateInstance(commandType);
        var command = obj as ICommand;
        if (command == null)
            throw new InvalidOperationException($"{obj} is not a valid command class!");
        command.Parameters = parameters;
        var options = OptionAttribute.GetOptions(command);
        // apply options
        foreach (var optionString in optionStrings)
        {
            var splitted = optionString.Substring(2).Split(['=', ':',], 2);
            var name = splitted[0];
            var value = splitted.Length > 1 ? splitted[1] : "";
            var matches = options.Where(o => o.IsMatch(name)).ToArray();
            if (matches.Length == 0)
                throw new ArgumentException($"Unknown option \"{optionString}\" for \"{command}\"!");
            if (matches.Length > 1)
                throw new ArgumentException($"Option \"{name}\" is not ambiqus for operation \"{command}\"! Possible matches are: {String.Join("|", matches.Select(o => o.GetName()))}");
            matches[0].ApplyValue(value);
        }
        return command;
    }

    public string[] Parameters { set { if (value.Length > 0) throw new ArgumentOutOfRangeException("Syntax display does not take any parameters!"); } }

    public int Run()
    {
        AnsiConsole.WriteLine($"Syntax: {ExeName} command [--option:value]");
        AnsiConsole.WriteLine("Run with command \"help\" to get a list of available commands");
        return 0;
    }
}
