
using COOPERATIVA.V2.Model;
using COOPERATIVA.V2.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Linq;

namespace COOPERATIVA.V2.Views;

public partial class AhorrosViewsPage : ContentPage
{
    public static ObservableCollection<Ahorros> Movimientos { get; } = new();

    private readonly DatabaseService databaseService;

    public AhorrosViewsPage()
    {
        InitializeComponent();

        databaseService = Application.Current?
            .Handler?.MauiContext?.Services
            .GetRequiredService<DatabaseService>()
            ?? throw new InvalidOperationException(
                "No se pudo obtener el servicio de base de datos.");

        // El selector se cargará según el rol del usuario.
        SocioPicker.ItemsSource = new ObservableCollection<Socios>();

        SocioPicker.ItemDisplayBinding =
            new Binding(nameof(Socios.NombreCompleto));

        // Mostrar los movimientos del socio seleccionado.
        ListaMovimientos.ItemsSource = new ObservableCollection<Ahorros>();

        SocioPicker.SelectedIndexChanged += SocioPicker_SelectedIndexChanged;
    }

    private async void SocioPicker_SelectedIndexChanged(
        object? sender, EventArgs e)
    {
        await ActualizarBalanceAsync();
        await CargarMovimientosAsync();
    }

    private Socios? ObtenerSocioSeleccionado()
    {
        Socios? socio = SocioPicker.SelectedItem as Socios;

        if (socio == null)
            return null;

        // El administrador puede seleccionar cualquier socio.
        if (SesionActual.EsAdministrador)
            return socio;

        // El usuario normal solamente puede seleccionar su propia cuenta.
        if (SesionActual.Socio == null ||
            !string.Equals(
                socio.Cedula,
                SesionActual.Socio.Cedula,
                StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return socio;
    }

    private async Task<decimal> CalcularBalanceAsync(string cedula)
    {
        return await databaseService.ObtenerBalanceAhorroAsync(cedula);
    }

    private async Task ActualizarBalanceAsync()
    {
        Socios? socio = ObtenerSocioSeleccionado();

        if (socio == null)
        {
            BalanceLabel.Text = "RD$ 0.00";
            return;
        }

        decimal balance = await CalcularBalanceAsync(socio.Cedula);

        BalanceLabel.Text = $"RD$ {balance:N2}";
    }

    private async Task CargarMovimientosAsync()
    {
        Socios? socio = ObtenerSocioSeleccionado();

        var movimientosSocio = new ObservableCollection<Ahorros>();

        if (socio != null)
        {
            var lista = await databaseService
                .ObtenerMovimientosAhorroAsync(socio.Cedula);

            foreach (Ahorros movimiento in lista)
            {
                movimientosSocio.Add(movimiento);
            }
        }

        ListaMovimientos.ItemsSource = movimientosSocio;
    }

    private async void OnRegistrarMovimientoClicked(
        object sender, EventArgs e)
    {
        Socios? socio = ObtenerSocioSeleccionado();

        if (socio == null)
        {
            await DisplayAlertAsync(
                "Validación",
                "Debes seleccionar un socio.",
                "Aceptar");
            return;
        }

        if (TipoMovimientoPicker.SelectedItem == null)
        {
            await DisplayAlertAsync(
                "Validación",
                "Selecciona el tipo de movimiento.",
                "Aceptar");
            return;
        }

        if (!decimal.TryParse(
                MontoEntry.Text,
                System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.CurrentCulture,
                out decimal monto)
            || monto <= 0)
        {
            await DisplayAlertAsync(
                "Validación",
                "Introduce un monto válido mayor que cero.",
                "Aceptar");
            return;
        }

        string tipo = TipoMovimientoPicker.SelectedItem.ToString()!;

        try
        {
            var movimiento = new Ahorros
            {
                SocioNombre = $"{socio.Nombre} {socio.Apellidos}",
                SocioCedula = socio.Cedula,
                Tipo = tipo,
                Monto = monto,
                Fecha = (DateTime)FechaMovimientoPicker.Date
            };

            await databaseService.RegistrarMovimientoAhorroAsync(movimiento);

            Movimientos.Add(movimiento);

            await ActualizarBalanceAsync();
            await CargarMovimientosAsync();

            MontoEntry.Text = string.Empty;
            TipoMovimientoPicker.SelectedItem = null;
            FechaMovimientoPicker.Date = DateTime.Today;

            await DisplayAlertAsync(
                "Operación exitosa",
                $"{tipo} registrado correctamente por RD$ {monto:N2}.",
                "Aceptar");
        }
        catch (InvalidOperationException ex)
        {
            await DisplayAlertAsync(
                "Validación",
                ex.Message,
                "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error",
                $"No se pudo registrar el movimiento.\n{ex.Message}",
                "Aceptar");
        }
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            // Actualizar los socios desde SQLite.
            var socios = await databaseService.ObtenerSociosAsync();

            SociosViewsPage.Socios.Clear();

            foreach (var socio in socios)
            {
                SociosViewsPage.Socios.Add(socio);
            }

            // Crear la lista que verá el usuario en el selector.
            var sociosDisponibles = new ObservableCollection<Socios>();

            if (SesionActual.EsAdministrador)
            {
                // El administrador puede visualizar todos los socios.
                foreach (var socio in SociosViewsPage.Socios)
                {
                    sociosDisponibles.Add(socio);
                }
            }
            else if (SesionActual.Socio != null)
            {
                // El usuario normal solamente verá su propio registro.
                var socioActual = SociosViewsPage.Socios
                    .FirstOrDefault(s =>
                        string.Equals(
                            s.Cedula,
                            SesionActual.Socio.Cedula,
                            StringComparison.OrdinalIgnoreCase));

                if (socioActual != null)
                {
                    sociosDisponibles.Add(socioActual);
                }
            }

            // Actualizar el selector.
            SocioPicker.SelectedItem = null;
            SocioPicker.ItemsSource = sociosDisponibles;

            if (!SesionActual.EsAdministrador &&
                sociosDisponibles.Count > 0)
            {
                // Seleccionar automáticamente al usuario que inició sesión.
                SocioPicker.SelectedItem = sociosDisponibles[0];
            }

            await ActualizarBalanceAsync();
            await CargarMovimientosAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error",
                $"No se pudo cargar la información de Ahorros.\n{ex.Message}",
                "Aceptar");
        }
    }
}
