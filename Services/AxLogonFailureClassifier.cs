using System;

namespace IND_CRM_API.Services
{
    /// <summary>Why an Axapta logon did not produce a validated session.</summary>
    public enum AxLogonFailureKind
    {
        /// <summary>The session was validated.</summary>
        None = 0,

        /// <summary>Axapta rejected the user or the password.</summary>
        InvalidCredentials = 1,

        /// <summary>Axapta, its SQL database or the Business Connector could not be reached.</summary>
        AxUnavailable = 2,

        /// <summary>The API failed after Axapta validated the session (credential cache).</summary>
        Internal = 3
    }

    /// <summary>
    /// Tells a rejected credential apart from an Axapta outage in a Logon2 or smoke-test failure, so a
    /// login route can answer 401 only when the credentials are really wrong. Pure and stateless.
    /// </summary>
    public static class AxLogonFailureClassifier
    {
        // Fragments of the Business Connector messages for a rejected user or password (Spanish and
        // English clients). Logon2 prefixes every rejection of the user ("La contrasena del usuario
        // 'X' es incorrecta", "El usuario 'X' no existe") with "Error de inicio de sesion"; the
        // fragments skip the accents. Matching is case-insensitive.
        private static readonly string[] CredentialMarkers =
        {
            "error de inicio de sesi",
            "contrase",
            "password",
            "user does not exist",
            "unknown user"
        };

        // Fragments of a database or driver failure. They win over the credential markers because a
        // SQL error text may quote the technical SQL login, which is not the Axapta user.
        private static readonly string[] OutageMarkers =
        {
            "error de sql",
            "sql error",
            "odbc",
            "dbnetlib"
        };

        /// <summary>
        /// Classifies the exception of a failed logon. Only a message that names the user or the
        /// password, and is not a SQL error, is a credential failure; any other error (SQL, AOS,
        /// COM) is an outage.
        /// </summary>
        public static AxLogonFailureKind Classify(Exception failure)
        {
            var credentials = false;
            for (var current = failure; current != null; current = current.InnerException)
            {
                var message = current.Message;
                if (string.IsNullOrEmpty(message))
                    continue;

                if (ContainsAny(message, OutageMarkers))
                    return AxLogonFailureKind.AxUnavailable;

                credentials = credentials || ContainsAny(message, CredentialMarkers);
            }

            return credentials ? AxLogonFailureKind.InvalidCredentials : AxLogonFailureKind.AxUnavailable;
        }

        // True when the text contains one of the fragments, ignoring case.
        private static bool ContainsAny(string text, string[] fragments)
        {
            foreach (var fragment in fragments)
            {
                if (text.IndexOf(fragment, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }
    }
}
