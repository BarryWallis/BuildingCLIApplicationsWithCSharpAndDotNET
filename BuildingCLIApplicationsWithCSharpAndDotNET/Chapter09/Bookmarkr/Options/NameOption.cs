using System.CommandLine;
using System.CommandLine.Parsing;

namespace Bookmarkr09.Options;

/// <summary>Defines the option for supplying one or more bookmark names.</summary>
internal class NameOption : Option<string[]>
{
    /// <summary>Creates the required option for one or more bookmark names.</summary>
    public NameOption() : base("--name", "-n")
    {
        Description = "One or more bookmark names, in URL order";
        Required = true;
        Arity = ArgumentArity.OneOrMore;
        AllowMultipleArgumentsPerToken = true;
        Validators.Add(result =>
        {
            foreach (Token token in result.Tokens)
            {
                if (string.IsNullOrWhiteSpace(token.Value))
                {
                    result.AddError("Bookmark names must not be blank.");
                    break;
                }
            }
        });
    }
}
