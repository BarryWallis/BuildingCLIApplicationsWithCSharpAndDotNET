using Spectre.Console;

/// <summary>Writes status messages in severity-specific colors and restores the previous console color.</summary>
internal static class Helper
{
    /// <summary>Writes each error message in red.</summary>
    /// <param name="errorMessages">The lines to display.</param>
    public static void ShowErrorMessage(string[] errorMessages)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Markup m = new(Emoji.Known.CrossMark + " [bold red]Error[/] :cross_mark:");
        _ = m.Centered();
        AnsiConsole.Write(m);
        AnsiConsole.WriteLine();
        foreach (string message in errorMessages)
        {
            AnsiConsole.MarkupLineInterpolated($"[red]{message}[/]");
        }
    }

    /// <summary>Writes each warning message in yellow.</summary>
    /// <param name="errorMessages">The lines to display.</param>
    public static void ShowWarningMessage(string[] errorMessages)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Markup m = new(Emoji.Known.Warning + " [bold yellow]Warning[/] :warning:");
        _ = m.Centered();
        AnsiConsole.Write(m);
        AnsiConsole.WriteLine();
        foreach (string message in errorMessages)
        {
            AnsiConsole.MarkupLineInterpolated($"[yellow]{message}[/]");
        }
    }

    /// <summary>Writes each success message in green.</summary>
    /// <param name="errorMessages">The lines to display.</param>
    public static void ShowSuccessMessage(string[] errorMessages)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        AnsiConsole.MarkupLine(Emoji.Known.BeatingHeart + " [bold green]SUCCESS[/] :beating_heart: ");
        foreach (string message in errorMessages)
        {
            AnsiConsole.MarkupLineInterpolated($"[green]{message}[/]");
        }
    }
}