using Spectre.Console;

namespace MapSearch;

public class Loaders
{
    public static void Start()
    {
        AnsiConsole.Status()
            .Spinner(Spinner.Known.SimpleDotsScrolling)
               .Start("Loading...", ctx =>
               {
                   Thread.Sleep(2000);
               });

        Console.Clear();
        Thread.Sleep(2000);
    }
}
