using System;

namespace DicomVR.Core.Application.Common
{
    /// <summary>The input is not a study the system can load. Messages never include personal data.</summary>
    public class InvalidStudyException : Exception
    {
        public InvalidStudyException(string message)
            : base(message)
        {
        }

        public InvalidStudyException(string message, Exception inner)
            : base(message, inner)
        {
        }
    }
}
