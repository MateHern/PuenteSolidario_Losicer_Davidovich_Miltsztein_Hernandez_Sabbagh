namespace ProgramacionXEfsi_Puente.Models
{
    public class EditarPerfilInput
    {
        public int Id { get; set; }
        public string? NombreUsuario { get; set; }
        public string? Email { get; set; }
        public string? Telefono { get; set; }
        public string? NuevaClave { get; set; }
        public string? ConfirmarClave { get; set; }
        public string FotoPerfil { get; set; } = string.Empty;
    }
}
