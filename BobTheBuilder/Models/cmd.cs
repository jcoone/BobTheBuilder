namespace BobTheBuilder.Models;

public class cmd
{
    public required string cmdText { get; set; }
    public required string hostFile { get; set; }
    public required string args  { get; set; }
    public bool check  { get; set; }

    public cmd(string _cmdText, string _hostFile, string _args, bool _check)
    {
        cmdText = _cmdText;
        hostFile = _hostFile;
        args = _args;
        check = _check;
    }

}

