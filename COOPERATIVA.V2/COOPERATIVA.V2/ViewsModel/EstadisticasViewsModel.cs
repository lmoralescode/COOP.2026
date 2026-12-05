
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using COOPERATIVA.V2.Services;
using System.Globalization;

namespace COOPERATIVA.V2.ViewsModel;

public partial class EstadisticasViewsModel : BaseViewsModel
{
    private readonly DatabaseService _databaseService;

    private readonly CultureInfo culturaDominicana =
        new("es-DO");

    [ObservableProperty]
    private int totalSocios;

    [ObservableProperty]
    private int prestamosActivos;

    [ObservableProperty]
    private string ahorrosAcumuladosTexto = "RD$ 0.00";

    [ObservableProperty]
    private string totalPagosTexto = "RD$ 0.00";

    [ObservableProperty]
    private string totalDepositosTexto = "RD$ 0.00";

    [ObservableProperty]
    private string totalRetirosTexto = "RD$ 0.00";

    [ObservableProperty]
    private string totalPrestadoTexto = "RD$ 0.00";

    [ObservableProperty]
    private string saldoPendienteTexto = "RD$ 0.00";

    [ObservableProperty]
    private double porcentajeDepositos;

    [ObservableProperty]
    private double porcentajeRetiros;

    [ObservableProperty]
    private string mensajeError = string.Empty;

    [ObservableProperty]
    private bool cargando;

    public EstadisticasViewsModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    // CARGAR LAS ESTADÍSTICAS FINANCIERAS.
    [RelayCommand]
    private async Task CargarEstadisticasAsync()
    {
        if (Cargando)
            return;

        try
        {
            Cargando = true;
            MensajeError = string.Empty;

            int pagosEliminados =
                await _databaseService.LimpiarPagosAsync();

            var estadisticas = await _databaseService
                .ObtenerEstadisticasFinancierasAsync();

            await _databaseService.LimpiarMovimientosAhorroAsync();

            TotalSocios = estadisticas.TotalSocios;

            PrestamosActivos = estadisticas.PrestamosActivos;

            AhorrosAcumuladosTexto =
                FormatearMonto(estadisticas.AhorrosAcumulados);

            TotalPagosTexto =
                FormatearMonto(estadisticas.TotalPagos);

            TotalDepositosTexto =
                FormatearMonto(estadisticas.TotalDepositos);

            TotalRetirosTexto =
                FormatearMonto(estadisticas.TotalRetiros);

            TotalPrestadoTexto =
                FormatearMonto(estadisticas.TotalPrestado);

            SaldoPendienteTexto =
                FormatearMonto(estadisticas.SaldoPendiente);

            // CALCULAR LOS PORCENTAJES DE MOVIMIENTOS.
            decimal totalMovimientos =
                estadisticas.TotalDepositos +
                estadisticas.TotalRetiros;

            if (totalMovimientos > 0)
            {
                PorcentajeDepositos = (double)(
                    estadisticas.TotalDepositos / totalMovimientos);

                PorcentajeRetiros = (double)(
                    estadisticas.TotalRetiros / totalMovimientos);
            }
            else
            {
                PorcentajeDepositos = 0;
                PorcentajeRetiros = 0;
            }

            MensajeExito = "Estadísticas actualizadas correctamente.";
        }
        catch (Exception ex)
        {
            MensajeError =
                $"No fue posible cargar las estadísticas: {ex.Message}";
        }
        finally
        {
            Cargando = false;
        }

    }

    // FORMATEAR LOS VALORES MONETARIOS.
    private string FormatearMonto(decimal monto)
    {
        return monto.ToString(
            "C2",
            culturaDominicana);
    }
}
