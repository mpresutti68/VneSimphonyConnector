using System;

namespace VneSimphonyConnector.Exceptions
{
    internal class VneApiException : Exception
    {
        public int ErrorCode { get; }

        public string ErrorMessage { get; }

        public int? ActiveOperation { get; }

        public string ActiveUser { get; }

        public VneApiException(int errorCode, string errorMessage = null, int? activeOperation = null, string activeUser = null)
            : base(BuildMessage(errorCode, errorMessage, activeOperation, activeUser))
        {
            ErrorCode = errorCode;
            ErrorMessage = errorMessage ?? GetDefaultDescription(errorCode);
            ActiveOperation = activeOperation;
            ActiveUser = activeUser;
        }

        private static string BuildMessage(int errorCode, string errorMessage, int? activeOperation, string activeUser)
        {
            string desc = string.IsNullOrWhiteSpace(errorMessage) ? GetDefaultDescription(errorCode) : errorMessage;
            if (errorCode == 110 && activeOperation.HasValue)
            {
                return $"VNE API exception: ({errorCode}) {desc} [operation={activeOperation.Value}, user={activeUser ?? string.Empty}]";
            }
            return $"VNE API exception: ({errorCode}) {desc}";
        }

        public static string GetDefaultDescription(int code)
        {
            switch (code)
            {
                case 100: return "Generic error in request packet structure";
                case 101: return "Unknown 'tipo' parameter in request packet";
                case 102: return "Generic error while handling request";
                case 103: return "Error while handling receipt/withdrawal request";
                case 104: return "Unknown 'id' parameter in request packet";
                case 105: return "Cannot accept new receipt: pending receipt already present";
                case 106: return "Cannot perform withdrawal: denomination not available";
                case 107: return "Cannot logout: payment operation still in progress";
                case 108: return "Invalid username or password";
                case 110: return "Cannot process new request: another operation is in progress";
                case 113: return "Cannot cancel POS payment";
                case 114: return "Cannot cancel pending receipt: user mismatch";
                case 120: return "Authentication failed (invalid authKey)";
                case 165: return "Payment cannot be refunded or already fully refunded";
                default: return "Unknown VNE error";
            }
        }
    }
}
