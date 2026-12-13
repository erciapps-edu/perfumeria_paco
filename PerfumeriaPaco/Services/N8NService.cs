using System;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using Avalonia.Collections;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using PerfumeriaPaco.Models;

namespace PerfumeriaPaco.Services;

public class N8NService
{
    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(30)
    };

    private static Bitmap? _placeholderCache;

    // Puerto 11078 corresponde al n8n de dam78 (usar 11083 para dam83)
    private const string BaseUrl = "http://192.168.29.12:11078/webhook";

    public async Task<AvaloniaList<Perfume>> SelectPerfumes()
    {
        AvaloniaList<Perfume> perfumes = new();
        using var doc = await ObtenerDocumentoJsonAsync("/perfumes");
        if (doc == null || doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return perfumes;
        }

        foreach (var producto in doc.RootElement.EnumerateArray())
        {
            if (producto.ValueKind != JsonValueKind.Object || !producto.TryGetProperty("id", out var idProp))
            {
                continue;
            }

            perfumes.Add(new Perfume
            {
                Id = idProp.GetInt32(),
                Nombre = LeerTexto(producto, "nombre") ?? string.Empty,
                ReferenciaSku = LeerTexto(producto, "referenciaSku") ?? string.Empty,
                CategoriaId = producto.GetProperty("categoriaId").GetInt32(),
                CategoriaNombre = LeerTexto(producto, "categoriaNombre") ?? string.Empty,
                ProveedorId = producto.GetProperty("proveedorId").GetInt32(),
                ProveedorNombre = LeerTexto(producto, "proveedorNombre") ?? string.Empty,
                Precio = producto.TryGetProperty("precio", out var precioProp) ? LeerDecimal(precioProp) : 0m,
                Stock = producto.GetProperty("stock").GetInt32(),
                VolumenMl = producto.GetProperty("volumenMl").GetInt32(),
                Genero = LeerTexto(producto, "genero") ?? "Unisex",
                FechaLanzamiento = LeerFecha(producto, "fechaLanzamiento"),
                EsEdicionLimitada = producto.GetProperty("esEdicionLimitada").GetBoolean(),
                NotasEdicionLimitada = LeerTexto(producto, "notasEdicionLimitada"),
                TieneDescuento = producto.GetProperty("tieneDescuento").GetBoolean(),
                PorcentajeDescuento = producto.TryGetProperty("porcentajeDescuento", out var descProp)
                    ? LeerDecimal(descProp)
                    : 0m,
                Descripcion = LeerTexto(producto, "descripcion"),
                Activo = producto.GetProperty("activo").GetBoolean()
            });
        }

        return perfumes;
    }

    public async Task<Perfume> CrearPerfume(Perfume perfume)
    {
        using var response = await Client.PostAsJsonAsync(BaseUrl + "/perfumes", perfume);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        perfume.Id = LeerIdRespuesta(json);
        return perfume;
    }

    public async Task<Perfume> ActualizarPerfume(Perfume perfume)
    {
        using var response = await Client.PutAsJsonAsync(BaseUrl + "/perfumes?id=" + perfume.Id, perfume);
        response.EnsureSuccessStatusCode();
        return perfume;
    }

    public async Task EliminarPerfume(int idPerfume)
    {
        using var response = await Client.DeleteAsync(BaseUrl + "/perfumes?id=" + idPerfume);
        response.EnsureSuccessStatusCode();
    }

    public async Task<AvaloniaList<Categoria>> SelectCategorias()
    {
        AvaloniaList<Categoria> categorias = new();
        using var doc = await ObtenerDocumentoJsonAsync("/categorias");
        if (doc == null || doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return categorias;
        }

        foreach (var categoria in doc.RootElement.EnumerateArray())
        {
            if (categoria.ValueKind != JsonValueKind.Object || !categoria.TryGetProperty("id", out var idProp))
            {
                continue;
            }

            categorias.Add(new Categoria
            {
                Id = idProp.GetInt32(),
                Nombre = LeerTexto(categoria, "nombre") ?? string.Empty,
                FamiliaOlfativa = LeerTexto(categoria, "familiaOlfativa"),
                Descripcion = LeerTexto(categoria, "descripcion")
            });
        }

        return categorias;
    }

    public async Task<Categoria> CrearCategoria(Categoria categoria)
    {
        using var response = await Client.PostAsJsonAsync(BaseUrl + "/categorias", categoria);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        categoria.Id = LeerIdRespuesta(json);
        return categoria;
    }

    public async Task<AvaloniaList<Proveedor>> SelectProveedores()
    {
        AvaloniaList<Proveedor> proveedores = new();
        using var doc = await ObtenerDocumentoJsonAsync("/proveedores");
        if (doc == null || doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return proveedores;
        }

        foreach (var proveedor in doc.RootElement.EnumerateArray())
        {
            if (proveedor.ValueKind != JsonValueKind.Object || !proveedor.TryGetProperty("id", out var idProp))
            {
                continue;
            }

            proveedores.Add(new Proveedor
            {
                Id = idProp.GetInt32(),
                Nombre = LeerTexto(proveedor, "nombre") ?? string.Empty,
                Pais = LeerTexto(proveedor, "pais"),
                Telefono = LeerTexto(proveedor, "telefono"),
                Email = LeerTexto(proveedor, "email")
            });
        }

        return proveedores;
    }

    public async Task<Proveedor> CrearProveedor(Proveedor proveedor)
    {
        using var response = await Client.PostAsJsonAsync(BaseUrl + "/proveedores", proveedor);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        proveedor.Id = LeerIdRespuesta(json);
        return proveedor;
    }

    public async Task EnviarImagenes(IStorageFile imagen, int idPerfume)
    {
        using var contenido = new MultipartFormDataContent();

        await using var stream = await imagen.OpenReadAsync();
        using var archivo = new StreamContent(stream);

        archivo.Headers.ContentType = new MediaTypeHeaderValue(ObtenerTipoMime(imagen.Name));
        contenido.Add(archivo, "imagen", imagen.Name);

        using var response = await Client.PostAsync(BaseUrl + "/imagenes?perfumeId=" + idPerfume, contenido);
        response.EnsureSuccessStatusCode();
    }

    public async Task<AvaloniaList<string>> ObtenerImagenes(int idPerfume)
    {
        AvaloniaList<string> listaUrlImagenes = new();
        using var doc = await ObtenerDocumentoJsonAsync("/lista?perfumeId=" + idPerfume);
        if (doc == null || doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return listaUrlImagenes;
        }

        foreach (var elemento in doc.RootElement.EnumerateArray())
        {
            if (elemento.ValueKind == JsonValueKind.Object
                && elemento.TryGetProperty("name", out var prop)
                && prop.ValueKind == JsonValueKind.String)
            {
                string? nombre = prop.GetString();
                if (!string.IsNullOrWhiteSpace(nombre))
                {
                    string urlImagen = BaseUrl + "/imagenes?perfumeId=" + idPerfume + "&nombre=" + Uri.EscapeDataString(nombre);
                    listaUrlImagenes.Add(urlImagen);
                }
            }
        }

        return listaUrlImagenes;
    }

    public async Task<Bitmap?> DescargarImagen(string urlImagen)
    {
        using var response = await Client.GetAsync(urlImagen);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        await using var stream = await response.Content.ReadAsStreamAsync();
        return new Bitmap(stream);
    }

    public async Task EliminarImagen(string nombre, int idPerfume)
    {
        using var response = await Client.DeleteAsync(
            BaseUrl + "/imagenes?perfumeId=" + idPerfume + "&nombre=" + Uri.EscapeDataString(nombre));
        response.EnsureSuccessStatusCode();
    }

    public Bitmap ObtenerImagenPlaceholder()
    {
        if (_placeholderCache == null)
        {
            using var stream = AssetLoader.Open(new Uri("avares://PerfumeriaPaco/Assets/perfume-placeholder.png"));
            _placeholderCache = new Bitmap(stream);
        }

        return _placeholderCache;
    }

    private static async Task<JsonDocument?> ObtenerDocumentoJsonAsync(string ruta)
    {
        using var response = await Client.GetAsync(BaseUrl + ruta);
        response.EnsureSuccessStatusCode();

        string contenido = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(contenido))
        {
            return null;
        }

        return JsonDocument.Parse(contenido);
    }

    private static decimal LeerDecimal(JsonElement elemento)
    {
        if (elemento.ValueKind == JsonValueKind.Number)
        {
            return elemento.GetDecimal();
        }

        if (elemento.ValueKind == JsonValueKind.String
            && decimal.TryParse(elemento.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var valor))
        {
            return valor;
        }

        return 0m;
    }

    private static string? LeerTexto(JsonElement objeto, string propiedad)
    {
        if (objeto.TryGetProperty(propiedad, out var valor) && valor.ValueKind == JsonValueKind.String)
        {
            return valor.GetString();
        }

        return null;
    }

    private static DateTimeOffset? LeerFecha(JsonElement objeto, string propiedad)
    {
        if (!objeto.TryGetProperty(propiedad, out var valor) || valor.ValueKind == JsonValueKind.Null)
        {
            return null;
        }

        if (valor.ValueKind == JsonValueKind.String && DateTimeOffset.TryParse(valor.GetString(), out var fecha))
        {
            return fecha;
        }

        return null;
    }

    private static int LeerIdRespuesta(JsonElement json)
    {
        if (json.ValueKind == JsonValueKind.Array && json.GetArrayLength() > 0)
        {
            return json[0].GetProperty("id").GetInt32();
        }

        return json.GetProperty("id").GetInt32();
    }

    private static string ObtenerTipoMime(string nombreArchivo)
    {
        return Path.GetExtension(nombreArchivo).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "application/octet-stream"
        };
    }
}
