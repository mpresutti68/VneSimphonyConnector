using System;
using System.Collections.Generic;

namespace VneSimphonyConnector.Models
{
    internal class Settings
    {
        public string IpAddress { get; set; } = string.Empty;

        public string OpName { get; set; } = string.Empty;

        public string AuthKey { get; set; } = string.Empty;

        public bool Test { get; set; } = false;

        public int PaymentNumber { get; set; } = 101;

        public int RoundingPoint { get; set; }

        public string CultureRequestedAmount { get; set; } = string.Empty;

        public string CultureInsertedAmount { get; set; } = string.Empty;

        public bool Refundable { get; set; } = true;

        public void Parse(string settings)
        {
            if (string.IsNullOrWhiteSpace(settings))
                return;

            var map = ParseKeyValues(settings);

            if (map.TryGetValue("ip_address", out string ipAddress))
                IpAddress = ipAddress.Trim();
            if (map.TryGetValue("op_name", out string opName))
                OpName = opName.Trim();
            if (map.TryGetValue("username", out string username) && string.IsNullOrEmpty(OpName))
                OpName = username.Trim();
            if (map.TryGetValue("auth_key", out string authKey))
                AuthKey = authKey.Trim();
            if (map.TryGetValue("payment_number", out string paymentRaw) && int.TryParse(paymentRaw.Trim(), out int paymentNumber))
                PaymentNumber = paymentNumber;
            if (map.TryGetValue("rounding_point", out string roundingRaw) && int.TryParse(roundingRaw.Trim(), out int roundingPoint))
                RoundingPoint = roundingPoint;
            if (map.TryGetValue("culture_requested_amount", out string cultureReq))
                CultureRequestedAmount = cultureReq.Trim();
            if (map.TryGetValue("culture_inserted_amount", out string cultureIns))
                CultureInsertedAmount = cultureIns.Trim();
            if (map.TryGetValue("refundable", out string refundableRaw))
                Refundable = refundableRaw.Trim() != "0";
            if (map.TryGetValue("test", out string testRaw))
                Test = testRaw.Trim() == "1";
        }

        private static Dictionary<string, string> ParseKeyValues(string content)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] lines = content.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";"))
                    continue;

                int sepIndex = line.IndexOf('=');
                if (sepIndex <= 0)
                    continue;

                string key = line.Substring(0, sepIndex).Trim();
                string value = line.Substring(sepIndex + 1);
                if (!result.ContainsKey(key))
                    result[key] = value;
            }
            return result;
        }
    }
}
