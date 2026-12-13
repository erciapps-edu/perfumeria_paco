using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace PerfumeriaPaco.Models;

public partial class Perfume : ObservableObject
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string ReferenciaSku { get; set; } = string.Empty;
    public int CategoriaId { get; set; }
    public string CategoriaNombre { get; set; } = string.Empty;
    public int ProveedorId { get; set; }
    public string ProveedorNombre { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public int Stock { get; set; }
    public int VolumenMl { get; set; } = 100;
    public string Genero { get; set; } = "Unisex";
    public DateTimeOffset? FechaLanzamiento { get; set; } = DateTimeOffset.Now;
    public bool EsEdicionLimitada { get; set; }
    public string? NotasEdicionLimitada { get; set; }
    public bool TieneDescuento { get; set; }
    public decimal PorcentajeDescuento { get; set; }
    public string? Descripcion { get; set; }
    public bool Activo { get; set; } = true;

    [JsonIgnore]
    public List<ImagenPerfume> Imagenes { get; set; } = new();

    [JsonIgnore]
    [ObservableProperty]
    private Bitmap? _miniaturaPrincipal;

    [JsonIgnore]
    public decimal PrecioFinal
    {
        get
        {
            if (TieneDescuento && PorcentajeDescuento > 0)
            {
                return Math.Round(Precio * (1 - PorcentajeDescuento / 100m), 2);
            }
            return Precio;
        }
    }

    [JsonIgnore]
    public bool StockBajo => Stock <= 5;

    [JsonIgnore]
    public string EstadoTexto => Activo ? "Activo" : "Inactivo";
}
