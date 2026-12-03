
using COOPERATIVA.V2.Model;
using COOPERATIVA.V2.Services;
using COOPERATIVA.V2.ViewsModel;
using System.Collections.ObjectModel;
using System.Linq;

namespace COOPERATIVA.V2.Views;

public partial class PagosViewsPage : ContentPage
{
    public static ObservableCollection<Pagos> PagosRegistrados =>
        PagosViewsModel.PagosRegistrados;

    private Prestamos? _prestamoSeleccionado;

    // Préstamos visibles según el usuario que inició sesión.
    private readonly ObservableCollection<Prestamos> _prestamosVisibles = new();

    // Se conserva la colección, pero ahora comparte
    // la misma instancia del ViewModel.
    private ObservableCollection<Pagos> _historialPagos;

    private readonly PagosViewsModel _vm;

    public PagosViewsPage()
    {
        InitializeComponent();

        // Obtener el ViewModel definido en el XAML.
        _vm = (PagosViewsModel)BindingContext;

        // Utilizar la colección original del ViewModel.
        _historialPagos = _vm.HistorialPagos;

        PrestamoPicker.ItemsSource = _prestamosVisibles;

        PrestamoPicker.ItemDisplayBinding =
            new Binding("DescripcionPrestamo");

        // Ambas referencias utilizan la misma colección observable.
        ListaPagos.ItemsSource = _historialPagos;

        PrestamoPicker.SelectedIndexChanged +=
            PrestamoPicker_SelectedIndexChanged;
    }

    private void PrestamoPicker_SelectedIndexChanged(
        object? sender,
        EventArgs e)
    {
        _prestamoSeleccionado =
            PrestamoPicker.SelectedItem as Prestamos;

        // Sincronizar el préstamo seleccionado con el ViewModel.
        _vm.PrestamoSeleccionado = _prestamoSeleccionado;

        if (_prestamoSeleccionado == null)
        {
            LimpiarResumen();
            return;
        }

        ActualizarResumen();
        CargarHistorial();
    }

    private void ActualizarResumen()
    {
        // El ViewModel controla los valores enlazados al XAML.
        _vm.ActualizarPantalla();

        if (_prestamoSeleccionado == null)
            return;

        NumeroPrestamoLabel.Text =
            $"Préstamo: {_prestamoSeleccionado.NumeroPrestamo}";

        SaldoPendienteLabel.Text =
            $"Saldo pendiente: RD$ {_prestamoSeleccionado.SaldoPendiente:N2}";

        EstadoPrestamoLabel.Text =
            $"Estado: {_prestamoSeleccionado.Estado}";
    }

    // Actualizar el historial sin crear otra colección.
    private void CargarHistorial()
    {
        _historialPagos.Clear();

        if (_prestamoSeleccionado == null)
            return;

        var historial = PagosRegistrados
            .Where(p => p.PrestamoId == _prestamoSeleccionado.Id)
            .OrderBy(p => p.NumeroCuota)
            .ToList();

        foreach (var pago in historial)
        {
            _historialPagos.Add(pago);
        }
    }

    private void LimpiarResumen()
    {
        _vm.PrestamoSeleccionado = null;
        _vm.ActualizarPantalla();
        _historialPagos.Clear();

        NumeroPrestamoLabel.Text = "Préstamo: --";

        SaldoPendienteLabel.Text =
            "Saldo pendiente: RD$ 0.00";

        EstadoPrestamoLabel.Text =
            "Estado: Sin seleccionar";

        _historialPagos.Clear();
    }

    private void LimpiarFormulario()
    {
        NumeroCuotaEntry.Text = string.Empty;
        MontoPagoEntry.Text = string.Empty;
        FechaPagoPicker.Date = DateTime.Today;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            // Conservar el identificador del préstamo seleccionado.
            int? prestamoSeleccionadoId = _prestamoSeleccionado?.Id;

            // Recuperar los pagos y préstamos guardados en SQLite.
            await _vm.CargarPagosDesdeBaseDatosAsync();

            // Actualizar la lista de préstamos visibles.
            _prestamosVisibles.Clear();

            if (SesionActual.EsAdministrador)
            {
                // El administrador puede visualizar todos los préstamos.
                foreach (var prestamo in PrestamosViewsModel.Prestamos)
                {
                    _prestamosVisibles.Add(prestamo);
                }
            }
            else if (SesionActual.Socio != null)
            {
                // El usuario normal solamente verá sus propios préstamos.
                foreach (var prestamo in PrestamosViewsModel.Prestamos)
                {
                    if (string.Equals(
                        prestamo.SocioCedula,
                        SesionActual.Socio.Cedula,
                        StringComparison.OrdinalIgnoreCase))
                    {
                        _prestamosVisibles.Add(prestamo);
                    }
                }
            }

            // Actualizar el selector de préstamos.
            PrestamoPicker.ItemsSource = null;
            PrestamoPicker.ItemsSource = _prestamosVisibles;

            // Comprobar si el préstamo seleccionado sigue disponible.
            Prestamos? prestamoActual = null;

            if (prestamoSeleccionadoId.HasValue)
            {
                prestamoActual = _prestamosVisibles
                    .FirstOrDefault(p =>
                        p.Id == prestamoSeleccionadoId.Value);
            }

            if (prestamoActual != null)
            {
                _prestamoSeleccionado = prestamoActual;
                PrestamoPicker.SelectedItem = prestamoActual;
                _vm.PrestamoSeleccionado = prestamoActual;

                ActualizarResumen();
                CargarHistorial();
            }
            else
            {
                _prestamoSeleccionado = null;
                PrestamoPicker.SelectedItem = null;

                LimpiarResumen();
            }

            // Sincronizar el resumen y el historial del ViewModel.
            _vm.ActualizarPantalla();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error",
                $"No se pudieron cargar los pagos: {ex.Message}",
                "Aceptar");
        }
    }
}
