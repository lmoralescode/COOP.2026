using SQLite;

namespace COOPERATIVA.V2.Model;

[Table("Socios")]
public class Socios
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public string Apellidos { get; set; } = string.Empty;

    [Ignore]
    public string NombreCompleto =>
        $"{Nombre} {Apellidos}".Trim();

    [Unique]
    public string Cedula { get; set; } = string.Empty;

    public string Telefono { get; set; } = string.Empty;

    public string Direccion { get; set; } = string.Empty;

    public string Correo { get; set; } = string.Empty;

    public string Clave { get; set; } = string.Empty;

    public DateTime FechaNacimiento { get; set; }

    public DateTime FechaIngreso { get; set; } = DateTime.Today;

    public string TipoSocio { get; set; } = "Regular";

    public string Estado { get; set; } = "Activo";

    public string Rol { get; set; } = "Usuario";
}