
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using COOPERATIVA.V2.Model;
using COOPERATIVA.V2.Services;
using SQLite;
using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace COOPERATIVA.V2.ViewsModel;

public partial class RegistroViewsModel : BaseViewsModel
{
    private readonly DatabaseService databaseService;

    [ObservableProperty] private string nombre = "";
    [ObservableProperty] private string apellidos = "";
    [ObservableProperty] private string cedula = "";
    [ObservableProperty] private string telefono = "";
    [ObservableProperty] private string direccion = "";
    [ObservableProperty] private string correo = "";
    [ObservableProperty] private string clave = "";

    [ObservableProperty]
    private DateTime fechaNacimiento = DateTime.Today;

    [ObservableProperty] private string errorNombre = "";
    [ObservableProperty] private string errorApellidos = "";
    [ObservableProperty] private string errorCedula = "";
    [ObservableProperty] private string errorTelefono = "";
    [ObservableProperty] private string errorCorreo = "";
    [ObservableProperty] private string errorClave = "";

    public Socios? SocioEnEdicion { get; }

    public bool EsEdicion => SocioEnEdicion != null;

    public string TituloFormulario =>
        EsEdicion ? "Editar socio" : "Registrar socio";

    public string TextoBotonGuardar =>
        EsEdicion ? "Guardar cambios" : "Registrar socio";

    // EVENTOS PARA MOSTRAR MENSAJES DESDE LA PANTALLA
    public event Action<string>? SolicitarAlertaYRegreso;
    public event Action<string>? SolicitarError;
    public event Func<Task<bool>>? SolicitarConfirmacionEliminar;

    public RegistroViewsModel(
        DatabaseService databaseService,
        Socios? socio = null)
    {
        this.databaseService = databaseService;

        SocioEnEdicion = socio;

        if (socio != null)
        {
            Nombre = socio.Nombre;
            Apellidos = socio.Apellidos;
            Cedula = socio.Cedula;
            Telefono = socio.Telefono;
            Direccion = socio.Direccion;
            Correo = socio.Correo;
            Clave = socio.Clave;
            FechaNacimiento = socio.FechaNacimiento;
        }
    }

    // CAPITALIZAR NOMBRES Y APELLIDOS
    private string Capitalizar(string texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
            return string.Empty;

        return CultureInfo.CurrentCulture.TextInfo
            .ToTitleCase(texto.Trim().ToLower());
    }

