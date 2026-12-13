using System;
using System.Collections.Generic;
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

public partial class CatalogosViewModel : ViewModelBase
{
    private readonly N8NService? _n8nService;

    private List<Categoria> _todasCategorias = new();
    private List<Proveedor> _todosProveedores = new();

    [ObservableProperty] private AvaloniaList<Categoria> _categoriasFiltradas = new();
    [ObservableProperty] private AvaloniaList<Proveedor> _proveedoresFiltrados = new();

    [ObservableProperty] private string _filtroCategoria = string.Empty;
    [ObservableProperty] private string _filtroProveedor = string.Empty;

    [ObservableProperty] private string _nuevaCategoriaNombre = string.Empty;
    [ObservableProperty] private string _nuevaCategoriaFamilia = string.Empty;
    [ObservableProperty] private string _nuevaCategoriaDescripcion = string.Empty;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneErrorCategoria))]
    private string? _errorCategoria;

    [ObservableProperty] private string _nuevoProveedorNombre = string.Empty;
    [ObservableProperty] private string _nuevoProveedorPais = string.Empty;
    [ObservableProperty] private string _nuevoProveedorTelefono = string.Empty;
    [ObservableProperty] private string _nuevoProveedorEmail = string.Empty;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneErrorProveedor))]
    private string? _errorProveedor;

    [ObservableProperty] private bool _estaCargando;
    [ObservableProperty] private string? _errorConexion;

    public bool TieneErrorCategoria => !string.IsNullOrEmpty(ErrorCategoria);
    public bool TieneErrorProveedor => !string.IsNullOrEmpty(ErrorProveedor);

    public CatalogosViewModel()
    {
        Titulo = "Catálogos";
        Icono = MaterialIconKind.TagMultiple;
    }

    public CatalogosViewModel(N8NService n8nService)
    {
        _n8nService = n8nService;

        Titulo = "Catálogos";
        Icono = MaterialIconKind.TagMultiple;
    }

    partial void OnFiltroCategoriaChanged(string value) => AplicarFiltroCategorias();
    partial void OnFiltroProveedorChanged(string value) => AplicarFiltroProveedores();

    [RelayCommand]
    public async Task RecargarTodo()
    {
        if (EstaCargando || _n8nService == null)
        {
            return;
        }

        EstaCargando = true;
        ErrorConexion = null;

        try
        {
            await RecargarTodoInternoAsync();
        }
        catch (Exception ex)
        {
            ErrorConexion = "No se pudieron cargar los catálogos: " + ex.Message;
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private async Task RecargarTodoInternoAsync()
    {
        if (_n8nService == null)
        {
            return;
        }

        var cats = await _n8nService.SelectCategorias();
        var provs = await _n8nService.SelectProveedores();

        _todasCategorias = new List<Categoria>(cats);
        _todosProveedores = new List<Proveedor>(provs);

        AplicarFiltroCategorias();
        AplicarFiltroProveedores();
    }

    [RelayCommand]
    public async Task GuardarCategoria()
    {
        if (EstaCargando || _n8nService == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(NuevaCategoriaNombre))
        {
            ErrorCategoria = "El nombre de la categoría es obligatorio.";
            return;
        }

        if (NuevaCategoriaNombre.Trim().Length > 100)
        {
            ErrorCategoria = "El nombre no puede superar los 100 caracteres.";
            return;
        }

        ErrorCategoria = null;
        EstaCargando = true;

        try
        {
            var nueva = new Categoria
            {
                Nombre = NuevaCategoriaNombre.Trim(),
                FamiliaOlfativa = string.IsNullOrWhiteSpace(NuevaCategoriaFamilia) ? null : NuevaCategoriaFamilia.Trim(),
                Descripcion = string.IsNullOrWhiteSpace(NuevaCategoriaDescripcion) ? null : NuevaCategoriaDescripcion.Trim()
            };

            var creada = await _n8nService.CrearCategoria(nueva);
            NuevaCategoriaNombre = string.Empty;
            NuevaCategoriaFamilia = string.Empty;
            NuevaCategoriaDescripcion = string.Empty;

            await RecargarTodoInternoAsync();
            await MostrarMensaje("Categoría añadida", $"'{creada.Nombre}' guardada correctamente.");
        }
        catch (Exception ex)
        {
            ErrorCategoria = ex.Message;
            await MostrarMensaje("Error al guardar categoría", ex.Message);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    [RelayCommand]
    public async Task GuardarProveedor()
    {
        if (EstaCargando || _n8nService == null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(NuevoProveedorNombre))
        {
            ErrorProveedor = "El nombre del proveedor es obligatorio.";
            return;
        }

        if (NuevoProveedorNombre.Trim().Length > 150)
        {
            ErrorProveedor = "El nombre no puede superar los 150 caracteres.";
            return;
        }

        if (!string.IsNullOrWhiteSpace(NuevoProveedorEmail) && !NuevoProveedorEmail.Contains('@'))
        {
            ErrorProveedor = "El correo electrónico del proveedor no parece válido.";
            return;
        }

        ErrorProveedor = null;
        EstaCargando = true;

        try
        {
            var nuevo = new Proveedor
            {
                Nombre = NuevoProveedorNombre.Trim(),
                Pais = string.IsNullOrWhiteSpace(NuevoProveedorPais) ? null : NuevoProveedorPais.Trim(),
                Telefono = string.IsNullOrWhiteSpace(NuevoProveedorTelefono) ? null : NuevoProveedorTelefono.Trim(),
                Email = string.IsNullOrWhiteSpace(NuevoProveedorEmail) ? null : NuevoProveedorEmail.Trim()
            };

            var creado = await _n8nService.CrearProveedor(nuevo);
            NuevoProveedorNombre = string.Empty;
            NuevoProveedorPais = string.Empty;
            NuevoProveedorTelefono = string.Empty;
            NuevoProveedorEmail = string.Empty;

            await RecargarTodoInternoAsync();
            await MostrarMensaje("Proveedor añadido", $"'{creado.Nombre}' guardado correctamente.");
        }
        catch (Exception ex)
        {
            ErrorProveedor = ex.Message;
            await MostrarMensaje("Error al guardar proveedor", ex.Message);
        }
        finally
        {
            EstaCargando = false;
        }
    }

    private void AplicarFiltroCategorias()
    {
        CategoriasFiltradas.Clear();
        string term = FiltroCategoria.Trim();

        foreach (var c in _todasCategorias)
        {
            if (string.IsNullOrEmpty(term)
                || c.Nombre.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (c.FamiliaOlfativa != null && c.FamiliaOlfativa.Contains(term, StringComparison.OrdinalIgnoreCase)))
            {
                CategoriasFiltradas.Add(c);
            }
        }
    }

    private void AplicarFiltroProveedores()
    {
        ProveedoresFiltrados.Clear();
        string term = FiltroProveedor.Trim();

        foreach (var p in _todosProveedores)
        {
            if (string.IsNullOrEmpty(term)
                || p.Nombre.Contains(term, StringComparison.OrdinalIgnoreCase)
                || (p.Pais != null && p.Pais.Contains(term, StringComparison.OrdinalIgnoreCase)))
            {
                ProveedoresFiltrados.Add(p);
            }
        }
    }

    private async Task MostrarMensaje(string titulo, string mensaje)
    {
        var box = MessageBoxManager.GetMessageBoxStandard(titulo, mensaje, ButtonEnum.Ok);
        await box.ShowAsync();
    }
}
