using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Micros.PosCore.Extensibility;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using VneSimphonyConnector.Exceptions;
using VneSimphonyConnector.Models;

namespace VneSimphonyConnector.Source
{
    internal class VneApi : IDisposable
    {
        private readonly ExtensibilityAppLogger logger;
        private readonly HttpClient httpClient;
        private bool disposed;

        public string IpAddress { get; set; }

        public string OpName { get; set; }

        public string AuthKey { get; set; }

        public VneApi(
            string ipAddress,
            string opName,
            string authKey,
            ExtensibilityAppLogger logger)
        {
            IpAddress = ipAddress;
            OpName = opName;
            AuthKey = authKey;
            this.logger = logger;

            var handler = new HttpClientHandler
            {
                // VNE devices on local POS networks typically use self-signed HTTPS certificates
                ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
            };

            httpClient = new HttpClient(handler)
            {
                Timeout = TimeSpan.FromSeconds(5.0)
            };
        }

        private async Task<JObject> ExecuteHttpCommand(JObject payload, bool retryOnTimeout = true)
        {
            string requestUri = $"https://{IpAddress}/selfcashapi/";
            string json = payload.ToString(Formatting.None);

            HttpResponseMessage httpResponseMessage;
            try
            {
                using (var request = new HttpRequestMessage(HttpMethod.Post, requestUri))
                {
                    request.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    httpResponseMessage = await httpClient.SendAsync(request).ConfigureAwait(false);
                }
            }
            catch (HttpRequestException ex)
            {
                if (ex.InnerException is WebException innerException &&
                    innerException.Status == WebExceptionStatus.ConnectFailure)
                {
                    throw new DeviceNotConnectedException();
                }
                throw;
            }
            catch (TaskCanceledException)
            {
                if (retryOnTimeout)
                {
                    logger?.Log((ELogLevel)(-2), "VNE API: request timed out after 5s, retrying once as required by protocol");
                    return await ExecuteHttpCommand(payload, false).ConfigureAwait(false);
                }
                throw new DeviceTimeoutException();
            }

            using (httpResponseMessage)
            {
                if (httpResponseMessage.StatusCode != HttpStatusCode.OK)
                {
                    throw new VneApiException(
                        (int)(1000 + httpResponseMessage.StatusCode),
                        httpResponseMessage.ReasonPhrase);
                }

                string body = await httpResponseMessage.Content.ReadAsStringAsync().ConfigureAwait(false);
                JObject jobject = JObject.Parse(body);
                int reqStatus = jobject["req_status"]?.ToObject<int>() ?? 0;

                if (reqStatus == 2)
                {
                    int messCode = jobject["mess"]?.ToObject<int>() ?? -1;
                    int? activeOp = jobject["operation"]?.ToObject<int?>();
                    string activeUser = jobject["user"]?.ToObject<string>();
                    throw new VneApiException(messCode, null, activeOp, activeUser);
                }

                return jobject;
            }
        }

        private JObject ExecuteHttpCommandSync(JObject payload, bool retryOnTimeout = true)
        {
            return Task.Run(() => ExecuteHttpCommand(payload, retryOnTimeout)).GetAwaiter().GetResult();
        }

        private void AppendOptionalOpName(JObject payload)
        {
            if (!string.IsNullOrWhiteSpace(OpName))
            {
                payload["opName"] = OpName;
            }
        }

        public string StartPayment(int amount, bool refundable = true, bool creditCard = false)
        {
            var payload = new JObject
            {
                ["tipo"] = 1,
                ["importo"] = amount,
                ["refundable"] = refundable ? 1 : 0,
                ["credit_card"] = creditCard ? 1 : 0
            };

            AppendOptionalOpName(payload);

            if (!string.IsNullOrWhiteSpace(AuthKey))
            {
                payload["authKey"] = AuthKey;
            }

            JObject response = ExecuteHttpCommandSync(payload);
            string id = response["id"]?.ToObject<string>();
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new VneApiException(102, "Missing transaction id in StartPayment response");
            }

            return id;
        }

        public VnePaymentStatusResponse PollPayment(string transactionId)
        {
            var payload = new JObject
            {
                ["tipo"] = 2,
                ["id"] = transactionId
            };

            AppendOptionalOpName(payload);

            JObject response = ExecuteHttpCommandSync(payload);
            return response.ToObject<VnePaymentStatusResponse>();
        }

        public VneCancelResponse CancelPayment(string transactionId, int tipoAnnullamento = 2)
        {
            var payload = new JObject
            {
                ["tipo"] = 3,
                ["id"] = transactionId,
                ["tipo_annullamento"] = tipoAnnullamento
            };

            AppendOptionalOpName(payload);

            JObject response = ExecuteHttpCommandSync(payload);
            return response.ToObject<VneCancelResponse>();
        }

        public void Dispose()
        {
            if (disposed)
                return;
            disposed = true;
            httpClient?.Dispose();
        }
    }
}
