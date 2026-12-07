namespace ZentriRad.Infrastructure.Data;

/// <summary>
/// Opciones de la sección <c>DatabaseInitialization</c>.
/// </summary>
public class DatabaseInitializationOptions
{
    public const string SectionName = "DatabaseInitialization";

    /// <summary>
    /// Aplica las migraciones pendientes al iniciar. Si es <c>null</c>, solo se aplican en Development.
    /// </summary>
    public bool? ApplyMigrations { get; set; }
}
