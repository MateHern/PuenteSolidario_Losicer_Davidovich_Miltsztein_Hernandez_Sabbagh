namespace ProgramacionXEfsi_Puente.Models
{
    public class Organizacion
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Direccion { get; set; } = string.Empty;
        public string Barrio { get; set; } = string.Empty;
        public string Telefono { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Necesidades { get; set; } = string.Empty;
        public bool EsAprobado { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Clave { get; set; } = string.Empty;

        public string Calle { get; set; } = string.Empty;
        public int Numero { get; set; }
        public string Localidad { get; set; } = string.Empty;
        public int CodigoPostal { get; set; }
        public string Provincia { get; set; } = string.Empty;
        public int IdProvincia { get; set; }

        public string FotoPerfil { get; set; } = string.Empty;

        public string UbicacionCompleta => string.Join(", ", new[]
        {
            !string.IsNullOrWhiteSpace(Direccion) ? Direccion : null,
            !string.IsNullOrWhiteSpace(Localidad) ? Localidad : Barrio,
            !string.IsNullOrWhiteSpace(Provincia) ? Provincia : null,
            CodigoPostal > 0 ? CodigoPostal.ToString() : null,
            "Argentina"
        }.Where(parte => !string.IsNullOrWhiteSpace(parte)));
    }
}
