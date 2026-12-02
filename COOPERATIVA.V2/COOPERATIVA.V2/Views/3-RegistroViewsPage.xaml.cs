
using COOPERATIVA.V2.Model;
using COOPERATIVA.V2.Services;
using COOPERATIVA.V2.ViewsModel;
using Microsoft.Extensions.DependencyInjection;

namespace COOPERATIVA.V2.Views;

public partial class RegistroViewsPage : ContentPage
{
    private readonly RegistroViewsModel viewModel;

    public RegistroViewsPage(Socios? socio = null)
    {
        InitializeComponent();

        var databaseService = Application.Current?
            .Handler?
            .MauiContext?
            .Services
            .GetRequiredService<DatabaseService>()
            ?? throw new InvalidOperationException(
                "No se pudo obtener el servicio de SQLite.");

        viewModel = new RegistroViewsModel(
            databaseService,
            socio);

        BindingContext = viewModel;

        // CONFIRMACIÓN ANTES DE ELIMINAR
        viewModel.SolicitarConfirmacionEliminar +=
            OnSolicitarConfirmacionEliminar;

        // MENSAJE DE RESULTADO Y REGRESO
        viewModel.SolicitarAlertaYRegreso +=
            OnSolicitarAlertaYRegreso;

        // MOSTRAR ERRORES SIN CERRAR EL FORMULARIO
        viewModel.SolicitarError +=
            OnSolicitarError;
    }

    // CONFIRMAR ELIMINACIÓN
    private Task<bool> OnSolicitarConfirmacionEliminar()
    {
        return DisplayAlertAsync(
            "Confirmar eliminación",
            $"¿Estás seguro de eliminar al socio {viewModel.Nombre} {viewModel.Apellidos}?",
            "Eliminar",
            "Cancelar");
    }

    // MOSTRAR RESULTADO Y REGRESAR
    private async void OnSolicitarAlertaYRegreso(string mensaje)
    {
        await DisplayAlertAsync(
            "Operación exitosa",
            mensaje,
            "Aceptar");

        await Navigation.PopAsync();
    }

    // MOSTRAR ERROR
    private async void OnSolicitarError(string mensaje)
    {
        await DisplayAlertAsync(
            "Error",
            mensaje,
            "Aceptar");
    }

    // LIBERAR EVENTOS
    protected override void OnDisappearing()
    {
        viewModel.SolicitarAlertaYRegreso -=
            OnSolicitarAlertaYRegreso;

        viewModel.SolicitarConfirmacionEliminar -=
            OnSolicitarConfirmacionEliminar;

        viewModel.SolicitarError -=
            OnSolicitarError;

        base.OnDisappearing();
    }
}
