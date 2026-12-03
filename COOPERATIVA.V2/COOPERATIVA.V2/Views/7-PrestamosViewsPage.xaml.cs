
using COOPERATIVA.V2.Model;
using COOPERATIVA.V2.ViewsModel;
using COOPERATIVA.V2.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Collections.ObjectModel;
using System.Linq;

namespace COOPERATIVA.V2.Views;

public partial class PrestamosViewsPage : ContentPage
{
    // Utiliza la misma colección compartida con la pantalla de Pagos.
    public static ObservableCollection<Prestamos> Prestamos =>
        PrestamosViewsModel.Prestamos;

    private readonly DatabaseService _databaseService;

    // Préstamos que puede visualizar el usuario que inició sesión.
    private readonly ObservableCollection<Prestamos> prestamosVisibles = new();

    public PrestamosViewsPage()
    {
        InitializeComponent();

        var servicios = Application.Current?
            .Handler?
            .MauiContext?
            .Services;

        _databaseService = servicios?.GetService<DatabaseService>()
            ?? throw new InvalidOperationException(
                "No se pudo obtener el servicio de base de datos.");

        // El selector se cargará según el usuario que inició sesión.
        SocioPrestamoPicker.ItemsSource = new ObservableCollection<Socios>();

        SocioPrestamoPicker.ItemDisplayBinding =
            new Binding("NombreCompleto");

        // Mostrar solamente los préstamos permitidos.
        ListaPrestamos.ItemsSource = prestamosVisibles;
    }

    // Validación síncrona: no utiliza async ni parámetros incompatibles.
    private bool ValidarDatos(
        out decimal monto,
        out decimal tasa,
        out int plazo,
        out string mensaje)
    {
        monto = 0;
        tasa = 0;
        plazo = 0;
        mensaje = "";

        if (SocioPrestamoPicker.SelectedItem == null)
        {
            mensaje = "Seleccione un socio.";
            return false;
        }

        if (!decimal.TryParse(MontoPrestamoEntry.Text, out monto) ||
            monto <= 0)
        {
            mensaje = "Ingrese un monto válido.";
            return false;
        }

        if (!decimal.TryParse(TasaInteresEntry.Text, out tasa) ||
            tasa < 0 || tasa > 100)
        {
            mensaje = "Ingrese una tasa de interés válida entre 0 y 100%.";
            return false;
        }

        if (PlazoPicker.SelectedItem == null)
        {
            mensaje = "Seleccione el plazo del préstamo.";
            return false;
        }

        string textoPlazo = PlazoPicker.SelectedItem.ToString()!;

        if (!int.TryParse(textoPlazo.Split(' ')[0], out plazo) ||
            plazo <= 0)
        {
            mensaje = "Seleccione un plazo válido.";
            return false;
        }

        return true;
    }

    private decimal CalcularCuota(
        decimal monto,
        decimal tasa,
        int plazo)
    {
        decimal tasaMensual = tasa / 100 / 12;

        if (tasaMensual == 0)
            return Math.Round(monto / plazo, 2);

        double r = (double)tasaMensual;
        double n = plazo;

        double cuota = (double)monto * r /
                       (1 - Math.Pow(1 + r, -n));

        return Math.Round((decimal)cuota, 2);
    }

    // Calcular cuota mensual.
    private async void OnCalcularCuotaClicked(
        object sender,
        EventArgs e)
    {
        if (!ValidarDatos(
            out decimal monto,
            out decimal tasa,
            out int plazo,
            out string mensaje))
        {
            await DisplayAlertAsync(
                "Validación",
                mensaje,
                "Aceptar");

            return;
        }

        decimal cuota = CalcularCuota(monto, tasa, plazo);
        decimal total = cuota * plazo;

        CuotaLabel.Text =
            $"Cuota mensual estimada: RD$ {cuota:N2}";

        ResumenPrestamoLabel.Text =
            $"Monto: RD$ {monto:N2}\n" +
            $"Interés anual: {tasa:N2}%\n" +
            $"Plazo: {plazo} meses\n" +
            $"Total a pagar: RD$ {total:N2}";
    }

