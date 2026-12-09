using System;
using System.Collections.Generic;

namespace VneSimphonyConnector.Models
{
    internal class Translations
    {
        public string LblRequested { get; set; }

        public string LblInserted { get; set; }

        public string LblDispensed { get; set; }

        public string LblNotDispensed { get; set; }

        public string LblCancel { get; set; }

        public string LblOk { get; set; }

        public void Parse(string translations)
        {
            if (string.IsNullOrWhiteSpace(translations))
                return;

            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string[] lines = translations.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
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
                if (!map.ContainsKey(key))
                    map[key] = value;
            }

            LblRequested = map.TryGetValue("lbl_requested", out string req) ? req : string.Empty;
            LblInserted = map.TryGetValue("lbl_inserted", out string ins) ? ins : string.Empty;
            LblDispensed = map.TryGetValue("lbl_dispensed", out string disp) ? disp : string.Empty;
            LblNotDispensed = map.TryGetValue("lbl_not_dispensed", out string notDisp) ? notDisp : string.Empty;
            LblCancel = map.TryGetValue("lbl_cancel", out string cancel) ? cancel : string.Empty;
            LblOk = map.TryGetValue("lbl_ok", out string ok) ? ok : string.Empty;
        }

        public void Initialize(string lang)
        {
            switch (lang)
            {
                case "it":
                    LblRequested = string.IsNullOrEmpty(LblRequested) ? "Richiesto:" : LblRequested;
                    LblInserted = string.IsNullOrEmpty(LblInserted) ? "Inserito:" : LblInserted;
                    LblDispensed = string.IsNullOrEmpty(LblDispensed) ? "Erogato:" : LblDispensed;
                    LblNotDispensed = string.IsNullOrEmpty(LblNotDispensed) ? "Non erogato:" : LblNotDispensed;
                    LblCancel = string.IsNullOrEmpty(LblCancel) ? "Annulla" : LblCancel;
                    LblOk = string.IsNullOrEmpty(LblOk) ? "OK" : LblOk;
                    break;
                case "es":
                    LblRequested = string.IsNullOrEmpty(LblRequested) ? "Solicitado:" : LblRequested;
                    LblInserted = string.IsNullOrEmpty(LblInserted) ? "Insertado:" : LblInserted;
                    LblDispensed = string.IsNullOrEmpty(LblDispensed) ? "Dispensado:" : LblDispensed;
                    LblNotDispensed = string.IsNullOrEmpty(LblNotDispensed) ? "No dispensado:" : LblNotDispensed;
                    LblCancel = string.IsNullOrEmpty(LblCancel) ? "Cancelar" : LblCancel;
                    LblOk = string.IsNullOrEmpty(LblOk) ? "OK" : LblOk;
                    break;
                default:
                    LblRequested = string.IsNullOrEmpty(LblRequested) ? "Requested:" : LblRequested;
                    LblInserted = string.IsNullOrEmpty(LblInserted) ? "Inserted:" : LblInserted;
                    LblDispensed = string.IsNullOrEmpty(LblDispensed) ? "Dispensed:" : LblDispensed;
                    LblNotDispensed = string.IsNullOrEmpty(LblNotDispensed) ? "Not dispensed:" : LblNotDispensed;
                    LblCancel = string.IsNullOrEmpty(LblCancel) ? "Cancel" : LblCancel;
                    LblOk = string.IsNullOrEmpty(LblOk) ? "OK" : LblOk;
                    break;
            }
        }
    }
}
