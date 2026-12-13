using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Material.Icons;
using MsBox.Avalonia;
using MsBox.Avalonia.Enums;
using PerfumeriaPaco.Models;
using PerfumeriaPaco.Services;

namespace PerfumeriaPaco.ViewModels;

public partial class ConsultasViewModel : ViewModelBase
{
    private readonly N8NService? _n8nService;
    private readonly FilePickerService _filePickerService = new();

    private List<Perfume> _todosLosPerfumes = new();
    private CancellationTokenSource? _galeriaCts;
    private bool _omitirRecargaGaleria;

    [ObservableProperty] private AvaloniaList<Perfume> _perfumesFiltrados = new();
    [ObservableProperty] private AvaloniaList<Categoria> _categoriasFiltro = new();
    [ObservableProperty] private AvaloniaList<Proveedor> _proveedoresFiltro = new();
    [ObservableProperty] private AvaloniaList<Categoria> _categorias = new();
    [ObservableProperty] private AvaloniaList<Proveedor> _proveedores = new();
    [ObservableProperty] private AvaloniaList<ImagenPerfume> _galeriaImagenes = new();
    [ObservableProperty] private AvaloniaList<string> _generos = new() { "Hombre", "Mujer", "Unisex" };

    // Filtros
    [ObservableProperty] private string _textoBusqueda = string.Empty;
    [ObservableProperty] private Categoria? _categoriaFiltroSeleccionada;
    [ObservableProperty] private Proveedor? _proveedorFiltroSeleccionado;
    [ObservableProperty] private bool _soloStockBajo;
    [ObservableProperty] private bool _soloEdicionLimitada;

