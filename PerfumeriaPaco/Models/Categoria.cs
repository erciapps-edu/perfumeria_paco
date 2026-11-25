namespace PerfumeriaPaco.Models;

public class Categoria
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? FamiliaOlfativa { get; set; }
    public string? Descripcion { get; set; }

    public override string ToString() => Nombre;
}
