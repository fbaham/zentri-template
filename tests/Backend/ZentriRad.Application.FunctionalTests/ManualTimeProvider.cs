namespace ZentriRad.Application.FunctionalTests;

// Reloj controlable para pruebas que dependen de la hora actual. Evita agregar un paquete solo para esto.
public sealed class ManualTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now.ToUniversalTime();
}
