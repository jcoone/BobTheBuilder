using System.Threading.Tasks;

namespace BobTheBuilder.Services;

public interface IUsbService
{
    Task<bool> IsDeviceConnectedAsync();
}