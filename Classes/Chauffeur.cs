namespace Vroum.Classes
{
    public class Chauffeur
    {
        public int Id { get; set; }
        public string NomComplet { get; set; } = string.Empty;
        public string Telephone { get; set; } = string.Empty;
        public string NumeroPermis { get; set; } = string.Empty;
        public bool Disponible { get; set; } = true;
    }
}