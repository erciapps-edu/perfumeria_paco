using System.Text.Json.Serialization;

namespace PerfumeriaPaco.Models;

public class Proveedor
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Pais { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }

    [JsonIgnore]
    public string DetallesContacto
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Pais) && !string.IsNullOrWhiteSpace(Email))
            {
                return $"{Pais} · {Email}";
            }

            if (!string.IsNullOrWhiteSpace(Pais))
            {
                return Pais;
            }

            if (!string.IsNullOrWhiteSpace(Email))
            {
                return Email;
            }

            return string.Empty;
        }
    }

    public override string ToString() => Nombre;
}
