using AxaptaCOMConnector;

namespace IND_CRM_API.Services.Interfaces
{
    public interface IAxaptaSessionManager
    {
        bool CreateOrGetSession(string username, string password, JwtService.JwtTokenInfo tokenInfo);
        /// <summary>Same as CreateOrGetSession, and tells why a failed validation failed.</summary>
        bool CreateOrGetSession(string username, string password, JwtService.JwtTokenInfo tokenInfo, out AxLogonFailureKind failure);
        bool RefreshSessionToken(string username, JwtService.JwtTokenInfo newToken, string oldToken);
        AxaptaComSession GetAxInstanceForUser(string username);
        object CallMethodByUser(string username, string className, string methodName, object args = null);
        IAxaptaContainer CallContainerMethodByUser(string username, string className, string methodName, object[] args = null);
    }
}

