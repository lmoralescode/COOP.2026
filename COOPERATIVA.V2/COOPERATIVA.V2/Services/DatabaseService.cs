
using SQLite;
using Microsoft.Maui.Storage;
using COOPERATIVA.V2.Model;

namespace COOPERATIVA.V2.Services;

public class DatabaseService
{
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

            await _database.CreateTableAsync<Socios>();
            await _database.CreateTableAsync<Ahorros>();

            _databaseInitialized = true;
        }
        finally
        {
            _initializationLock.Release();
        }

        await _database.ExecuteAsync(@"
            CREAR ÍNDICE ÚNICO SI NO EXISTE IX_Socios_Correo
            EN Socios(Correo COLLATE NOCASE)
            DONDE Correo NO ES NULO Y Correo != '';");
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

        return await _database.InsertAsync(socio);
    }

    // Actualizar un socio existente.
    public async Task<int> ActualizarSocioAsync(Socios socio)
    {
        await InitializeAsync();

        return await _database.UpdateAsync(socio);
    }

    // Eliminar un socio.
    public async Task<int> EliminarSocioAsync(Socios socio)
    {
        await InitializeAsync();

        return await _database.DeleteAsync(socio);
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
}
