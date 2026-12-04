using System.Security.Cryptography;
using System.Text;

namespace DicomVR.Core.Application.Common
{
    /// <summary>Stable pseudonymous code for a study UID: "EST-" + first 10 hex digits of SHA-256.</summary>
    public static class Pseudonym
    {
        public static string ForStudy(string studyInstanceUid)
        {
            if (string.IsNullOrEmpty(studyInstanceUid))
            {
                return "EST-SIN-UID";
            }

            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.ASCII.GetBytes(studyInstanceUid));
                var sb = new StringBuilder("EST-", 14);
                for (var i = 0; i < 5; i++)
                {
                    sb.Append(hash[i].ToString("X2"));
                }

                return sb.ToString();
            }
        }
    }
}
