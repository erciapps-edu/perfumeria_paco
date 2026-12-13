using System.Text.Json.Serialization;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.ComponentModel;

namespace PerfumeriaPaco.Models;

public partial class ImagenPerfume : ObservableObject
{
    public int Id { get; set; }
    public int PerfumeId { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public string RutaDropbox { get; set; } = string.Empty;
    public string UrlPublica { get; set; } = string.Empty;
    public bool EsPrincipal { get; set; }
    public int Orden { get; set; }

    [JsonIgnore]
    public bool EsPlaceholder { get; set; }

    [JsonIgnore]
    public IStorageFile? ArchivoLocal { get; set; }

    [JsonIgnore]
    [ObservableProperty]
    private Bitmap? _miniatura;

    [JsonIgnore]
    public bool PuedeEliminar => !EsPlaceholder;
}
