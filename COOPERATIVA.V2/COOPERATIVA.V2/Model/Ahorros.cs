using SQLite;

namespace COOPERATIVA.V2.Model;

[Table("Ahorros")]
public class Ahorros
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string SocioNombre { get; set; } = string.Empty;

    [Indexed]
    public string SocioCedula { get; set; } = string.Empty;

    public string Tipo { get; set; } = string.Empty;

    public decimal Monto { get; set; }

    public DateTime Fecha { get; set; } = DateTime.Today;
}