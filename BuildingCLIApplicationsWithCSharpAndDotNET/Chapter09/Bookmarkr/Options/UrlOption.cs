using System.CommandLine;
using System.CommandLine.Parsing;

namespace Bookmarkr09.Options;

/// <summary>Defines the option for supplying one or more bookmark URLs.</summary>
internal class UrlOption : Option<string[]>
{
    /// <summary>Creates the required option for one or more absolute bookmark URLs.</summary>
    public UrlOption() : base("--url", "-u")
    {
        Description = "One or more bookmark URLs, in name order";
        Required = true;
        Arity = ArgumentArity.OneOrMore;
        AllowMultipleArgumentsPerToken = true;
        Validators.Add(static result =>
        {
            foreach (Token token in result.Tokens)
            {
                if (string.IsNullOrWhiteSpace(token.Value))
                {
                    result.AddError("The 'url' option is required.");
                    break;
                }

                else if (!Uri.TryCreate(token.Value, UriKind.Absolute, out _))
                {
                    result.AddError($"Invalid URL: {token.Value}");
                    break;
                }
            }
        });
    }
};