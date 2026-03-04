using System.Collections.Generic;

namespace BobTheBuilder.Models;

public static class BlHostCommands
{
    public static List<string> GetVersion => new List<string> { "get-property", "1" };

    public static List<string> GetPartNumber => new List<string> { "get-property", "2" };

    public static List<string> FlashImage(string imagePath)
    {
        return new List<string> { "flash-image", $"\"{imagePath}\"", "erase", "all" };
    }

    public static List<string> ResetDevice => new List<string> { "reset" };
}