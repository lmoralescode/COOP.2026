
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using COOPERATIVA.V2.Model;
using COOPERATIVA.V2.Services;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace COOPERATIVA.V2.ViewsModel;

public partial class RecordatoriosViewsModel : ObservableObject
{
    private readonly DatabaseService _databaseService;

    public ObservableCollection<RecordatorioCuota> Recordatorios { get; } = new();

    private int totalProximas;
    public int TotalProximas
    {
        get => totalProximas;
        set => SetProperty(ref totalProximas, value);
    }

    private int totalVencidas;
    public int TotalVencidas
    {
        get => totalVencidas;
        set => SetProperty(ref totalVencidas, value);
    }

    private int totalPagadas;
    public int TotalPagadas
    {
        get => totalPagadas;
        set => SetProperty(ref totalPagadas, value);
    }

    private decimal montoVencido;
    public decimal MontoVencido
    {
        get => montoVencido;
        set => SetProperty(ref montoVencido, value);
    }

    private decimal montoProximo;
    public decimal MontoProximo
    {
        get => montoProximo;
        set => SetProperty(ref montoProximo, value);
    }

    private bool estaCargando;
    public bool EstaCargando
    {
        get => estaCargando;
        set => SetProperty(ref estaCargando, value);
    }

    private string mensaje = string.Empty;
    public string Mensaje
    {
        get => mensaje;
        set => SetProperty(ref mensaje, value);
    }

    public RecordatoriosViewsModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    [RelayCommand]
    public async Task CargarRecordatoriosAsync()
    {
        if (EstaCargando)
            return;

        try
        {
            EstaCargando = true;
            Mensaje = string.Empty;

            Recordatorios.Clear();

            var prestamos = await _databaseService.ObtenerPrestamosAsync();

            // Los usuarios solamente pueden consultar sus propios préstamos.
            if (!SesionActual.EsAdministrador)
            {
                if (SesionActual.Socio == null)
                    throw new InvalidOperationException(
                        "No se pudo identificar al usuario conectado.");

                prestamos = prestamos
                    .Where(p => string.Equals(
                        p.SocioCedula,
                        SesionActual.Socio.Cedula,
                        StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            var fechaActual = DateTime.Today;

            foreach (var prestamo in prestamos)
            {
                if (prestamo.PlazoMeses <= 0 ||
                    prestamo.CuotaMensual <= 0)
                    continue;

                var pagos = await _databaseService
                    .ObtenerPagosPorPrestamoAsync(prestamo.Id);

                for (int numeroCuota = 1;
                     numeroCuota <= prestamo.PlazoMeses;
                     numeroCuota++)
                {
                    var pagoRegistrado = pagos.FirstOrDefault(p =>
                        p.NumeroCuota == numeroCuota &&
                        p.Estado == "Pagado");

                    DateTime fechaVencimiento =
                        prestamo.Fecha.AddMonths(numeroCuota);

                    int diasRestantes =
                        (fechaVencimiento.Date - fechaActual).Days;

                    string estado;

                    if (pagoRegistrado != null)
                    {
                        estado = "Pagada";
                    }
                    else if (diasRestantes < 0)
                    {
                        estado = "Vencida";
                    }
                    else
                    {
                        estado = "Próxima";
                    }

                    Recordatorios.Add(new RecordatorioCuota
                    {
                        PrestamoId = prestamo.Id,
                        NumeroPrestamo = prestamo.NumeroPrestamo,
                        SocioNombre = prestamo.SocioNombre,
                        SocioCedula = prestamo.SocioCedula,
                        NumeroCuota = numeroCuota,
                        MontoCuota = prestamo.CuotaMensual,
                        FechaVencimiento = fechaVencimiento,
                        Estado = estado,
                        DiasRestantes = diasRestantes
                    });
                }
            }

            // Ordenar por fecha de vencimiento.
            var ordenados = Recordatorios
                .OrderBy(r => r.FechaVencimiento)
                .ToList();

            Recordatorios.Clear();

            foreach (var recordatorio in ordenados)
                Recordatorios.Add(recordatorio);

            // Calcular los indicadores.
            TotalProximas = Recordatorios.Count(r =>
                r.Estado == "Próxima");

            TotalVencidas = Recordatorios.Count(r =>
                r.Estado == "Vencida");

            TotalPagadas = Recordatorios.Count(r =>
                r.Estado == "Pagada");

            MontoVencido = Recordatorios
                .Where(r => r.Estado == "Vencida")
                .Sum(r => r.MontoCuota);

            MontoProximo = Recordatorios
                .Where(r => r.Estado == "Próxima")
                .Sum(r => r.MontoCuota);

            Mensaje = Recordatorios.Count == 0
                ? "No hay cuotas para mostrar."
                : string.Empty;
        }
        catch (Exception ex)
        {
            Mensaje = $"Error al cargar los recordatorios: {ex.Message}";
        }
        finally
        {
            EstaCargando = false;
        }
    }
}