    // VALIDACIONES DEL FORMULARIO
    private async Task<bool> ValidarAsync()
    {
        ErrorNombre = "";
        ErrorApellidos = "";
        ErrorCedula = "";
        ErrorTelefono = "";
        ErrorCorreo = "";
        ErrorClave = "";

        bool valido = true;

        if (string.IsNullOrWhiteSpace(Nombre))
        {
            ErrorNombre = "El nombre del socio es obligatorio.";
            valido = false;
        }

        if (string.IsNullOrWhiteSpace(Apellidos))
        {
            ErrorApellidos = "Los apellidos son obligatorios.";
            valido = false;
        }

        string cedulaLimpia = Cedula?.Trim() ?? "";

        if (cedulaLimpia.Length != 11 ||
            !cedulaLimpia.All(char.IsDigit))
        {
            ErrorCedula =
                "La cédula debe contener exactamente 11 dígitos.";

            valido = false;
        }
        else
        {
            bool existe = await databaseService.ExisteCedulaAsync(
                cedulaLimpia,
                SocioEnEdicion?.Id);

            if (existe)
            {
                ErrorCedula =
                    "Ya existe un socio registrado con esta cédula.";

                valido = false;
            }
        }

        if (string.IsNullOrWhiteSpace(Telefono))
        {
            ErrorTelefono =
                "El teléfono del socio es obligatorio.";

            valido = false;
        }

        // VALIDAR FORMATO Y CORREO DUPLICADO
        if (!string.IsNullOrWhiteSpace(Correo))
        {
            string correoLimpio = Correo.Trim();

            if (!Regex.IsMatch(
                correoLimpio,
                @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            {
                ErrorCorreo =
                    "Introduce un correo electrónico válido.";

                valido = false;
            }
            else
            {
                bool correoExiste =
                    await databaseService.ExisteCorreoAsync(
                        correoLimpio,
                        SocioEnEdicion?.Id);

                if (correoExiste)
                {
                    ErrorCorreo =
                        "Ya existe un socio registrado con este correo.";

                    valido = false;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(Clave))
        {
            ErrorClave =
                "La clave de acceso es obligatoria.";

            valido = false;
        }
        else if (Clave.Length < 6)
        {
            ErrorClave =
                "La clave debe tener al menos 6 caracteres.";

            valido = false;
        }

        return valido;
    }

    // GUARDAR O ACTUALIZAR SOCIO EN SQLITE
    [RelayCommand]
    private async Task Guardar()
    {
        try
        {
            if (!await ValidarAsync())
                return;

            string nombreFinal = Capitalizar(Nombre);
            string apellidosFinal = Capitalizar(Apellidos);
            string cedulaFinal = Cedula.Trim();

            string mensaje;

            if (SocioEnEdicion != null)
            {
                // ACTUALIZAR SOCIO EXISTENTE
                SocioEnEdicion.Nombre = nombreFinal;
                SocioEnEdicion.Apellidos = apellidosFinal;
                SocioEnEdicion.Cedula = cedulaFinal;
                SocioEnEdicion.Telefono = Telefono.Trim();
                SocioEnEdicion.Direccion = Direccion.Trim();
                SocioEnEdicion.Correo =
                    Correo.Trim().ToLowerInvariant();
                SocioEnEdicion.Clave = Clave;
                SocioEnEdicion.FechaNacimiento = FechaNacimiento;

                await databaseService.ActualizarSocioAsync(
                    SocioEnEdicion);

                mensaje =
                    "Los datos del socio se actualizaron correctamente.";
            }
            else
            {
                // REGISTRAR NUEVO SOCIO
                var socio = new Socios
                {
                    Nombre = nombreFinal,
                    Apellidos = apellidosFinal,
                    Cedula = cedulaFinal,
                    Telefono = Telefono.Trim(),
                    Direccion = Direccion.Trim(),
                    Correo = Correo.Trim().ToLowerInvariant(),
                    Clave = Clave,
                    FechaNacimiento = FechaNacimiento,
                    FechaIngreso = DateTime.Today,
                    TipoSocio = "Regular",
                    Estado = "Activo"
                };

                await databaseService.InsertarSocioAsync(socio);

                // ACTUALIZAR LA COLECCIÓN COMPARTIDA
                SociosViewsModel.AgregarSocio(socio);

                mensaje =
                    "El socio se ha registrado correctamente.";
            }

            SolicitarAlertaYRegreso?.Invoke(mensaje);
        }
        catch (SQLiteException ex)
        {
            if (ex.Message.Contains(
                "Socios.Cedula",
                StringComparison.OrdinalIgnoreCase))
            {
                ErrorCedula =
                    "Ya existe un socio registrado con esta cédula.";

                return;
            }

            if (ex.Message.Contains(
                "Socios.Correo",
                StringComparison.OrdinalIgnoreCase))
            {
                ErrorCorreo =
                    "Ya existe un socio registrado con este correo.";

                return;
            }

            SolicitarError?.Invoke(
                $"No se pudo guardar el socio en la base de datos.\n{ex.Message}");
        }
        catch (Exception ex)
        {
            SolicitarError?.Invoke(
                $"Ocurrió un error al guardar el socio.\n{ex.Message}");
        }
    }

    // ELIMINAR SOCIO DE SQLITE
    [RelayCommand]
    private async Task Eliminar()
    {
        if (SocioEnEdicion == null)
            return;

        if (SolicitarConfirmacionEliminar == null)
            return;

        bool confirmar =
            await SolicitarConfirmacionEliminar.Invoke();

        if (!confirmar)
            return;

        try
        {
            int resultado =
                await databaseService.EliminarSocioAsync(
                    SocioEnEdicion);

            if (resultado <= 0)
            {
                SolicitarError?.Invoke(
                    "No se encontró el socio para eliminar.");

                return;
            }

            SociosViewsModel.EliminarSocio(SocioEnEdicion);

            SolicitarAlertaYRegreso?.Invoke(
                "El socio se eliminó correctamente.");
        }
        catch (Exception ex)
        {
            SolicitarError?.Invoke(
                $"No se pudo eliminar el socio.\n{ex.Message}");
        }
    }

    // LIMPIAR FORMULARIO
    [RelayCommand]
    private void LimpiarFormulario()
    {
        Nombre = "";
        Apellidos = "";
        Cedula = "";
        Telefono = "";
        Direccion = "";
        Correo = "";
        Clave = "";

        FechaNacimiento = DateTime.Today;

        ErrorNombre = "";
        ErrorApellidos = "";
        ErrorCedula = "";
        ErrorTelefono = "";
        ErrorCorreo = "";
        ErrorClave = "";
    }
}
