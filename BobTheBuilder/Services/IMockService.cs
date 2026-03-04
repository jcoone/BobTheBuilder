using System.Threading.Tasks;

namespace BobTheBuilder.Services;

public interface IMockService
{
    Task<string> MockRunBlhostAsync(string arguments);
}
