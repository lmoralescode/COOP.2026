using COOPERATIVA.V2.Services;
using COOPERATIVA.V2.ViewsModel;
using Microsoft.Extensions.DependencyInjection;

namespace COOPERATIVA.V2.Views;

public partial class EstadisticasViewsPage : ContentPage
{
    private EstadisticasViewsModel? _viewModel;

    public EstadisticasViewsPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            var databaseService = Application.Current?
                .Handler?
                .MauiContext?
                .Services
                .GetService<DatabaseService>();

            if (databaseService == null)
            {
                await DisplayAlert(
                    "Error",
                    "No fue posible conectar con la base de datos.",
                    "Aceptar");

                return;
            }

            _viewModel = new EstadisticasViewsModel(databaseService);

            BindingContext = _viewModel;

            await _viewModel.CargarEstadisticasCommand.ExecuteAsync(null);
        }
        catch (Exception ex)
        {
            await DisplayAlert(
                "Error",
                $"No fue posible abrir las estadísticas: {ex.Message}",
                "Aceptar");
        }
    }
}