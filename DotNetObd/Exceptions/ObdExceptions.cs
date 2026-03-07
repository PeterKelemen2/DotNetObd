namespace DotNetObd.Exceptions
{
    /// <summary>
    /// Base exception for all OBD-II library errors.
    /// </summary>
    public class ObdException : Exception
    {
        public ObdException(string message) : base(message)
        {
        }

        public ObdException(string message, Exception inner) : base(message, inner)
        {
        }
    }

    /// <summary>
    /// Errors related to transport layer (serial/Bluetooth connection).
    /// </summary>
    public class TransportException : ObdException
    {
        public TransportException(string message) : base(message)
        {
        }

        public TransportException(string message, Exception inner) : base(message, inner)
        {
        }
    }

    /// <summary>
    /// Errors returned by the ELM327 device (ERROR, BUS INIT fail, etc.)
    /// </summary>
    public class Elm327Exception : ObdException
    {
        public Elm327Exception(string message) : base(message)
        {
        }

        public Elm327Exception(string message, Exception inner) : base(message, inner)
        {
        }
    }

    /// <summary>
    /// Errors in decoding PID responses or querying unsupported PIDs.
    /// </summary>
    public class PidException : ObdException
    {
        public string? Pid { get; }

        public PidException(string pid, string message) : base(message)
        {
            Pid = pid;
        }

        public PidException(string pid, string message, Exception inner) : base(message, inner)
        {
            Pid = pid;
        }
    }
}