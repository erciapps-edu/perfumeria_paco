using System;
using System.Threading.Tasks;
using Avalonia.Collections;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Material.Icons;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using PerfumeriaPaco.Models;
using PerfumeriaPaco.Services;

namespace PerfumeriaPaco.ViewModels;

public partial class AltasViewModel : ViewModelBase
{
    private readonly NavigationService? _navigationService;
    private readonly N8NService? _n8nService;
    private readonly FilePickerService _filePickerService = new();

    [ObservableProperty] private AvaloniaList<Categoria> _categorias = new();
    [ObservableProperty] private AvaloniaList<Proveedor> _proveedores = new();
    [ObservableProperty] private AvaloniaList<ImagenPerfume> _imagenesPendientes = new();

    [ObservableProperty] private string _nombre = string.Empty;
    [ObservableProperty] private string _referenciaSku = string.Empty;
    [ObservableProperty] private Categoria? _categoriaSeleccionada;
    [ObservableProperty] private Proveedor? _proveedorSeleccionado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PrecioFinalCalculado))]
    private decimal? _precio = 49.90m;

    [ObservableProperty] private int? _stock = 10;
    [ObservableProperty] private int? _volumenMl = 100;
    [ObservableProperty] private string _genero = "Unisex";
    [ObservableProperty] private AvaloniaList<string> _generos = new() { "Hombre", "Mujer", "Unisex" };
    [ObservableProperty] private DateTimeOffset? _fechaLanzamiento = DateTimeOffset.Now;
    [ObservableProperty] private bool _esEdicionLimitada;
    [ObservableProperty] private string _notasEdicionLimitada = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PrecioFinalCalculado))]
    private bool _tieneDescuento;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PrecioFinalCalculado))]
    private decimal? _porcentajeDescuento = 10m;

    [ObservableProperty] private string _descripcion = string.Empty;
    [ObservableProperty] private bool _activo = true;

    [ObservableProperty] private bool _estaCargando;
    [ObservableProperty] private string? _mensajeError;
    [ObservableProperty] private string? _mensajeErrorConexion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayImagenAmpliada))]
    private ImagenPerfume? _imagenAmpliada;

    public bool HayImagenAmpliada => ImagenAmpliada != null;
    public bool HayImagenesPendientes => ImagenesPendientes.Count > 0;
    public bool NoHayImagenesPendientes => ImagenesPendientes.Count == 0;

    public decimal PrecioFinalCalculado
    {
        get
        {
            decimal basePrice = Precio ?? 0m;
            if (!TieneDescuento || PorcentajeDescuento == null || PorcentajeDescuento <= 0)
            {
                return Math.Round(basePrice, 2);
            }
            return Math.Round(basePrice * (1m - PorcentajeDescuento.Value / 100m), 2);
        }
    }

    public AltasViewModel()
    {
        Titulo = "Altas";
        Icono = MaterialIconKind.PlusBoxMultiple;
    }

    public AltasViewModel(NavigationService navigationService, N8NService n8nService)
    {
        _navigationService = navigationService;
        _n8nService = n8nService;

        Titulo = "Altas";
        Icono = MaterialIconKind.PlusBoxMultiple;
    }

    [RelayCommand]
    public async Task CargarCatalogos()
    {
        if (EstaCargando || _n8nService == null)
        {
            return;
        }

        EstaCargando = true;
        MensajeErrorConexion = null;

        try
        {
            Categorias = await _n8nService.SelectCategorias();
            Proveedores = await _n8nService.SelectProveedores();
        }
        catch (Exception ex)
        {
            MensajeErrorConexion = "No se pudieron cargar categorías o proveedores: " + ex.Message;
        }
        finally
        {
            EstaCargando = false;
        }
    }

    [RelayCommand]
    public async Task SeleccionarImagenes()
    {
        try
        {
            var archivos = await _filePickerService.SeleccionarImagenes();
            foreach (var archivo in archivos)
            {
                await using var stream = await archivo.OpenReadAsync();
                var item = new ImagenPerfume
                {
                    NombreArchivo = archivo.Name,
                    ArchivoLocal = archivo,
                    Miniatura = new Bitmap(stream)
                };
                ImagenesPendientes.Add(item);
            }

            OnPropertyChanged(nameof(HayImagenesPendientes));
            OnPropertyChanged(nameof(NoHayImagenesPendientes));
        }
        catch (Exception ex)
        {
            await MostrarMensaje("Error", "No se pudieron cargar las imágenes: " + ex.Message);
        }
    }

    [RelayCommand]
    public void QuitarImagenPendiente(ImagenPerfume? imagen)
    {
        if (imagen == null)
        {
            return;
        }

        if (ImagenAmpliada == imagen)
        {
            ImagenAmpliada = null;
        }

        ImagenesPendientes.Remove(imagen);
        imagen.Miniatura?.Dispose();
        imagen.Miniatura = null;

        OnPropertyChanged(nameof(HayImagenesPendientes));
        OnPropertyChanged(nameof(NoHayImagenesPendientes));
    }

    [RelayCommand]
    public void AmpliarImagen(ImagenPerfume? imagen)
    {
        if (imagen != null)
        {
            ImagenAmpliada = imagen;
        }
    }

    [RelayCommand]
    public void CerrarImagenAmpliada()
    {
        ImagenAmpliada = null;
    }

    [RelayCommand]
    public async Task GuardarPerfume()
    {
        if (EstaCargando || _n8nService == null)
        {
            return;
        }

        if (!ValidarFormulario())
        {
            await MostrarMensaje("Formulario incompleto", MensajeError ?? "Revisa los campos obligatorios.");
            return;
        }

        EstaCargando = true;
        MensajeErrorConexion = null;

        try
        {
            var nuevoPerfume = new Perfume
            {
                Nombre = Nombre.Trim(),
                ReferenciaSku = ReferenciaSku.Trim().ToUpper(),
                CategoriaId = CategoriaSeleccionada!.Id,
                CategoriaNombre = CategoriaSeleccionada.Nombre,
                ProveedorId = ProveedorSeleccionado!.Id,
                ProveedorNombre = ProveedorSeleccionado.Nombre,
                Precio = Math.Round(Precio ?? 0m, 2),
                Stock = Stock ?? 0,
                VolumenMl = VolumenMl ?? 100,
                Genero = Genero.Trim(),
                FechaLanzamiento = FechaLanzamiento,
                EsEdicionLimitada = EsEdicionLimitada,
                NotasEdicionLimitada = EsEdicionLimitada ? NotasEdicionLimitada.Trim() : null,
                TieneDescuento = TieneDescuento,
                PorcentajeDescuento = TieneDescuento ? (PorcentajeDescuento ?? 0m) : 0m,
                Descripcion = string.IsNullOrWhiteSpace(Descripcion) ? null : Descripcion.Trim(),
                Activo = Activo
            };

            var creado = await _n8nService.CrearPerfume(nuevoPerfume);

            foreach (var img in ImagenesPendientes)
            {
                if (img.ArchivoLocal != null)
                {
                    await _n8nService.EnviarImagenes(img.ArchivoLocal, creado.Id);
                }
            }

            await MostrarMensaje("Perfume guardado", $"'{creado.Nombre}' se ha registrado correctamente.");
            LimpiarFormulario();
        }
        catch (Exception ex)
        {
            MensajeErrorConexion = ex.Message;
            await MostrarMensaje("Error al guardar", "No se pudo guardar el perfume: " + ex.Message);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    [RelayCommand]
    public void LimpiarFormulario()
    {
        Nombre = string.Empty;
        ReferenciaSku = string.Empty;
        CategoriaSeleccionada = null;
        ProveedorSeleccionado = null;
        Precio = 49.90m;
        Stock = 10;
        VolumenMl = 100;
        Genero = "Unisex";
        FechaLanzamiento = DateTimeOffset.Now;
        EsEdicionLimitada = false;
        NotasEdicionLimitada = string.Empty;
        TieneDescuento = false;
        PorcentajeDescuento = 10m;
        Descripcion = string.Empty;
        Activo = true;
        MensajeError = null;
        ImagenAmpliada = null;

        foreach (var img in ImagenesPendientes)
        {
            img.Miniatura?.Dispose();
            img.Miniatura = null;
        }
        ImagenesPendientes.Clear();

        OnPropertyChanged(nameof(HayImagenesPendientes));
        OnPropertyChanged(nameof(NoHayImagenesPendientes));
    }

    [RelayCommand]
    public void Navegar(string titulo)
    {
        _navigationService?.Navegar(titulo);
    }

    private bool ValidarFormulario()
    {
        if (string.IsNullOrWhiteSpace(Nombre))
        {
            MensajeError = "El nombre del perfume es obligatorio.";
            return false;
        }
        if (Nombre.Trim().Length > 150)
        {
            MensajeError = "El nombre no puede superar los 150 caracteres.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(ReferenciaSku))
        {
            MensajeError = "La referencia / SKU es obligatoria.";
            return false;
        }
        if (ReferenciaSku.Trim().Length > 50)
        {
            MensajeError = "La referencia / SKU no puede superar los 50 caracteres.";
            return false;
        }
        if (CategoriaSeleccionada == null)
        {
            MensajeError = "Debes seleccionar una categoría.";
            return false;
        }
        if (ProveedorSeleccionado == null)
        {
            MensajeError = "Debes seleccionar un proveedor.";
            return false;
        }
        if (Precio == null || Precio <= 0)
        {
            MensajeError = "El precio debe ser mayor que 0 €.";
            return false;
        }
        if (Stock == null || Stock < 0)
        {
            MensajeError = "El stock no puede ser negativo.";
            return false;
        }
        if (VolumenMl == null || VolumenMl <= 0)
        {
            MensajeError = "El volumen (ml) debe ser mayor que 0.";
            return false;
        }
        if (string.IsNullOrWhiteSpace(Genero))
        {
            MensajeError = "Debes seleccionar un género.";
            return false;
        }
        if (EsEdicionLimitada && string.IsNullOrWhiteSpace(NotasEdicionLimitada))
        {
            MensajeError = "Si es edición limitada, indica los detalles.";
            return false;
        }
        if (TieneDescuento && (PorcentajeDescuento == null || PorcentajeDescuento <= 0 || PorcentajeDescuento > 90))
        {
            MensajeError = "El descuento debe estar entre 1% y 90%.";
            return false;
        }

        MensajeError = null;
        return true;
    }

    private async Task MostrarMensaje(string titulo, string mensaje)
    {
        var box = MessageBoxManager.GetMessageBoxStandard(titulo, mensaje, ButtonEnum.Ok);
        await box.ShowAsync();
    }
}
