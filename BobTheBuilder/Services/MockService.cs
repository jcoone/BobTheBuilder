using System.Threading.Tasks;

namespace BobTheBuilder.Services;
// this is junk to test our interface 
public class MockService : IMockService
{
    public async Task<string> MockRunBlhostAsync(string arguments)
    {
        // Simulate some asynchronous work, like a network request or file I/O
        await Task.Delay(2000); // Wait for 2 seconds

        // Return mock data based on the arguments
        if (arguments.Contains("get-property"))
        {
            return $"Mock blhost.exe output for 'get-property {arguments}':\n" +
                   "Property: Version\n" +
                   "Value: 1.2.3\n" +
                   "Status: Success";
        }
        else if (arguments.Contains("flash-image"))
        {
            return $"Mock blhost.exe output for 'flash-image {arguments}':\n" +
                   "Flashing image...\n" +
                   "Progress: 50%\n" +
                   "Progress: 100%\n" +
                   "Status: Image flashed successfully.";
        }
        else
        {
            return $"Mock blhost.exe output for '{arguments}':\n" +
                   "Generic command executed.\n" +
                   "Status: Command completed.";
        }
    }
}
