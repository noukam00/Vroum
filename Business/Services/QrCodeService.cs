using System;
using System.Text;

namespace Vroum.Business.Services
{
    public class QrCodeService
    {
        public string EncoderDonnees(string typeDocument, string reference, string details)
        {
            string brut = $"{typeDocument}|{reference}|{details}";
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
                return donneesDecodees.Contains("|");
            }
            catch
            {
                return false;
            }
        }
    }
}