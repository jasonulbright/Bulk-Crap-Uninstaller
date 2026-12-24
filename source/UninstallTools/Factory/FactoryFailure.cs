/*
    Apache License Version 2.0
*/

using System;

namespace UninstallTools.Factory
{
    /// <summary>
    /// A source of installed applications that could not be read while the application list was built.
    /// </summary>
    public sealed class FactoryFailure
    {
        public FactoryFailure(string source, Exception error)
        {
            Source = source;
            Error = error;
        }

        /// <summary>
        /// Type name of the factory that failed.
        /// </summary>
        public string Source { get; }

        public Exception Error { get; }
    }
}
