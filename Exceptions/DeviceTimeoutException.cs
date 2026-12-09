using System;

namespace VneSimphonyConnector.Exceptions
{
    internal class DeviceTimeoutException : Exception
    {
        public DeviceTimeoutException()
            : base("Timeout exception")
        {
        }
    }
}
