using System;

namespace COOPERATIVA.V2.Model;

public class RecordatorioCuota
{
    public int PrestamoId { get; set; }

    public string NumeroPrestamo { get; set; } = string.Empty;

    public string SocioNombre { get; set; } = string.Empty;

    public string SocioCedula { get; set; } = string.Empty;

    public int NumeroCuota { get; set; }

    public decimal MontoCuota { get; set; }

    public DateTime FechaVencimiento { get; set; }

    public string Estado { get; set; } = string.Empty;

    public int DiasRestantes { get; set; }

    public string FechaVencimientoTexto =>
        FechaVencimiento.ToString("dd/MM/yyyy");

    public string MontoCuotaTexto =>
        $"RD$ {MontoCuota:N2}";

    public string Descripcion =>
        $"Cuota {NumeroCuota} - {NumeroPrestamo}";

    public string DetalleEstado
    {
        get
        {
            if (Estado == "Pagada")
                return "Cuota pagada";

            if (Estado == "Vencida")
                return $"Vencida hace {Math.Abs(DiasRestantes)} días";

            if (DiasRestantes == 0)
                return "Vence hoy";

            return $"Vence en {DiasRestantes} días";
        }
    }
}