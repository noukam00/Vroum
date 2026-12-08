using System;
using System.Text;

namespace Vroum.Business.Services
{
    public class QrCodeService
    {
        public string EncoderDonnees(string typeDocument, string reference, string details)
        {
            string horodatage = DateTime.UtcNow.ToString("yyyyMMddHHmm");
            string brut = $"{typeDocument}|{reference}|{details}|{horodatage}";
            string encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(brut));
            return $"VROUMQR:{encoded}";
        }

        public bool VerifierEtDecoder(string codeQr, out string donneesDecodees)
        {
            donneesDecodees = string.Empty;
            if (string.IsNullOrWhiteSpace(codeQr) || !codeQr.StartsWith("VROUMQR:"))
                return false;

            try
            {
                string base64 = codeQr.Substring("VROUMQR:".Length);
                byte[] bytes = Convert.FromBase64String(base64);
                donneesDecodees = Encoding.UTF8.GetString(bytes);
                var morceaux = donneesDecodees.Split('|');
                return morceaux.Length >= 3;
            }
            catch
            {
                return false;
            }
        }
    }
}