using de.intronik.backup;
using Spectre.Console;

int errorCode = 0;
try
{
    //AnsiConsole.WriteLine("{0} - v{1}", Application.ProductName, Application.ProductVersion);
    //Console.WriteLine("Copyright © 2017, INTRONIK GmbH");
    errorCode = OptionParser.ParseCommandLine().Run();
}
catch (Exception e)
{
    AnsiConsole.WriteLine();
    AnsiConsole.WriteLine("Error:");
    AnsiConsole.WriteLine("\t{0,-20}{1}", "Type:", e.GetType().Name);
    AnsiConsole.WriteLine("\t{0,-20}{1}", "Message:", e.Message);
    errorCode = 1;
}
#if DEBUG
AnsiConsole.WriteLine("Error code is: {0}", errorCode);
AnsiConsole.WriteLine("Press return!");
Console.ReadLine();
#endif
return errorCode;
