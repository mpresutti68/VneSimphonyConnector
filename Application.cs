using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Micros.Ops;
using Micros.Ops.Extensibility;
using Micros.PosCore.Extensibility;
using Micros.PosCore.Extensibility.UserInterface;
using VneSimphonyConnector.DialogsContext;
using VneSimphonyConnector.Models;
using VneSimphonyConnector.Source;

namespace VneSimphonyConnector
{
    public class Application : OpsExtensibilityApplication
    {
        private readonly Settings settings = new Settings();
        private readonly VneApi api;
        private readonly Translations translations = new Translations();

        public Application(IExecutionContext context)
            : base(context)
        {
            Logger.LogAlways("VNE DLL init");
            settings.Parse(DataStore.ReadExtensionApplicationContentTextByNameKey(OpsContext.RvcID, ApplicationName, "Settings"));
            ReadDataExtension();
            api = new VneApi(settings.IpAddress, settings.OpName, settings.AuthKey, Logger);
            translations.Parse(DataStore.ReadExtensionApplicationContentTextByNameKey(OpsContext.RvcID, ApplicationName, "Translations"));
            translations.Initialize(GetCurrentLanguage());
        }

        private void ReadDataExtension()
        {
            int wksid = OpsContext.WorkstationID;
            const string table = "Workstation";

            const string colIp = "VNE_ipaddress";
            const string colOpName = "VNE_opname";
            const string colAuthKey = "VNE_authkey";
            const string colPayment = "VNE_payment_number";
            const string colCultureInfo = "VNE_culture_requested_amount";

            string[] campi = DataStore.ReadExtensionDataValues(table);
            if (campi == null || campi.Length == 0)
            {
                return;
            }

            bool HasColumn(string columnName) =>
                campi.Contains(columnName, StringComparer.OrdinalIgnoreCase);

            string TryRead(string columnName) =>
                HasColumn(columnName)
                    ? DataStore.ReadExtensionDataValue(table, columnName, wksid)
                    : null;

            string ip = TryRead(colIp);
            if (!string.IsNullOrWhiteSpace(ip))
            {
                settings.IpAddress = ip.Trim();
            }

            string opName = TryRead(colOpName);
            if (!string.IsNullOrWhiteSpace(opName))
            {
                settings.OpName = opName.Trim();
            }

            string authKey = TryRead(colAuthKey);
            if (!string.IsNullOrWhiteSpace(authKey))
            {
                settings.AuthKey = authKey.Trim();
            }

            string paymentRaw = TryRead(colPayment);
            if (!string.IsNullOrWhiteSpace(paymentRaw) && int.TryParse(paymentRaw.Trim(), out int paymentNumber))
            {
                settings.PaymentNumber = paymentNumber;
            }

            string cultureInfo = TryRead(colCultureInfo);
            if (!string.IsNullOrWhiteSpace(cultureInfo))
            {
                settings.CultureRequestedAmount = cultureInfo.Trim();
            }
        }

        private int CheckPaymentNumber(object paymethod)
        {
            if (paymethod != null && int.TryParse(paymethod.ToString(), out int paymentNumber))
            {
                return paymentNumber;
            }

            Logger.Log((ELogLevel)(-1), "Payment number parsing failed, keeping current value");
            return settings.PaymentNumber;
        }

        [ExtensibilityMethod]
        public void DoPaymentExtensionMethod()
        {
            DoPaymentExtensionMethod(null);
        }

        [ExtensibilityMethod]
        public void DoPaymentExtensionMethod(object paymethod)
        {
            try
            {
                int paymentNumber = CheckPaymentNumber(paymethod);
                Logger.LogAlways($"DoPaymentExtensionMethod with culture {OpsContext.CurrentCultureInfo} with total due {OpsContext.CheckTotalDue}");

                var culture = new CultureInfo(
                    string.IsNullOrEmpty(settings.CultureRequestedAmount)
                        ? OpsContext.CurrentCultureInfo
                        : settings.CultureRequestedAmount);

                if (!double.TryParse(OpsContext.CheckTotalDue, NumberStyles.Any, culture, out double result))
                {
                    Logger.Log((ELogLevel)(-1), "Parsing amount failed");
                    return;
                }

                if (result <= 0.0)
                {
                    Logger.Log((ELogLevel)(-1), "No amount provided " + OpsContext.CheckTotalDue);
                    return;
                }

                int amount = (int)Math.Round(result * 100.0, MidpointRounding.AwayFromZero);
                if (settings.RoundingPoint > 0)
                {
                    int original = amount;
                    amount = (int)(Math.Round((double)amount / settings.RoundingPoint) * settings.RoundingPoint);
                    if (original != amount)
                        Logger.Log((ELogLevel)(-1), $"Payment amount rounded from {original} to {amount}");
                }

                if (!settings.Test)
                {
                    Logger.Log((ELogLevel)(-1), $"Starting VNE payment for {amount}");
                    string transactionId;
                    try
                    {
                        transactionId = api.StartPayment(amount, settings.Refundable, false);
                    }
                    catch (Exception ex)
                    {
                        Logger.Log((ELogLevel)(-3), ex.Message);
                        OpsContext.ShowError(ex.Message);
                        return;
                    }

                    using (var paymentDialogContext = new PaymentDialogContext(api, transactionId, amount, Logger, translations))
                    {
                        var dialogParameters = new ExtensibilityInPlaceHtmlDialogParameters
                        {
                            HTML = GetHtmlDialogFromResource("PaymentDialog"),
                            Context = paymentDialogContext
                        };
                        OpsContext.ShowExtensibilityHtmlDialog(dialogParameters);

                        if (paymentDialogContext.TransactionDetails == null)
                        {
                            OpsContext.ShowError("Transaction window closed forcefully");
                            return;
                        }

                        if (!string.Equals(paymentDialogContext.TransactionDetails.End, "normal", StringComparison.OrdinalIgnoreCase))
                            return;
                    }
                }

                if (paymentNumber != 0)
                {
                    CloseCheck((double)amount / 100.0, paymentNumber);
                }
            }
            catch (Exception ex)
            {
                Logger.Log((ELogLevel)(-3), $"Unhandled exception {ex.Message} - {ex}");
                throw;
            }
        }

        private void CloseCheck(double importo, int paymentNumber)
        {
            CultureInfo provider = string.IsNullOrEmpty(settings.CultureInsertedAmount)
                ? CultureInfo.CurrentCulture
                : new CultureInfo(settings.CultureInsertedAmount);

            string str = importo.ToString("F2", provider) ?? string.Empty;
            Logger.Log((ELogLevel)(-1), "Closed payment with " + str);
            OpsContext.ProcessCommand(new OpsCommand
            {
                Command = (OpsCommandType)2008,
                Number = (long)paymentNumber,
                Arguments = "Cash:Cash $ " + str
            });
        }

        private string GetCurrentLanguage()
        {
            try
            {
                object container = OpsContext.Container;
                string str = container?.GetType().GetProperty("Language")?.GetValue(container)?.ToString();
                Logger.LogAlways("Language: " + str);
                return str?.Split('-')[0] ?? "en";
            }
            catch
            {
                return "en";
            }
        }

        public override void Destroy()
        {
            api?.Dispose();
            base.Destroy();
        }

        private string GetHtmlDialogFromResource(string dialogName)
        {
            string name = $"VneSimphonyConnector.Dialogs.{dialogName}.html";
            using (Stream manifestResourceStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                using (var streamReader = new StreamReader(manifestResourceStream))
                    return streamReader.ReadToEnd();
            }
        }
    }
}
