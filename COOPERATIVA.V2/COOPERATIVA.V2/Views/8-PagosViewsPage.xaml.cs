
using COOPERATIVA.V2.Model;
using COOPERATIVA.V2.ViewsModel;
using System.Collections.ObjectModel;
using System.Linq;

namespace COOPERATIVA.V2.Views;

public partial class PagosViewsPage : ContentPage
{
    public static ObservableCollection<Pagos> PagosRegistrados =>
        PagosViewsModel.PagosRegistrados;

    private Prestamos? _prestamoSeleccionado;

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

        PrestamoPicker.ItemsSource = PrestamosViewsModel.Prestamos;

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

        // Recuperar los pagos y préstamos guardados en SQLite.
        await _vm.CargarPagosDesdeBaseDatosAsync();

        // Actualizar el selector de préstamos.
        PrestamoPicker.ItemsSource = null;
        PrestamoPicker.ItemsSource =
            PrestamosViewsModel.Prestamos;

        // Actualizar el historial del préstamo seleccionado.
        if (_prestamoSeleccionado != null)
        {
            ActualizarResumen();
            CargarHistorial();
        }

        // Sincronizar el resumen y el historial del ViewModel.
        _vm.ActualizarPantalla();
    }
}