    // Selección y modo
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayPerfumeSeleccionado))]
    [NotifyPropertyChangedFor(nameof(MostrarDetalle))]
    private Perfume? _perfumeSeleccionado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MostrarDetalle))]
    private bool _modoEdicion;

    [ObservableProperty] private bool _estaCargando;
    [ObservableProperty] private bool _cargandoGaleria;
    [ObservableProperty] private string? _mensajeError;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HayImagenAmpliada))]
    private ImagenPerfume? _imagenAmpliada;

    // Campos del formulario de edición
    [ObservableProperty] private string _editNombre = string.Empty;
    [ObservableProperty] private string _editReferenciaSku = string.Empty;
    [ObservableProperty] private Categoria? _editCategoriaSeleccionada;
    [ObservableProperty] private Proveedor? _editProveedorSeleccionado;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditPrecioFinalCalculado))]
    private decimal? _editPrecio = 0m;

    [ObservableProperty] private int? _editStock = 0;
    [ObservableProperty] private int? _editVolumenMl = 100;
    [ObservableProperty] private string _editGenero = "Unisex";
    [ObservableProperty] private DateTimeOffset? _editFechaLanzamiento = DateTimeOffset.Now;
    [ObservableProperty] private bool _editEsEdicionLimitada;
    [ObservableProperty] private string _editNotasEdicionLimitada = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditPrecioFinalCalculado))]
    private bool _editTieneDescuento;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EditPrecioFinalCalculado))]
    private decimal? _editPorcentajeDescuento = 10m;

    [ObservableProperty] private string _editDescripcion = string.Empty;
    [ObservableProperty] private bool _editActivo = true;
    [ObservableProperty] private string? _mensajeErrorEdicion;

    public bool HayPerfumeSeleccionado => PerfumeSeleccionado != null;
    public bool MostrarDetalle => PerfumeSeleccionado != null && !ModoEdicion;
    public bool HayImagenAmpliada => ImagenAmpliada != null;

    public decimal EditPrecioFinalCalculado
    {
        get
        {
            decimal basePrice = EditPrecio ?? 0m;
            if (!EditTieneDescuento || EditPorcentajeDescuento == null || EditPorcentajeDescuento <= 0)
            {
                return Math.Round(basePrice, 2);
            }

            return Math.Round(basePrice * (1m - EditPorcentajeDescuento.Value / 100m), 2);
        }
    }

    public ConsultasViewModel()
    {
        Titulo = "Consultas";
        Icono = MaterialIconKind.Magnify;
    }

    public ConsultasViewModel(N8NService n8nService)
    {
        _n8nService = n8nService;

        Titulo = "Consultas";
        Icono = MaterialIconKind.Magnify;
    }

    partial void OnTextoBusquedaChanged(string value) => AplicarFiltros();
    partial void OnCategoriaFiltroSeleccionadaChanged(Categoria? value) => AplicarFiltros();
    partial void OnProveedorFiltroSeleccionadoChanged(Proveedor? value) => AplicarFiltros();
    partial void OnSoloStockBajoChanged(bool value) => AplicarFiltros();
    partial void OnSoloEdicionLimitadaChanged(bool value) => AplicarFiltros();

    partial void OnPerfumeSeleccionadoChanged(Perfume? value)
    {
        if (_omitirRecargaGaleria)
        {
            return;
        }

        ModoEdicion = false;
        ImagenAmpliada = null;
        CancelarCargaGaleria();

        if (value == null)
        {
            GaleriaImagenes.Clear();
            return;
        }

        _ = CargarGaleria(value.Id);
    }

    [RelayCommand]
    public async Task CargarDatosIniciales()
    {
        if (EstaCargando || _n8nService == null)
        {
            return;
        }

        EstaCargando = true;
        MensajeError = null;

        try
        {
            await CargarCatalogosFiltrosAsync();
            await ConsultarPerfumesDesdeServidor();
        }
        catch (Exception ex)
        {
            MensajeError = "Error al cargar datos iniciales: " + ex.Message;
            await MostrarMensaje("Error de conexión", MensajeError);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    [RelayCommand]
    public async Task ActualizarListado()
    {
        if (EstaCargando || _n8nService == null)
        {
            return;
        }

        EstaCargando = true;
        MensajeError = null;

        try
        {
            await CargarCatalogosFiltrosAsync();
            await ConsultarPerfumesDesdeServidor();
        }
        catch (Exception ex)
        {
            MensajeError = "Error al consultar perfumes: " + ex.Message;
            await MostrarMensaje("Error", MensajeError);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private async Task CargarCatalogosFiltrosAsync()
    {
        if (_n8nService == null)
        {
            return;
        }

        int? categoriaIdActual = CategoriaFiltroSeleccionada?.Id;
        int? proveedorIdActual = ProveedorFiltroSeleccionado?.Id;

        Categorias = await _n8nService.SelectCategorias();
        Proveedores = await _n8nService.SelectProveedores();

        CategoriasFiltro.Clear();
        CategoriasFiltro.Add(new Categoria { Id = 0, Nombre = "Todas las categorías" });
        foreach (var c in Categorias)
        {
            CategoriasFiltro.Add(c);
        }

        Categoria? nuevaCatSel = CategoriasFiltro[0];
        if (categoriaIdActual.HasValue)
        {
            foreach (var c in CategoriasFiltro)
            {
                if (c.Id == categoriaIdActual.Value)
                {
                    nuevaCatSel = c;
                    break;
                }
            }
        }
        CategoriaFiltroSeleccionada = nuevaCatSel;

        ProveedoresFiltro.Clear();
        ProveedoresFiltro.Add(new Proveedor { Id = 0, Nombre = "Todos los proveedores" });
        foreach (var p in Proveedores)
        {
            ProveedoresFiltro.Add(p);
        }

        Proveedor? nuevoProvSel = ProveedoresFiltro[0];
        if (proveedorIdActual.HasValue)
        {
            foreach (var p in ProveedoresFiltro)
            {
                if (p.Id == proveedorIdActual.Value)
                {
                    nuevoProvSel = p;
                    break;
                }
            }
        }
        ProveedorFiltroSeleccionado = nuevoProvSel;
    }

    private async Task ConsultarPerfumesDesdeServidor()
    {
        if (_n8nService == null)
        {
            return;
        }

        var lista = await _n8nService.SelectPerfumes();
        var placeholder = _n8nService.ObtenerImagenPlaceholder();

        _todosLosPerfumes.Clear();
        foreach (var p in lista)
        {
            if (string.IsNullOrWhiteSpace(p.CategoriaNombre))
            {
                foreach (var c in Categorias)
                {
                    if (c.Id == p.CategoriaId)
                    {
                        p.CategoriaNombre = c.Nombre;
                        break;
                    }
                }
            }

            if (string.IsNullOrWhiteSpace(p.ProveedorNombre))
            {
                foreach (var pr in Proveedores)
                {
                    if (pr.Id == p.ProveedorId)
                    {
                        p.ProveedorNombre = pr.Nombre;
                        break;
                    }
                }
            }

            p.MiniaturaPrincipal = placeholder;
            _todosLosPerfumes.Add(p);
        }

        AplicarFiltros();
        await CargarMiniaturasAsync();
    }

    private async Task CargarMiniaturasAsync()
    {
        if (_n8nService == null)
        {
            return;
        }

        var copiaPerfumes = new List<Perfume>(_todosLosPerfumes);
        foreach (var p in copiaPerfumes)
        {
            try
            {
                var urls = await _n8nService.ObtenerImagenes(p.Id);
                if (urls.Count > 0)
                {
                    var bmp = await _n8nService.DescargarImagen(urls[0]);
                    if (bmp != null)
                    {
                        p.MiniaturaPrincipal = bmp;
                    }
                }
            }
            catch
            {
                // Si falla una miniatura concreta, se mantiene el placeholder y sigue el resto
            }
        }
    }

    private void AplicarFiltros()
    {
        PerfumesFiltrados.Clear();
        string texto = TextoBusqueda.Trim();

        foreach (var p in _todosLosPerfumes)
        {
            if (!string.IsNullOrEmpty(texto))
            {
                bool coincide = p.Nombre.Contains(texto, StringComparison.OrdinalIgnoreCase)
                                || p.ReferenciaSku.Contains(texto, StringComparison.OrdinalIgnoreCase)
                                || p.CategoriaNombre.Contains(texto, StringComparison.OrdinalIgnoreCase)
                                || p.ProveedorNombre.Contains(texto, StringComparison.OrdinalIgnoreCase);

                if (!coincide)
                {
                    continue;
                }
            }

            if (CategoriaFiltroSeleccionada != null && CategoriaFiltroSeleccionada.Id > 0)
            {
                if (p.CategoriaId != CategoriaFiltroSeleccionada.Id)
                {
                    continue;
                }
            }

            if (ProveedorFiltroSeleccionado != null && ProveedorFiltroSeleccionado.Id > 0)
            {
                if (p.ProveedorId != ProveedorFiltroSeleccionado.Id)
                {
                    continue;
                }
            }

            if (SoloStockBajo && !p.StockBajo)
            {
                continue;
            }

            if (SoloEdicionLimitada && !p.EsEdicionLimitada)
            {
                continue;
            }

            PerfumesFiltrados.Add(p);
        }
    }

    [RelayCommand]
    public void LimpiarFiltros()
    {
        TextoBusqueda = string.Empty;
        if (CategoriasFiltro.Count > 0)
        {
            CategoriaFiltroSeleccionada = CategoriasFiltro[0];
        }

        if (ProveedoresFiltro.Count > 0)
        {
            ProveedorFiltroSeleccionado = ProveedoresFiltro[0];
        }

        SoloStockBajo = false;
        SoloEdicionLimitada = false;
    }

    private void CancelarCargaGaleria()
    {
        if (_galeriaCts != null)
        {
            _galeriaCts.Cancel();
            _galeriaCts.Dispose();
            _galeriaCts = null;
        }
    }

    private async Task CargarGaleria(int perfumeId)
    {
        if (_n8nService == null)
        {
            return;
        }

        CancelarCargaGaleria();
        _galeriaCts = new CancellationTokenSource();
        var token = _galeriaCts.Token;

        CargandoGaleria = true;
        GaleriaImagenes.Clear();

        try
        {
            var imagenesUrls = await _n8nService.ObtenerImagenes(perfumeId);

            if (token.IsCancellationRequested || PerfumeSeleccionado == null || PerfumeSeleccionado.Id != perfumeId)
            {
                return;
            }

            var placeholder = _n8nService.ObtenerImagenPlaceholder();

            if (imagenesUrls.Count == 0)
            {
                GaleriaImagenes.Add(new ImagenPerfume
                {
                    NombreArchivo = "Sin imágenes registradas",
                    EsPlaceholder = true,
                    Miniatura = placeholder
                });
                PerfumeSeleccionado.MiniaturaPrincipal = placeholder;
                return;
            }

            bool primeraActualizada = false;

            foreach (var urlImagen in imagenesUrls)
            {
                if (token.IsCancellationRequested || PerfumeSeleccionado == null || PerfumeSeleccionado.Id != perfumeId)
                {
                    return;
                }

                Avalonia.Media.Imaging.Bitmap? bitmap = null;
                try
                {
                    bitmap = await _n8nService.DescargarImagen(urlImagen);
                }
                catch
                {
                    bitmap = null;
                }

                if (token.IsCancellationRequested || PerfumeSeleccionado == null || PerfumeSeleccionado.Id != perfumeId)
                {
                    bitmap?.Dispose();
                    return;
                }

                var imagenFinal = bitmap ?? placeholder;

                int idx = urlImagen.IndexOf("nombre=", StringComparison.Ordinal);
                string nombre = idx >= 0
                    ? Uri.UnescapeDataString(urlImagen.Substring(idx + 7))
                    : "imagen.jpg";

                GaleriaImagenes.Add(new ImagenPerfume
                {
                    PerfumeId = perfumeId,
                    NombreArchivo = nombre,
                    RutaDropbox = "/perfumeria/" + perfumeId + "/" + nombre,
                    Miniatura = imagenFinal
                });

                if (!primeraActualizada)
                {
                    PerfumeSeleccionado.MiniaturaPrincipal = imagenFinal;
                    primeraActualizada = true;
                }
            }
        }
        catch
        {
            if (!token.IsCancellationRequested && PerfumeSeleccionado != null && PerfumeSeleccionado.Id == perfumeId)
            {
                GaleriaImagenes.Add(new ImagenPerfume
                {
                    NombreArchivo = "Sin imágenes registradas",
                    EsPlaceholder = true,
                    Miniatura = _n8nService.ObtenerImagenPlaceholder()
                });
            }
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                CargandoGaleria = false;
            }
        }
    }

    [RelayCommand]
    public async Task AnadirImagenes()
    {
        var perfume = PerfumeSeleccionado;
        if (perfume == null || CargandoGaleria || _n8nService == null)
        {
            return;
        }

        CargandoGaleria = true;
        bool recargar = false;

        try
        {
            var archivos = await _filePickerService.SeleccionarImagenes();
            if (archivos.Count == 0)
            {
                return;
            }

            foreach (var archivo in archivos)
            {
                await _n8nService.EnviarImagenes(archivo, perfume.Id);
            }

            recargar = true;
            await MostrarMensaje("Imágenes subidas", "Se han añadido " + archivos.Count + " imagen(es) correctamente.");
        }
        catch (Exception ex)
        {
            await MostrarMensaje("Error al subir imágenes", ex.Message);
        }
        finally
        {
            CargandoGaleria = false;
        }

        if (recargar && PerfumeSeleccionado?.Id == perfume.Id)
        {
            await CargarGaleria(perfume.Id);
        }
    }

    [RelayCommand]
    public async Task EliminarImagen(ImagenPerfume? imagen)
    {
        var perfume = PerfumeSeleccionado;
        if (imagen == null || imagen.EsPlaceholder || perfume == null || CargandoGaleria || _n8nService == null)
        {
            return;
        }

        CargandoGaleria = true;
        bool recargar = false;

        try
        {
            bool confirmar = await ConfirmarAccion("Eliminar imagen",
                "¿Seguro que deseas eliminar '" + imagen.NombreArchivo + "'? Las demás imágenes se mantendrán.");
            if (!confirmar)
            {
                return;
            }

            await _n8nService.EliminarImagen(imagen.NombreArchivo, perfume.Id);
            if (ImagenAmpliada == imagen)
            {
                ImagenAmpliada = null;
            }

            recargar = true;
            await MostrarMensaje("Imagen eliminada", "La imagen se ha eliminado correctamente.");
        }
        catch (Exception ex)
        {
            await MostrarMensaje("Error al eliminar imagen", ex.Message);
        }
        finally
        {
            CargandoGaleria = false;
        }

        if (recargar && PerfumeSeleccionado?.Id == perfume.Id)
        {
            await CargarGaleria(perfume.Id);
        }
    }

    [RelayCommand]
    public void AbrirImagenAmpliada(ImagenPerfume? imagen)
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
    public void ImagenAnterior()
    {
        if (ImagenAmpliada == null || GaleriaImagenes.Count <= 1)
        {
            return;
        }

        int i = GaleriaImagenes.IndexOf(ImagenAmpliada);
        if (i >= 0)
        {
            int j = i - 1;
            if (j < 0)
            {
                j = GaleriaImagenes.Count - 1;
            }
            ImagenAmpliada = GaleriaImagenes[j];
        }
    }

    [RelayCommand]
    public void ImagenSiguiente()
    {
        if (ImagenAmpliada == null || GaleriaImagenes.Count <= 1)
        {
            return;
        }

        int i = GaleriaImagenes.IndexOf(ImagenAmpliada);
        if (i >= 0)
        {
            int j = i + 1;
            if (j >= GaleriaImagenes.Count)
            {
                j = 0;
            }
            ImagenAmpliada = GaleriaImagenes[j];
        }
    }

    [RelayCommand]
    public async Task IniciarEdicion()
    {
        var perfume = PerfumeSeleccionado;
        if (perfume == null || _n8nService == null)
        {
            return;
        }

        try
        {
            if (Categorias.Count == 0 || Proveedores.Count == 0)
            {
                Categorias = await _n8nService.SelectCategorias();
                Proveedores = await _n8nService.SelectProveedores();
            }

            MensajeErrorEdicion = null;
            EditNombre = perfume.Nombre;
            EditReferenciaSku = perfume.ReferenciaSku;
            EditPrecio = perfume.Precio;
            EditStock = perfume.Stock;
            EditVolumenMl = perfume.VolumenMl;
            EditGenero = ResolverGeneroEdicion(perfume.Genero);

            EditFechaLanzamiento = perfume.FechaLanzamiento ?? DateTimeOffset.Now;

            EditEsEdicionLimitada = perfume.EsEdicionLimitada;
            EditNotasEdicionLimitada = perfume.NotasEdicionLimitada ?? string.Empty;
            EditTieneDescuento = perfume.TieneDescuento;

            EditPorcentajeDescuento = perfume.PorcentajeDescuento > 0
                ? perfume.PorcentajeDescuento
                : 10m;

            EditDescripcion = perfume.Descripcion ?? string.Empty;
            EditActivo = perfume.Activo;

            EditCategoriaSeleccionada = null;
            foreach (var c in Categorias)
            {
                if (c.Id == perfume.CategoriaId)
                {
                    EditCategoriaSeleccionada = c;
                    break;
                }
            }

            EditProveedorSeleccionado = null;
            foreach (var pr in Proveedores)
            {
                if (pr.Id == perfume.ProveedorId)
                {
                    EditProveedorSeleccionado = pr;
                    break;
                }
            }

            ModoEdicion = true;
        }
        catch (Exception ex)
        {
            await MostrarMensaje("Error al preparar edición", ex.Message);
        }
    }

    [RelayCommand]
    public void CancelarEdicion()
    {
        ModoEdicion = false;
        MensajeErrorEdicion = null;
    }

    private string ResolverGeneroEdicion(string? generoOriginal)
    {
        if (string.IsNullOrWhiteSpace(generoOriginal))
        {
            return "Unisex";
        }

        string valor = generoOriginal.Trim();
        if (valor.Equals("Masculino", StringComparison.OrdinalIgnoreCase))
        {
            valor = "Hombre";
        }
        else if (valor.Equals("Femenino", StringComparison.OrdinalIgnoreCase))
        {
            valor = "Mujer";
        }

        foreach (var opcion in Generos)
        {
            if (opcion.Equals(valor, StringComparison.OrdinalIgnoreCase))
            {
                return opcion;
            }
        }

        Generos.Add(valor);
        return valor;
    }

    [RelayCommand]
    public async Task GuardarEdicion()
    {
        var perfumeActual = PerfumeSeleccionado;
        if (perfumeActual == null || EstaCargando || _n8nService == null)
        {
            return;
        }

        if (!ValidarEdicion())
        {
            await MostrarMensaje("Datos inválidos", MensajeErrorEdicion ?? "Revisa los campos.");
            return;
        }

        EstaCargando = true;
        try
        {
            string? notasEdit = EditEsEdicionLimitada ? EditNotasEdicionLimitada.Trim() : null;
            decimal descuentoEdit = (EditTieneDescuento && EditPorcentajeDescuento != null)
                ? EditPorcentajeDescuento.Value
                : 0m;
            string? descEdit = string.IsNullOrWhiteSpace(EditDescripcion) ? null : EditDescripcion.Trim();

            var modificado = new Perfume
            {
                Id = perfumeActual.Id,
                Nombre = EditNombre.Trim(),
                ReferenciaSku = EditReferenciaSku.Trim().ToUpper(),
                CategoriaId = EditCategoriaSeleccionada!.Id,
                CategoriaNombre = EditCategoriaSeleccionada.Nombre,
                ProveedorId = EditProveedorSeleccionado!.Id,
                ProveedorNombre = EditProveedorSeleccionado.Nombre,
                Precio = Math.Round(EditPrecio ?? 0m, 2),
                Stock = EditStock ?? 0,
                VolumenMl = EditVolumenMl ?? 100,
                Genero = EditGenero.Trim(),
                FechaLanzamiento = EditFechaLanzamiento,
                EsEdicionLimitada = EditEsEdicionLimitada,
                NotasEdicionLimitada = notasEdit,
                TieneDescuento = EditTieneDescuento,
                PorcentajeDescuento = descuentoEdit,
                Descripcion = descEdit,
                Activo = EditActivo,
                Imagenes = perfumeActual.Imagenes,
                MiniaturaPrincipal = perfumeActual.MiniaturaPrincipal
            };

            var resultado = await _n8nService.ActualizarPerfume(modificado);
            if (string.IsNullOrWhiteSpace(resultado.CategoriaNombre))
            {
                resultado.CategoriaNombre = modificado.CategoriaNombre;
            }

            if (string.IsNullOrWhiteSpace(resultado.ProveedorNombre))
            {
                resultado.ProveedorNombre = modificado.ProveedorNombre;
            }

            resultado.MiniaturaPrincipal = perfumeActual.MiniaturaPrincipal;

            int i = _todosLosPerfumes.IndexOf(perfumeActual);
            if (i >= 0)
            {
                _todosLosPerfumes[i] = resultado;
            }

            _omitirRecargaGaleria = true;
            try
            {
                AplicarFiltros();
                if (PerfumesFiltrados.Contains(resultado))
                {
                    PerfumeSeleccionado = resultado;
                }
                else
                {
                    PerfumeSeleccionado = null;
                    GaleriaImagenes.Clear();
                }
            }
            finally
            {
                _omitirRecargaGaleria = false;
            }

            ModoEdicion = false;
            await MostrarMensaje("Cambios guardados", "Se ha actualizado '" + resultado.Nombre + "'.");
        }
        catch (Exception ex)
        {
            await MostrarMensaje("Error al actualizar", ex.Message);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    [RelayCommand]
    public async Task EliminarPerfume()
    {
        var objetivo = PerfumeSeleccionado;
        if (objetivo == null || EstaCargando || _n8nService == null)
        {
            return;
        }

        EstaCargando = true;
        try
        {
            bool confirmado = await ConfirmarAccion("Confirmar eliminación",
                "¿Seguro que quieres eliminar el perfume '" + objetivo.Nombre + "' (" + objetivo.ReferenciaSku + ")?");

            if (!confirmado)
            {
                return;
            }

            await _n8nService.EliminarPerfume(objetivo.Id);
            _todosLosPerfumes.Remove(objetivo);
            PerfumesFiltrados.Remove(objetivo);
            PerfumeSeleccionado = null;
            ModoEdicion = false;
            await MostrarMensaje("Perfume eliminado", "'" + objetivo.Nombre + "' ha sido eliminado.");
        }
        catch (Exception ex)
        {
            await MostrarMensaje("No se pudo eliminar", ex.Message);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private bool ValidarEdicion()
    {
        if (string.IsNullOrWhiteSpace(EditNombre))
        {
            MensajeErrorEdicion = "El nombre del perfume es obligatorio.";
            return false;
        }

        if (EditNombre.Trim().Length > 150)
        {
            MensajeErrorEdicion = "El nombre no puede superar los 150 caracteres.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(EditReferenciaSku))
        {
            MensajeErrorEdicion = "La referencia / SKU es obligatoria.";
            return false;
        }

        if (EditReferenciaSku.Trim().Length > 50)
        {
            MensajeErrorEdicion = "La referencia / SKU no puede superar los 50 caracteres.";
            return false;
        }

        if (EditCategoriaSeleccionada == null)
        {
            MensajeErrorEdicion = "Debes seleccionar una categoría.";
            return false;
        }

        if (EditProveedorSeleccionado == null)
        {
            MensajeErrorEdicion = "Debes seleccionar un proveedor.";
            return false;
        }

        if (EditPrecio == null || EditPrecio <= 0)
        {
            MensajeErrorEdicion = "El precio debe ser mayor que 0 €.";
            return false;
        }

        if (EditStock == null || EditStock < 0)
        {
            MensajeErrorEdicion = "El stock no puede ser negativo.";
            return false;
        }

        if (EditVolumenMl == null || EditVolumenMl <= 0)
        {
            MensajeErrorEdicion = "El volumen (ml) debe ser mayor que 0.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(EditGenero))
        {
            MensajeErrorEdicion = "Debes seleccionar un género.";
            return false;
        }

        if (EditEsEdicionLimitada && string.IsNullOrWhiteSpace(EditNotasEdicionLimitada))
        {
            MensajeErrorEdicion = "Si es edición limitada, indica los detalles.";
            return false;
        }

        if (EditTieneDescuento && (EditPorcentajeDescuento == null || EditPorcentajeDescuento <= 0 ||
                                   EditPorcentajeDescuento > 90))
        {
            MensajeErrorEdicion = "El descuento debe estar entre 1% y 90%.";
            return false;
        }

        MensajeErrorEdicion = null;
        return true;
    }

    private async Task MostrarMensaje(string titulo, string mensaje)
    {
        var box = MessageBoxManager.GetMessageBoxStandard(titulo, mensaje, ButtonEnum.Ok);
        await box.ShowAsync();
    }

    private async Task<bool> ConfirmarAccion(string titulo, string mensaje)
    {
        var box = MessageBoxManager.GetMessageBoxStandard(titulo, mensaje, ButtonEnum.YesNo);
        var result = await box.ShowAsync();
        return result == ButtonResult.Yes;
    }
}
