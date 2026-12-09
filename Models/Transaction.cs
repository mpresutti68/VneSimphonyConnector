using Newtonsoft.Json;

namespace VneSimphonyConnector.Models
{
    internal class VnePaymentDetails
    {
        [JsonProperty("amount")]
        public int Amount { get; set; }

        [JsonProperty("inserted")]
        public int Inserted { get; set; }

        [JsonProperty("rest")]
        public int Rest { get; set; }

        [JsonProperty("status")]
        public string Status { get; set; } = string.Empty;

        [JsonProperty("not_returned")]
        public int NotReturned { get; set; }

        [JsonProperty("cancelled_by")]
        public string CancelledBy { get; set; } = string.Empty;
    }

    internal class VnePaymentStatusResponse
    {
        [JsonProperty("tipo")]
        public int Tipo { get; set; }

        [JsonProperty("req_status")]
        public int ReqStatus { get; set; }

        [JsonProperty("mess")]
        public int? Mess { get; set; }

        [JsonProperty("id")]
        public string Id { get; set; } = string.Empty;

        [JsonProperty("payment_status")]
        public int PaymentStatus { get; set; }

        [JsonProperty("payment_details")]
        public VnePaymentDetails PaymentDetails { get; set; }
    }

    internal class VneCancelResponse
    {
        [JsonProperty("tipo")]
        public int Tipo { get; set; }

        [JsonProperty("req_status")]
        public int ReqStatus { get; set; }

        [JsonProperty("mess")]
        public int? Mess { get; set; }

        [JsonProperty("payment_status")]
        public int PaymentStatus { get; set; }
    }

    internal class TransactionResult
    {
        public string TransactionId { get; set; } = string.Empty;

        public int Requested { get; set; }

        public int Inserted { get; set; }

        public int Dispensed { get; set; }

        public int NotDispensed { get; set; }

        public string Status { get; set; } = string.Empty;

        public string End { get; set; } = string.Empty;
    }
}
