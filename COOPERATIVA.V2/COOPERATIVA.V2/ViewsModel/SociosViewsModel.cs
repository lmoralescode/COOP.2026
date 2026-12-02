using COOPERATIVA.V2.Model;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Linq;

namespace COOPERATIVA.V2.ViewsModel;

public partial class SociosViewsModel : BaseViewsModel
{
    // COLECCIÓN COMPARTIDA DE SOCIOS
    public static ObservableCollection<Socios> Socios { get; } = new();

    [ObservableProperty]
    public partial string Busqueda { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Socios? SocioSeleccionado { get; set; }

    // COLECCIÓN QUE SE MUESTRA EN LA PANTALLA
    public ObservableCollection<Socios> SociosFiltrados { get; } = new();

    public SociosViewsModel()
    {
        Socios.CollectionChanged += OnSociosCollectionChanged;

        CargarSocios();
    }

    // ACTUALIZAR AL CAMBIAR EL TEXTO DEL BUSCADOR
    partial void OnBusquedaChanged(string value)
    {
        CargarSocios();
    }

    // DETECTAR CAMBIOS EN LA COLECCIÓN
    private void OnSociosCollectionChanged(
        object? sender,
        NotifyCollectionChangedEventArgs e)
    {
        CargarSocios();
    }

    // CARGAR Y FILTRAR LOS SOCIOS
    public void CargarSocios()
    {
        SociosFiltrados.Clear();

        string filtro = Busqueda?.Trim() ?? string.Empty;

        var resultados = Socios.Where(s =>
            (s.NombreCompleto ?? string.Empty).Contains(
                filtro,
                StringComparison.OrdinalIgnoreCase)
            ||
            (s.Cedula ?? string.Empty).Contains(
                filtro,
                StringComparison.OrdinalIgnoreCase));

        foreach (var socio in resultados)
        {
            SociosFiltrados.Add(socio);
        }
    }

    // AGREGAR SOCIO A LA COLECCIÓN
    public static void AgregarSocio(Socios socio)
    {
        if (socio == null)
            return;

        Socios.Add(socio);
    }

    // ELIMINAR SOCIO DE LA COLECCIÓN
    public static void EliminarSocio(Socios socio)
    {
        if (socio == null)
            return;

        Socios.Remove(socio);
    }

    // LIMPIAR BUSCADOR
    [RelayCommand]
    private void LimpiarBusqueda()
    {
        Busqueda = string.Empty;
    }
}