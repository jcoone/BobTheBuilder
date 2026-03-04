using System.Collections.Generic;
using System.Threading.Tasks;

namespace BobTheBuilder.Services;

public interface IBlHostService
{
    /// <summary>
    /// run blhost
    /// </summary>
    /// <param name="fileName"></param>
    /// <param name="args"></param>
    /// <param name="check"></param>
    /// <returns></returns>
    Task<string> RunBlHostAsync(string fileName, string args, bool check = true);
}