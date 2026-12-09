using System;
using System.Threading;
using Micros.PosCore.Extensibility;
using VneSimphonyConnector.Exceptions;
using VneSimphonyConnector.Models;
using VneSimphonyConnector.Source;

namespace VneSimphonyConnector.DialogsContext
{
    internal class PaymentDialogContext : IDisposable
    {
        private volatile bool closeWindow;
        private volatile bool cancelledBeforeProcessing;
        private int safeExitCnt;
        private readonly VneApi api;
        private readonly string transactionId;
        private readonly ExtensibilityAppLogger logger;
        private readonly Thread bgUiThread;
        private readonly CancellationTokenSource cts = new CancellationTokenSource();
        private readonly Translations translations;

        public int Requested { get; set; }

        public int Inserted { get; set; }

        public int Dispensed { get; set; }

        public int NotDispensed { get; set; }

        public string Currency { get; set; } = string.Empty;

        public bool CloseWindow
        {
            get => closeWindow;
            set
            {
                closeWindow = value;
                if (value)
                    cts.Cancel();
            }
        }

        public bool CancelEnabled => Inserted < Requested && Dispensed <= 0 && NotDispensed <= 0;

        public TransactionResult TransactionDetails { get; set; }

        public bool ShowNotDispensedWarning => NotDispensed > 0;

        public PaymentDialogContext(
            VneApi api,
            string transactionId,
            int requestedAmount,
            ExtensibilityAppLogger logger,
            Translations translations)
        {
            this.api = api;
            this.transactionId = transactionId;
            Requested = requestedAmount;
            this.logger = logger;
            this.translations = translations;

            bgUiThread = new Thread(BgUiThreadSrc)
            {
                IsBackground = true
            };
            bgUiThread.Start();
        }

        public string GetRequested() => FormatAmount(Requested);

        public string GetInserted() => Inserted < 0 ? FormatAmount(Requested) : FormatAmount(Inserted);

        public string GetDispensed() => FormatAmount(Dispensed);

        public string GetNotDispensed() => FormatAmount(NotDispensed);

        public string GetCurrency() => Currency;

        public bool GetCloseWindow() => CloseWindow;

        public bool CanCancel() => CancelEnabled;

        public bool GetNotDispensedWarning() => ShowNotDispensedWarning;

        public string GetLblRequested() => translations.LblRequested;

        public string GetLblInserted() => translations.LblInserted;

        public string GetLblDispensed() => translations.LblDispensed;

        public string GetLblNotDispensed() => translations.LblNotDispensed;

        public string GetLblCancel() => translations.LblCancel;

        public string GetLblOk() => translations.LblOk;

        public void BtnCancelClick()
        {
            try
            {
                VneCancelResponse response = api.CancelPayment(transactionId, 2);
                logger.Log((ELogLevel)(-1), $"VNE CancelPayment response: payment_status={response.PaymentStatus}");

                if (response.PaymentStatus == 1)
                {
                    // Cancelled before machine processed it; subsequent polls would return NACK 104
                    cancelledBeforeProcessing = true;
                    TransactionDetails = new TransactionResult
                    {
                        TransactionId = transactionId,
                        Requested = Requested,
                        Inserted = 0,
                        Dispensed = 0,
                        NotDispensed = 0,
                        Status = "deleted",
                        End = "cancelled"
                    };
                    CloseWindow = true;
                }
            }
            catch (VneApiException ex) when (ex.ErrorCode == 104)
            {
                // Already cancelled before processing
                cancelledBeforeProcessing = true;
                TransactionDetails = new TransactionResult
                {
                    TransactionId = transactionId,
                    Requested = Requested,
                    Status = "deleted",
                    End = "cancelled"
                };
                CloseWindow = true;
            }
            catch (Exception ex)
            {
                logger.Log((ELogLevel)(-3), $"Payment dialog cancel error: {ex}");
            }
        }

        public void BtnSafeExitClick()
        {
            if (++safeExitCnt <= 10)
                return;
            logger.LogAlways("Payment window closed by safe exit button");
            CloseWindow = true;
        }

        public void BtnNotDispensedOkClick()
        {
            logger.Log((ELogLevel)(-1), "Payment dialog: Not dispensed OK pressed");
            CloseWindow = true;
        }

        private string FormatAmount(int amount)
        {
            if (amount < 0)
                amount = 0;
            string str = amount.ToString().PadLeft(3, '0');
            return str.Insert(str.Length - 2, ".");
        }

        private void BgUiThreadSrc()
        {
            CancellationToken token = cts.Token;
            while (!token.IsCancellationRequested)
            {
                try
                {
                    VnePaymentStatusResponse poll = api.PollPayment(transactionId);
                    VnePaymentDetails details = poll.PaymentDetails;

                    if (details != null)
                    {
                        if (details.Amount > 0)
                            Requested = details.Amount;

                        Inserted = details.Inserted;
                        Dispensed = details.Rest;

                        if (string.Equals(details.Status, "notCompleted", StringComparison.OrdinalIgnoreCase))
                        {
                            NotDispensed = Math.Max(0, details.Inserted - (details.Amount + details.Rest));
                        }
                        else
                        {
                            NotDispensed = 0;
                        }

                        if (poll.PaymentStatus == 1)
                        {
                            bool isCompleted =
                                string.Equals(details.Status, "completed", StringComparison.OrdinalIgnoreCase) ||
                                string.Equals(details.Status, "notCompleted", StringComparison.OrdinalIgnoreCase);

                            TransactionDetails = new TransactionResult
                            {
                                TransactionId = transactionId,
                                Requested = details.Amount > 0 ? details.Amount : Requested,
                                Inserted = details.Inserted,
                                Dispensed = details.Rest,
                                NotDispensed = NotDispensed,
                                Status = details.Status,
                                End = isCompleted ? "normal" : "cancelled"
                            };
                            break;
                        }
                    }
                }
                catch (VneApiException ex) when (ex.ErrorCode == 104 && cancelledBeforeProcessing)
                {
                    break;
                }
                catch (Exception ex)
                {
                    logger.Log((ELogLevel)(-3), $"Payment dialog background ui thread: {ex}");
                }

                if (token.WaitHandle.WaitOne(500))
                    break;
            }

            if (!token.IsCancellationRequested && NotDispensed == 0)
                CloseWindow = true;
        }

        public void Dispose()
        {
            cts.Cancel();
            if (Thread.CurrentThread != bgUiThread && bgUiThread.IsAlive)
                bgUiThread.Join(500);
            cts.Dispose();
        }
    }
}
