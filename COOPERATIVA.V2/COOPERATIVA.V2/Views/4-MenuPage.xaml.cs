
using COOPERATIVA.V2.Services;

namespace COOPERATIVA.V2.Views;

public partial class MenuPage : ContentPage
{
    public MenuPage()
    {
        InitializeComponent();

        // MOSTRAR SOCIOS SOLAMENTE AL ADMINISTRADOR
        SociosCard.IsVisible = SesionActual.EsAdministrador;

        // MOSTRAR ESTADÍSTICAS SOLAMENTE AL ADMINISTRADOR
        EstadisticasCard.IsVisible = SesionActual.EsAdministrador;
    }

    private async void OnSociosClicked(object sender, EventArgs e)
    {
        if (!SesionActual.EsAdministrador)
            return;

        await Navigation.PushAsync(new SociosViewsPage());
    }

    private async void OnAhorrosClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AhorrosViewsPage());
    }

    private async void OnPrestamosClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new PrestamosViewsPage());
    }

    private async void OnPagosClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new PagosViewsPage());
    }

    // ABRIR ESTADÍSTICAS FINANCIERAS
    private async void OnEstadisticasClicked(object sender, EventArgs e)
    {
        if (!SesionActual.EsAdministrador)
            return;

        await Navigation.PushAsync(new EstadisticasViewsPage());
    }

    // ABRIR RECORDATORIOS DE CUOTAS
    private async void OnRecordatoriosClicked(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new RecordatoriosViewsPage());
    }

    private async void OnCerrarSesionClicked(object sender, EventArgs e)
    {
        // CERRAR LA SESIÓN ACTUAL
        SesionActual.CerrarSesion();

        await Navigation.PopToRootAsync();
    }
}
