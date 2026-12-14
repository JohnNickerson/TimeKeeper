using CommandLine;

namespace AssimilationSoftware.TimeKeeper.CLI.Options
{
    [Verb("commit", HelpText = "Commits in-progress changes and updates the primary data file.")]
    public class CommitOptions : GeneralOptions
    {

    }
}
