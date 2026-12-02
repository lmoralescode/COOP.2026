using COOPERATIVA.V2.Model;
using COOPERATIVA.V2.Services;
using COOPERATIVA.V2.ViewsModel;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace COOPERATIVA.V2.Views;

public partial class SociosViewsPage : ContentPage
{
    private readonly SociosViewsModel viewModel;
    private readonly DatabaseService databaseService;

    public static ObservableCollection<Socios> Socios =>
        SociosViewsModel.Socios;

    public static Socios? SocioEnEdicion { get; set; }

    public SociosViewsPage()
    {
        InitializeComponent();

        databaseService = Application.Current?
            .Handler?
            .MauiContext?
            .Services
            .GetRequiredService<DatabaseService>()
            ?? throw new InvalidOperationException(
                "No se pudo obtener el servicio de SQLite.");

        viewModel = new SociosViewsModel();

        ListaSocios.ItemsSource = viewModel.SociosFiltrados;

        BuscarSocio.TextChanged += BuscarSocio_TextChanged;
    }

    // CARGAR SOCIOS DESDE SQLITE
    private async Task CargarSociosAsync()
    {
        await databaseService.InitializeAsync();

        var sociosGuardados =
            await databaseService.ObtenerSociosAsync();

        Socios.Clear();

        foreach (var socio in sociosGuardados)
        {
            Socios.Add(socio);
        }

        viewModel.Busqueda = BuscarSocio.Text ?? string.Empty;

        viewModel.CargarSocios();
    }

    // BUSCADOR
    private void BuscarSocio_TextChanged(
        object? sender,
        TextChangedEventArgs e)
    {
        viewModel.Busqueda = e.NewTextValue ?? string.Empty;
    }

    // REGISTRAR NUEVO SOCIO
    private async void OnNuevoSocioClicked(
        object sender,
        EventArgs e)
    {
        SocioEnEdicion = null;

        await Navigation.PushAsync(
            new RegistroViewsPage());
    }

    // EDITAR SOCIO
    private async void OnEditarSocioClicked(
        object sender,
        EventArgs e)
    {
        if (Socios.Count == 0)
        {
            await DisplayAlertAsync(
                "Consultar socios",
                "Todavía no hay socios registrados.",
                "Aceptar");

            return;
        }

        string[] opciones = Socios
            .Select(s =>
                $"{s.Nombre} {s.Apellidos} - {s.Cedula}")
            .ToArray();

        string seleccion = await DisplayActionSheetAsync(
            "Selecciona el socio que deseas editar",
            "Cancelar",
            null,
            opciones);

        if (string.IsNullOrWhiteSpace(seleccion) ||
            seleccion == "Cancelar")
        {
            return;
        }

        int indice = Array.IndexOf(opciones, seleccion);

        if (indice < 0)
            return;

        SocioEnEdicion = Socios[indice];

        await Navigation.PushAsync(
            new RegistroViewsPage(SocioEnEdicion));
    }

    // ELIMINAR SOCIO
    private async void OnEliminarSocioClicked(
        object sender,
        EventArgs e)
    {
        if (sender is not Button boton ||
            boton.CommandParameter is not Socios socio)
        {
            return;
        }

        bool confirmar = await DisplayAlertAsync(
            "Confirmar eliminación",
            $"¿Estás seguro de eliminar al socio {socio.Nombre} {socio.Apellidos}?",
            "Eliminar",
            "Cancelar");

        if (!confirmar)
            return;

        try
        {
            await databaseService.EliminarSocioAsync(socio);

            SociosViewsModel.EliminarSocio(socio);

            await DisplayAlertAsync(
                "Operación exitosa",
                "El socio se eliminó correctamente.",
                "Aceptar");
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error",
                $"No se pudo eliminar el socio.\n{ex.Message}",
                "Aceptar");
        }
    }

    // CARGAR LOS DATOS CADA VEZ QUE SE ABRE LA PANTALLA
    protected override async void OnAppearing()
    {
        base.OnAppearing();

        try
        {
            await CargarSociosAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error de base de datos",
                $"No se pudieron cargar los socios.\n{ex.Message}",
                "Aceptar");
        }
    }
}