    // Registrar préstamo.
    private async void OnRegistrarPrestamoClicked(
        object sender,
        EventArgs e)
    {
        if (!ValidarDatos(
            out decimal monto,
            out decimal tasa,
            out int plazo,
            out string mensaje))
        {
            await DisplayAlertAsync(
                "Validación",
                mensaje,
                "Aceptar");

            return;
        }

        Socios socio = (Socios)SocioPrestamoPicker.SelectedItem;

        decimal cuota = CalcularCuota(monto, tasa, plazo);
        decimal total = cuota * plazo;

        Prestamos nuevoPrestamo = new()
        {
            NumeroPrestamo = string.Empty,
            SocioNombre = socio.NombreCompleto,
            SocioCedula = socio.Cedula,
            Monto = monto,
            TasaInteres = tasa,
            PlazoMeses = plazo,
            CuotaMensual = cuota,
            TotalPagar = total,
            TotalPagado = 0,
            Fecha = DateTime.Today
        };

        try
        {
            // Registrar permanentemente en SQLite.
            await _databaseService.RegistrarPrestamoAsync(
                nuevoPrestamo);

            // Registrar en la colección única compartida.
            PrestamosViewsModel.Prestamos.Add(nuevoPrestamo);

            // Mostrar el préstamo en la lista de esta pantalla.
            prestamosVisibles.Add(nuevoPrestamo);

            // Actualizar el historial.
            ListaPrestamos.ItemsSource = null;
            ListaPrestamos.ItemsSource =
                PrestamosViewsModel.Prestamos;

            await DisplayAlertAsync(
                "Préstamo registrado",
                $"Se registró el préstamo {nuevoPrestamo.NumeroPrestamo} correctamente.",
                "Aceptar");

            LimpiarFormulario();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error",
                $"No se pudo registrar el préstamo: {ex.Message}",
                "Aceptar");
        }
    }

    // Limpiar formulario.
    private void LimpiarFormulario()
    {
        SocioPrestamoPicker.SelectedItem = null;
        MontoPrestamoEntry.Text = string.Empty;
        TasaInteresEntry.Text = string.Empty;
        PlazoPicker.SelectedItem = null;

        CuotaLabel.Text = "RD$ 0.00";

        ResumenPrestamoLabel.Text =
            "Complete los datos para calcular.";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            // Recuperar los socios guardados en SQLite.
            var sociosGuardados =
                await _databaseService.ObtenerSociosAsync();

            SociosViewsModel.Socios.Clear();

            foreach (var socio in sociosGuardados)
            {
                SociosViewsModel.Socios.Add(socio);
            }

            // Crear la lista de socios permitidos.
            var sociosDisponibles = new ObservableCollection<Socios>();

            if (SesionActual.EsAdministrador)
            {
                // El administrador puede seleccionar todos los socios.
                foreach (var socio in SociosViewsModel.Socios)
                {
                    sociosDisponibles.Add(socio);
                }
            }
            else if (SesionActual.Socio != null)
            {
                // El usuario normal solamente puede seleccionar su cuenta.
                var socioActual = SociosViewsModel.Socios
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

            // Actualizar el selector de socios.
            SocioPrestamoPicker.SelectedItem = null;
            SocioPrestamoPicker.ItemsSource = sociosDisponibles;

            if (!SesionActual.EsAdministrador &&
                sociosDisponibles.Count > 0)
            {
                SocioPrestamoPicker.SelectedItem = sociosDisponibles[0];
            }

            // Recuperar los préstamos guardados en SQLite.
            var prestamosGuardados =
                await _databaseService.ObtenerPrestamosAsync();

            // Actualizar la colección compartida.
            PrestamosViewsModel.Prestamos.Clear();

            foreach (var prestamo in prestamosGuardados)
            {
                PrestamosViewsModel.Prestamos.Add(prestamo);
            }

            // Actualizar la lista visible según el rol.
            prestamosVisibles.Clear();

            if (SesionActual.EsAdministrador)
            {
                foreach (var prestamo in PrestamosViewsModel.Prestamos)
                {
                    prestamosVisibles.Add(prestamo);
                }
            }
            else if (SesionActual.Socio != null)
            {
                foreach (var prestamo in PrestamosViewsModel.Prestamos)
                {
                    if (string.Equals(
                        prestamo.SocioCedula,
                        SesionActual.Socio.Cedula,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        prestamosVisibles.Add(prestamo);
                    }
                }
            }

            ListaPrestamos.ItemsSource = prestamosVisibles;
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error",
                $"No se pudieron cargar los préstamos: {ex.Message}",
                "Aceptar");
        }
    }
}
