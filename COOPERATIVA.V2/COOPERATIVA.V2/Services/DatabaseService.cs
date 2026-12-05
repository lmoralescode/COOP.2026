
using SQLite;
using Microsoft.Maui.Storage;
using COOPERATIVA.V2.Model;
using COOPERATIVA.V2.Services;
using System;

namespace COOPERATIVA.V2.Services;

public class DatabaseService
{
    // DATOS PROTEGIDOS DEL ADMINISTRADOR PRINCIPAL
    private const string CorreoAdministrador = "lmorales@gmail.com";
    private const string ClaveAdministrador = "CoopAdmin2026!";
    private const string CedulaAdministrador = "ADMIN-0001";

    private readonly SQLiteAsyncConnection _database;
    private readonly SemaphoreSlim _initializationLock = new(1, 1);

    private bool _databaseInitialized;

    public DatabaseService()
    {
        string databasePath = Path.Combine(
            FileSystem.AppDataDirectory,
            "Cooperativa.db3"
        );

        _database = new SQLiteAsyncConnection(databasePath);
    }

    // Inicialización de la base de datos.
    public async Task InitializeAsync()
    {
        if (_databaseInitialized)
            return;

        await _initializationLock.WaitAsync();

        try
        {
            if (_databaseInitialized)
                return;

            // PRIMERO CREAR LAS TABLAS.
            await _database.CreateTableAsync<Socios>();
            await _database.CreateTableAsync<Ahorros>();
            await _database.CreateTableAsync<Prestamos>();
            await _database.CreateTableAsync<Pagos>();

            // Incorporar la columna Rol a las bases de datos existentes.
            var columnasSocios = await _database.GetTableInfoAsync("Socios");

            if (!columnasSocios.Any(c =>
                c.Name.Equals("Rol", StringComparison.OrdinalIgnoreCase)))
            {
                await _database.ExecuteAsync(
                    "ALTER TABLE Socios ADD COLUMN Rol TEXT NOT NULL DEFAULT 'Usuario'");
            }

            // ÍNDICE ÚNICO PARA EL CORREO.
            await _database.ExecuteAsync(@"
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Socios_Correo
            ON Socios(Correo COLLATE NOCASE)
            WHERE Correo IS NOT NULL AND Correo != '';
        ");

            // EVITAR REGISTRAR DOS VECES LA MISMA CUOTA.
            await _database.ExecuteAsync(@"
            CREATE UNIQUE INDEX IF NOT EXISTS IX_Pagos_Prestamo_Cuota
            ON Pagos(PrestamoId, NumeroCuota);
        ");

            // RESTABLECER EL ROL DEL ADMINISTRADOR.
            await _database.ExecuteAsync(@"
            UPDATE Socios
            SET Rol = 'Administrador'
            WHERE LOWER(TRIM(Correo)) = 'lmorales@gmail.com';
        ");

            // RESTABLECER LA CONTRASEÑA DEL ADMINISTRADOR.
            await _database.ExecuteAsync(@"
            UPDATE Socios
            SET Clave = 'CoopAdmin2026!'
            WHERE LOWER(TRIM(Correo)) = 'lmorales@gmail.com';
        ");

            // AHORA VERIFICAR SI EXISTE EL ADMINISTRADOR.
            var sociosRegistrados = await _database
                .Table<Socios>()
                .ToListAsync();

            var administrador = sociosRegistrados.FirstOrDefault(s =>
                string.Equals(
                    s.Correo?.Trim(),
                    CorreoAdministrador,
                    StringComparison.OrdinalIgnoreCase));

            // CREAR LA CUENTA SI NO EXISTE.
            if (administrador == null)
            {
                administrador = new Socios
                {
                    Nombre = "Administrador",
                    Apellidos = "Principal",
                    Cedula = CedulaAdministrador,
                    Telefono = string.Empty,
                    Direccion = string.Empty,
                    Correo = CorreoAdministrador,
                    Clave = ClaveAdministrador,
                    FechaNacimiento = DateTime.Today,
                    FechaIngreso = DateTime.Today,
                    TipoSocio = "Regular",
                    Estado = "Activo",
                    Rol = "Administrador"
                };

                await _database.InsertAsync(administrador);
            }
            else
            {
                // RESTABLECER LOS DATOS PROTEGIDOS.
                administrador.Rol = "Administrador";
                administrador.Clave = ClaveAdministrador;
                administrador.Estado = "Activo";

                await _database.UpdateAsync(administrador);
            }

            _databaseInitialized = true;
        }
        finally
        {
            // LIBERAR SIEMPRE EL BLOQUEO.
            _initializationLock.Release();
        }
    }




    // Obtener todos los socios.
    public async Task<List<Socios>> ObtenerSociosAsync()
    {
        await InitializeAsync();

        return await _database.Table<Socios>()
            .OrderBy(s => s.Nombre)
            .ToListAsync();
    }

    // Buscar un socio por su ID.
    public async Task<Socios?> ObtenerSocioPorIdAsync(int id)
    {
        await InitializeAsync();

        return await _database.Table<Socios>()
            .Where(s => s.Id == id)
            .FirstOrDefaultAsync();
    }

    // Registrar un socio nuevo.
    public async Task<int> InsertarSocioAsync(Socios socio)
    {
        await InitializeAsync();

        // PROTEGER LA CUENTA PRINCIPAL DE ADMINISTRADOR.
        if (string.Equals(
                socio.Correo?.Trim(),
                CorreoAdministrador,
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                socio.Cedula?.Trim(),
                CedulaAdministrador,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "No se puede registrar otra cuenta con los datos del administrador principal.");
        }

        // TODOS LOS SOCIOS NUEVOS SE REGISTRAN COMO USUARIOS.
        socio.Rol = "Usuario";

        return await _database.InsertAsync(socio);
    }

    // Actualizar un socio existente.
    public async Task<int> ActualizarSocioAsync(Socios socio)
    {
        await InitializeAsync();

        // BUSCAR EL REGISTRO ORIGINAL EN LA BASE DE DATOS.
        var socioOriginal = await _database.Table<Socios>()
            .Where(s => s.Id == socio.Id)
            .FirstOrDefaultAsync();

        if (socioOriginal == null)
        {
            throw new InvalidOperationException(
                "El socio que deseas actualizar no existe.");
        }

        // VERIFICAR QUE EL USUARIO TENGA PERMISO PARA EDITAR.
        if (!SesionActual.EsAdministrador)
        {
            if (SesionActual.Socio == null ||
                socioOriginal.Id != SesionActual.Socio.Id)
            {
                throw new InvalidOperationException(
                    "No tienes permiso para modificar los datos de otro socio.");
            }

            // IMPEDIR QUE UN USUARIO CAMBIE SU PROPIO ROL.
            socio.Rol = socioOriginal.Rol;
        }

        // PROTEGER LA IDENTIDAD DE LA CUENTA PRINCIPAL.
        if (string.Equals(
                socioOriginal.Correo?.Trim(),
                CorreoAdministrador,
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(
                socioOriginal.Cedula?.Trim(),
                CedulaAdministrador,
                StringComparison.OrdinalIgnoreCase))
        {
            if (!SesionActual.EsAdministrador)
            {
                throw new InvalidOperationException(
                    "No tienes permiso para modificar la cuenta principal de administrador.");
            }

            // CONSERVAR LOS DATOS PROTEGIDOS DEL ADMINISTRADOR.
            socio.Rol = "Administrador";
            socio.Correo = CorreoAdministrador;
            socio.Cedula = CedulaAdministrador;
        }

        return await _database.UpdateAsync(socio);
    }


    // Eliminar un socio y todos sus registros relacionados.
    public async Task<int> EliminarSocioAsync(Socios socio)
    {
        await InitializeAsync();

        // PROTEGER LA ELIMINACIÓN DE SOCIOS.
        if (!SesionActual.EsAdministrador)
        {
            throw new InvalidOperationException(
                "No tienes permiso para eliminar socios.");
        }

        // PROTEGER LA CUENTA PRINCIPAL DE ADMINISTRADOR
        if (string.Equals(
                socio.Correo?.Trim(),
                CorreoAdministrador,
                StringComparison.OrdinalIgnoreCase) ||
            socio.Cedula == CedulaAdministrador)
        {
            throw new InvalidOperationException(
                "La cuenta principal de administrador está protegida y no puede eliminarse.");
        }

        int resultado = 0;

        // ELIMINAR TODOS LOS REGISTROS EN UNA SOLA TRANSACCIÓN
        await _database.RunInTransactionAsync(connection =>
        {
            // ELIMINAR LOS PAGOS DEL SOCIO.
            connection.Execute(@"
            DELETE FROM Pagos
            WHERE PrestamoId IN (
                SELECT Id FROM Prestamos
                WHERE SocioCedula = ?
            );
        ", socio.Cedula);

            // ELIMINAR LOS PRÉSTAMOS DEL SOCIO.
            connection.Execute(
                "DELETE FROM Prestamos WHERE SocioCedula = ?",
                socio.Cedula);

            // ELIMINAR LOS AHORROS Y RETIROS DEL SOCIO.
            connection.Execute(
                "DELETE FROM Ahorros WHERE SocioCedula = ?",
                socio.Cedula);

            // ELIMINAR PAGOS CUYOS PRÉSTAMOS YA NO EXISTEN.
            connection.Execute(@"
            DELETE FROM Pagos
            WHERE PrestamoId NOT IN (
                SELECT Id FROM Prestamos
            );
        ");

            // ELIMINAR PRÉSTAMOS CUYOS SOCIOS YA NO EXISTEN.
            connection.Execute(@"
            DELETE FROM Prestamos
            WHERE SocioCedula NOT IN (
                SELECT Cedula FROM Socios
            );
        ");

            // ELIMINAR EL SOCIO.
            resultado = connection.Delete<Socios>(socio.Id);
        });

        return resultado;
    }


    // VERIFICAR SI LA CÉDULA YA EXISTE
    public async Task<bool> ExisteCedulaAsync(
        string cedula,
        int? excluirId = null)
    {
        await InitializeAsync();

        if (excluirId.HasValue)
        {
            return await _database.Table<Socios>()
                .Where(s =>
                    s.Cedula == cedula &&
                    s.Id != excluirId.Value)
                .FirstOrDefaultAsync() != null;
        }

        return await _database.Table<Socios>()
            .Where(s => s.Cedula == cedula)
            .FirstOrDefaultAsync() != null;
    }

    // VALIDAR CREDENCIALES DEL SOCIO
    public async Task<Socios?> ValidarCredencialesAsync(
        string correo,
        string clave)
    {
        await InitializeAsync();

        string correoLimpio = correo.Trim().ToLowerInvariant();

        return await _database.Table<Socios>()
            .Where(s =>
                s.Correo == correoLimpio &&
                s.Clave == clave &&
                s.Estado == "Activo")
            .FirstOrDefaultAsync();
    }

    // VERIFICAR SI EL CORREO YA EXISTE
    public async Task<bool> ExisteCorreoAsync(
        string correo,
        int? excluirId = null)
    {
        await InitializeAsync();

        if (string.IsNullOrWhiteSpace(correo))
            return false;

        string correoLimpio = correo.Trim();

        var socios = await _database.Table<Socios>().ToListAsync();

        return socios.Any(s =>
            !string.IsNullOrWhiteSpace(s.Correo) &&
            string.Equals(
                s.Correo.Trim(),
                correoLimpio,
                StringComparison.OrdinalIgnoreCase) &&
            (!excluirId.HasValue || s.Id != excluirId.Value));
    }

    public async Task<List<Ahorros>> ObtenerMovimientosAhorroAsync(
        string cedula)
    {
        await InitializeAsync();

        return await _database.Table<Ahorros>()
            .Where(m => m.SocioCedula == cedula)
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.Id)
            .ToListAsync();
    }

    public async Task<decimal> ObtenerBalanceAhorroAsync(string cedula)
    {
        await InitializeAsync();

        var movimientos = await _database.Table<Ahorros>()
            .Where(m => m.SocioCedula == cedula)
            .ToListAsync();

        return movimientos.Sum(m =>
            m.Tipo == "Depósito" ? m.Monto : -m.Monto);
    }

    public async Task RegistrarMovimientoAhorroAsync(Ahorros movimiento)
    {
        await InitializeAsync();

        await _database.RunInTransactionAsync(connection =>
        {
            var socio = connection.Table<Socios>()
                .FirstOrDefault(s => s.Cedula == movimiento.SocioCedula);

            if (socio == null)
                throw new InvalidOperationException(
                    "El socio seleccionado no existe en la base de datos.");

            // Verificar que la cuenta de ahorro pertenece al usuario conectado.
            if (!SesionActual.EsAdministrador &&
                (SesionActual.Socio == null ||
                 !string.Equals(
                     socio.Cedula, 
                     SesionActual.Socio.Cedula,
                     StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException(
                    "No tienes permiso para registrar movimientos de ahorro de otro socio.");
            }

            if (movimiento.Monto <= 0)
                throw new InvalidOperationException(
                    "El monto debe ser mayor que cero.");

            if (movimiento.Tipo != "Depósito" &&
                movimiento.Tipo != "Retiro")
                throw new InvalidOperationException(
                    "El tipo de movimiento no es válido.");

            var movimientos = connection.Table<Ahorros>()
                .Where(m => m.SocioCedula == movimiento.SocioCedula)
                .ToList();

            decimal balance = movimientos.Sum(m =>
                m.Tipo == "Depósito" ? m.Monto : -m.Monto);

            if (movimiento.Tipo == "Retiro" &&
                movimiento.Monto > balance)
            {
                throw new InvalidOperationException(
                    $"Fondos insuficientes. Disponible: RD$ {balance:N2}.");
            }

            movimiento.SocioNombre = socio.NombreCompleto;

            connection.Insert(movimiento);
        });
    }

    // ==========================================
    // PRÉSTAMOS
    // ==========================================

    // Obtener todos los préstamos.
    public async Task<List<Prestamos>> ObtenerPrestamosAsync()
    {
        await InitializeAsync();

        var socios = await _database.Table<Socios>()
            .ToListAsync();

        var prestamos = await _database.Table<Prestamos>()
            .OrderByDescending(p => p.Fecha)
            .ThenByDescending(p => p.Id)
            .ToListAsync();

        return prestamos
            .Where(p => socios.Any(s =>
                s.Cedula == p.SocioCedula))
            .ToList();
    }

    // Registrar un préstamo.
    public async Task<Prestamos> RegistrarPrestamoAsync(
        Prestamos prestamo)
    {
        await InitializeAsync();

        await _database.RunInTransactionAsync(connection =>
        {
            var socio = connection.Table<Socios>()
                .FirstOrDefault(s => s.Cedula == prestamo.SocioCedula);

            if (socio == null)
                throw new InvalidOperationException(
                    "El socio seleccionado no existe en la base de datos.");

            if (prestamo.Monto <= 0)
                throw new InvalidOperationException(
                    "El monto del préstamo debe ser mayor que cero.");

            if (prestamo.TotalPagar <= 0)
                throw new InvalidOperationException(
                    "El total a pagar debe ser mayor que cero.");

            prestamo.SocioNombre = socio.NombreCompleto;

            // SQLite genera el identificador automáticamente.
            connection.Insert(prestamo);

            // Generar el número incluyendo el nombre del socio y el ID.
            string nombreSocio = socio.Nombre
                .Trim()
                .ToUpperInvariant()
                .Replace(" ", "");

            prestamo.NumeroPrestamo =
                $"PRE-{nombreSocio}-{prestamo.Id:0000}";

            connection.Update(prestamo);
        });

        return prestamo;
    }


    // ==========================================
    // PAGOS
    // ==========================================

    // Obtener los pagos de un préstamo.
    public async Task<List<Pagos>> ObtenerPagosPorPrestamoAsync(
        int prestamoId)
    {
        await InitializeAsync();

        return await _database.Table<Pagos>()
            .Where(p => p.PrestamoId == prestamoId)
            .OrderBy(p => p.NumeroCuota)
            .ToListAsync();
    }

    // Registrar un pago y actualizar el préstamo.
    public async Task<Pagos> RegistrarPagoAsync(Pagos pago)
    {
        await InitializeAsync();

        await _database.RunInTransactionAsync(connection =>
        {
            var prestamo = connection.Table<Prestamos>()
                .FirstOrDefault(p => p.Id == pago.PrestamoId);

            if (prestamo == null)
                throw new InvalidOperationException(
                    "El préstamo seleccionado no existe.");

            // Verificar que el préstamo pertenece al usuario conectado.
            if (!SesionActual.EsAdministrador &&
                (SesionActual.Socio == null ||
                 !string.Equals(
                     prestamo.SocioCedula,
                     SesionActual.Socio.Cedula,
                     StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException(
                    "No tienes permiso para registrar pagos de otro socio.");
            }

            if (pago.NumeroCuota <= 0)
                throw new InvalidOperationException(
                    "El número de cuota debe ser mayor que cero.");

            if (pago.Monto <= 0)
                throw new InvalidOperationException(
                    "El monto del pago debe ser mayor que cero.");

            bool cuotaExiste = connection.Table<Pagos>()
                .Any(p =>
                    p.PrestamoId == pago.PrestamoId &&
                    p.NumeroCuota == pago.NumeroCuota);

            if (cuotaExiste)
                throw new InvalidOperationException(
                    "Esta cuota ya fue registrada.");

            decimal saldoPendiente = Math.Max(
                0m,
                prestamo.TotalPagar - prestamo.TotalPagado);

            if (saldoPendiente <= 0)
                throw new InvalidOperationException(
                    "Este préstamo ya está completamente pagado.");

            if (pago.Monto > saldoPendiente)
                throw new InvalidOperationException(
                    $"El pago no puede superar el saldo de RD$ {saldoPendiente:N2}.");

            pago.SocioNombre = prestamo.SocioNombre;
            pago.Estado = "Pagado";

            // Guardar el pago.
            connection.Insert(pago);

            // Actualizar el total pagado del préstamo.
            prestamo.TotalPagado += pago.Monto;

            connection.Update(prestamo);
        });

        return pago;
    }


    // ==========================================
    // ESTADÍSTICAS FINANCIERAS
    // ==========================================

    // Obtener todos los movimientos de ahorro.
    public async Task<List<Ahorros>> ObtenerTodosMovimientosAhorroAsync()
    {
        await InitializeAsync();

        if (!SesionActual.EsAdministrador)
            throw new InvalidOperationException(
                "No tienes permiso para consultar las estadísticas financieras.");

        return await _database.Table<Ahorros>()
            .OrderByDescending(m => m.Fecha)
            .ThenByDescending(m => m.Id)
            .ToListAsync();
    }

    // Obtener todos los pagos registrados.
    public async Task<List<Pagos>> ObtenerTodosPagosAsync()
    {
        await InitializeAsync();

        if (!SesionActual.EsAdministrador)
            throw new InvalidOperationException(
                "No tienes permiso para consultar las estadísticas financieras.");

        return await _database.Table<Pagos>()
            .OrderByDescending(p => p.Fecha)
            .ThenByDescending(p => p.Id)
            .ToListAsync();
    }

    // Obtener el resumen general de las estadísticas financieras.
    public async Task<(
        int TotalSocios,
        int PrestamosActivos,
        decimal TotalDepositos,
        decimal TotalRetiros,
        decimal AhorrosAcumulados,
        decimal TotalPrestado,
        decimal SaldoPendiente,
        decimal TotalPagos
    )> ObtenerEstadisticasFinancierasAsync()
    {
        await InitializeAsync();

        if (!SesionActual.EsAdministrador)
            throw new InvalidOperationException(
                "No tienes permiso para consultar las estadísticas financieras.");

        // RECUPERAR LOS DATOS EXISTENTES.
        var socios = await ObtenerSociosAsync();
        var movimientos = await ObtenerTodosMovimientosAhorroAsync();
        var prestamos = await ObtenerPrestamosAsync();
        var pagos = await ObtenerTodosPagosAsync();

        // TOTAL DE SOCIOS, EXCLUYENDO AL ADMINISTRADOR.
        int totalSocios = socios.Count(s =>
            !string.Equals(
                s.Rol?.Trim(),
                "Administrador",
                StringComparison.OrdinalIgnoreCase));

        // CALCULAR DEPÓSITOS.
        decimal totalDepositos = movimientos
            .Where(m => string.Equals(
                m.Tipo?.Trim(),
                "Depósito",
                StringComparison.OrdinalIgnoreCase))
            .Sum(m => m.Monto);

        // CALCULAR RETIROS.
        decimal totalRetiros = movimientos
            .Where(m => string.Equals(
                m.Tipo?.Trim(),
                "Retiro",
                StringComparison.OrdinalIgnoreCase))
            .Sum(m => m.Monto);

        // BALANCE GENERAL DE AHORROS.
        decimal ahorrosAcumulados = totalDepositos - totalRetiros;

        // PRÉSTAMOS ACTIVOS.
        int prestamosActivos = prestamos.Count(p =>
            p.SaldoPendiente > 0);

        // TOTAL DE CAPITAL PRESTADO.
        decimal totalPrestado = prestamos.Sum(p => p.Monto);

        // SALDO PENDIENTE POR RECUPERAR.
        decimal saldoPendiente = prestamos.Sum(p =>
            p.SaldoPendiente);

        // TOTAL DE PAGOS EFECTIVAMENTE REGISTRADOS.
        decimal totalPagos = pagos
            .Where(p => string.Equals(
                p.Estado?.Trim(),
                "Pagado",
                StringComparison.OrdinalIgnoreCase))
            .Sum(p => p.Monto);

        return (
            totalSocios,
            prestamosActivos,
            totalDepositos,
            totalRetiros,
            ahorrosAcumulados,
            totalPrestado,
            saldoPendiente,
            totalPagos
        );
    }

    // LIMPIAR LOS MOVIMIENTOS INCORRECTOS DE AHORROS.
    public async Task<int> LimpiarMovimientosAhorroAsync()
    {
        await InitializeAsync();

        if (!SesionActual.EsAdministrador)
            throw new InvalidOperationException(
                "Solo el administrador puede limpiar los movimientos de ahorro.");

        return await _database.ExecuteAsync(
            "DELETE FROM Ahorros;");
    }

    // LIMPIAR LOS PAGOS INCORRECTOS.
    public async Task<int> LimpiarPagosAsync()
    {
        await InitializeAsync();

        if (!SesionActual.EsAdministrador)
            throw new InvalidOperationException(
                "Solo el administrador puede limpiar los pagos.");

        return await _database.ExecuteAsync(
            "DELETE FROM Pagos;");
    }

}
