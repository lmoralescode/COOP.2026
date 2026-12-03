
using COOPERATIVA.V2.Services;
using Microsoft.Extensions.DependencyInjection;

namespace COOPERATIVA.V2.Views;

public partial class LoginViewsPage : ContentPage
{
    private readonly DatabaseService databaseService;

    public LoginViewsPage()
    {
        InitializeComponent();

        databaseService = Application.Current?
            .Handler?
            .MauiContext?
            .Services
            .GetRequiredService<DatabaseService>()
            ?? throw new InvalidOperationException(
                "No se pudo obtener el servicio de SQLite.");
    }

    // INICIAR SESIÓN CON CREDENCIALES DE SQLITE
    private async void OnIngresarClicked(
        object sender,
        EventArgs e)
    {
        string usuario = UsuarioEntry.Text?.Trim() ?? "";
        string clave = ContrasenaEntry.Text ?? "";

        if (string.IsNullOrWhiteSpace(usuario) ||
            string.IsNullOrWhiteSpace(clave))
        {
            await DisplayAlertAsync(
                "Campos obligatorios",
                "Por favor, ingrese su correo electrónico y contraseña.",
                "Aceptar");

            return;
        }

        try
        {
            var socio = await databaseService.ValidarCredencialesAsync(
                usuario,
                clave);

            if (socio == null)
            {
                await DisplayAlertAsync(
                    "Acceso denegado",
                    "El correo electrónico o la contraseña son incorrectos, o el socio no está activo.",
                    "Aceptar");

                return;
            }

            // GUARDAR EL SOCIO QUE INICIÓ SESIÓN
            SesionActual.Socio = socio;

            // ACCESO AUTORIZADO
            await Navigation.PushAsync(new MenuPage());
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(
                "Error de inicio de sesión",
                $"No fue posible validar las credenciales.\n{ex.Message}",
                "Aceptar");
        }
    }

    // IR AL REGISTRO
    private async void OnRegistroClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PushAsync(new RegistroViewsPage());
    }

    // LIMPIAR CAMPOS AL MOSTRAR LA PANTALLA
    protected override void OnAppearing()
    {
        base.OnAppearing();

        UsuarioEntry.Text = string.Empty;
        ContrasenaEntry.Text = string.Empty;
    }

    // REGRESAR AL INICIO
    private async void OnRegresarLoginClicked(
        object sender,
        EventArgs e)
    {
        await Navigation.PushAsync(new InicioViewsPage());
    }
}
