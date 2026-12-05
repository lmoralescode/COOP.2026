
using COOPERATIVA.V2.Services;
using COOPERATIVA.V2.ViewsModel;

namespace COOPERATIVA.V2.Views;

public partial class RecordatoriosViewsPage : ContentPage
{
    private readonly RecordatoriosViewsModel _vm;

    public RecordatoriosViewsPage()
    {
        InitializeComponent();

        var databaseService = Application.Current?
            .Handler?
            .MauiContext?
            .Services
            .GetService<DatabaseService>();

        if (databaseService == null)
            throw new InvalidOperationException(
                "No se pudo obtener el servicio de base de datos.");

        _vm = new RecordatoriosViewsModel(databaseService);

        BindingContext = _vm;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        await _vm.CargarRecordatoriosAsync();
    }
}
