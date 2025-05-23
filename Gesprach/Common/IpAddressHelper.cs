using System.Net;

namespace Gesprach.Common
{
    public class IpAddressHelper
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public IpAddressHelper(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        /// <summary>
        /// 取得當前 IP 位址 (IPv4)
        /// </summary>
        /// <returns></returns>
        public string GetIpAddress()
        {
            // X-Forwarded-For 
            if (_httpContextAccessor.HttpContext.Request.Headers.ContainsKey("X-Forwarded-For"))
            {
                var forwardedFor = _httpContextAccessor.HttpContext.Request.Headers["X-Forwarded-For"].ToString();
                // 可能包含多個 IP 地址，第一個是原始客戶端 IP
                return forwardedFor.Split(',')[0].Trim();
            }

            IPAddress ipAddress = _httpContextAccessor.HttpContext.Connection.RemoteIpAddress;
            if (ipAddress == null)
            {
                return null;
            }

            if (ipAddress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
            {
                // IPv6-mapped IPv4 
                if (ipAddress.IsIPv4MappedToIPv6)
                {
                    return ipAddress.MapToIPv4().ToString();
                }

                // IPv6
                return null;
            }
            else if (ipAddress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                // IPv4
                return ipAddress.ToString();
            }
            else
            {
                return null;
            }
        }
    }
}
