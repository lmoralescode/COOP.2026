using COOPERATIVA.V2.Model;
using COOPERATIVA.V2.Services;
using COOPERATIVA.V2.ViewsModel;

namespace COOPERATIVA.V2.ViewModels;

public class AhorrosViewsModel : BaseViewsModel
{
    private readonly DatabaseService databaseService;

    public AhorrosViewsModel(DatabaseService databaseService)
    {
        this.databaseService = databaseService;
    }

    public Task<List<Socios>> ObtenerSociosAsync()
    {
        return databaseService.ObtenerSociosAsync();
    }

    public Task<List<Ahorros>> ObtenerMovimientosAsync(string cedula)
    {
        return databaseService.ObtenerMovimientosAhorroAsync(cedula);
    }

    public Task<decimal> ObtenerBalanceAsync(string cedula)
    {
        return databaseService.ObtenerBalanceAhorroAsync(cedula);
    }

    public async Task RegistrarMovimientoAsync(
        Socios socio,
        string tipo,
        decimal monto,
        DateTime fecha)
    {
        var movimiento = new Ahorros
        {
            SocioNombre = socio.NombreCompleto,
            SocioCedula = socio.Cedula,
            Tipo = tipo,
            Monto = monto,
            Fecha = fecha
        };

        await databaseService.RegistrarMovimientoAhorroAsync(movimiento);

        MensajeExito =
            $"{tipo} registrado correctamente por RD$ {monto:N2}.";
    }
}