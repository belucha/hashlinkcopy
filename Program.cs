using de.intronik.backup;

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
    AnsiConsole.WriteLine($"\t{"Type:",-20}{e.GetType().Name}");
    AnsiConsole.WriteLine($"\t{"Message:",-20}{e.Message}");
    errorCode = 1;
}
#if DEBUG
AnsiConsole.WriteLine($"Error code is: {errorCode}");
AnsiConsole.WriteLine("Press return!");
Console.ReadLine();
#endif
return errorCode;
