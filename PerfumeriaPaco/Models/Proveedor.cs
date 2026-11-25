namespace PerfumeriaPaco.Models;

public class Proveedor
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Pais { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }

    public override string ToString() => Nombre;
}
