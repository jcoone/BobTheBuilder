using System.Collections.Generic;
using System.Threading.Tasks;

namespace BobTheBuilder.Services;

public interface IRpibootService
{
    Task<string> RunRpibootAsync(List<string> arguments);
}