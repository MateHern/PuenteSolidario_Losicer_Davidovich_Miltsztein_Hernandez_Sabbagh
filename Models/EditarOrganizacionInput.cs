namespace ProgramacionXEfsi_Puente.Models
{
    public class EditarOrganizacionInput
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Calle { get; set; } = string.Empty;
        public int Numero { get; set; }
        public string Localidad { get; set; } = string.Empty;
        public int CodigoPostal { get; set; }
        public int IdProvincia { get; set; }
        public string? NuevaClave { get; set; }
        public string? ConfirmarClave { get; set; }
        public string FotoPerfil { get; set; } = string.Empty;
    }
}
