using System;

namespace Vroum.Business.Services
{
    public class AuthService
    {
        public bool Authentifier(string identifiant, string motDePasse)
        {
            if (string.IsNullOrWhiteSpace(identifiant) || string.IsNullOrWhiteSpace(motDePasse))
                return false;

            return motDePasse.Length >= 4;
        }
    }
}