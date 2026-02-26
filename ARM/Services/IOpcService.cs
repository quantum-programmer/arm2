using ARM.Models;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ARM.Services
{
    public interface IOpcService
    {
        void RegisterTag(OpcTagModel tagModel);
        void Start();
        void Stop();
        bool IsConnected { get; }
        bool IsEnabled { get; }
        void UpdateConfig(OpcConfig config);
        Task<bool> ReconnectAsync();
    }
}
