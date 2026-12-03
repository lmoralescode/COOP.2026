using COOPERATIVA.V2.Model;

namespace COOPERATIVA.V2.Services;

public static class SesionActual
{
    public static Socios? Socio { get; set; }

    public static bool EsAdministrador =>
        string.Equals(
            Socio?.Rol?.Trim(),
            "Administrador",
            StringComparison.OrdinalIgnoreCase);

    public static bool EsUsuario =>
        string.Equals(
            Socio?.Rol?.Trim(),
            "Usuario",
            StringComparison.OrdinalIgnoreCase);

    public static void CerrarSesion()
    {
        Socio = null;
    }
}