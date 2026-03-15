namespace DotNetObd.Exceptions
{
    /// <summary>
    /// Base exception for all OBD-II library errors.
    /// </summary>
    public class ObdException : Exception
    {
        /// <param name="message">Error message.</param>
        public ObdException(string message) : base(message) { }
        /// <param name="message">Error message.</param>
        /// <param name="inner">The exception that caused this one.</param>
        public ObdException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>
    /// Errors related to transport layer (serial/Bluetooth connection).
    /// </summary>
    public class TransportException : ObdException
    {
        /// <param name="message">Error message.</param>
        public TransportException(string message) : base(message) { }
        /// <param name="message">Error message.</param>
        /// <param name="inner">The exception that caused this one.</param>
        public TransportException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>
    /// Errors returned by the ELM327 device (ERROR, BUS INIT fail, etc.)
    /// </summary>
    public class Elm327Exception : ObdException
    {
        /// <param name="message">Error message.</param>
        public Elm327Exception(string message) : base(message) { }
        /// <param name="message">Error message.</param>
        /// <param name="inner">The exception that caused this one.</param>
        public Elm327Exception(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>
    /// Errors in decoding PID responses or querying unsupported PIDs.
    /// </summary>
    public class PidException : ObdException
    {
        /// <summary>The PID code that triggered this exception.</summary>
        public string? Pid { get; }

        /// <param name="pid">The PID code that triggered this exception.</param>
        /// <param name="message">Error message.</param>
        public PidException(string pid, string message) : base(message) { Pid = pid; }
        /// <param name="pid">The PID code that triggered this exception.</param>
        /// <param name="message">Error message.</param>
        /// <param name="inner">The exception that caused this one.</param>
        public PidException(string pid, string message, Exception inner) : base(message, inner) { Pid = pid; }

    }
}