using System;

namespace VneSimphonyConnector.Exceptions
{
    internal class DeviceNotConnectedException : Exception
    {
        public DeviceNotConnectedException()
            : base("Device not connected")
        {
        }
    }
}
