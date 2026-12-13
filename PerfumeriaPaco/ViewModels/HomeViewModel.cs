using System;
using System.Threading.Tasks;
using Avalonia.Collections;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Material.Icons;
using PerfumeriaPaco.Models;
using PerfumeriaPaco.Services;

namespace PerfumeriaPaco.ViewModels;

public partial class HomeViewModel : ViewModelBase
{
    private readonly NavigationService? _navigationService;
    private readonly N8NService? _n8nService;

    [ObservableProperty] private int _totalPerfumes;
    [ObservableProperty] private int _totalCategorias;
    [ObservableProperty] private int _totalProveedores;
    [ObservableProperty] private int _stockBajoCount;
    [ObservableProperty] private bool _estaCargando;
    [ObservableProperty] private string _estadoConexion = "Sin actualizar";
    [ObservableProperty] private string? _mensajeError;
    [ObservableProperty] private AvaloniaList<Perfume> _ultimosPerfumes = new();

    public HomeViewModel()
    {
        Titulo = "Inicio";
        Icono = MaterialIconKind.Home;
    }

    public HomeViewModel(NavigationService navigationService, N8NService n8nService)
    {
        Titulo = "Inicio";
        Icono = MaterialIconKind.Home;
        _navigationService = navigationService;
        _n8nService = n8nService;
    }

    [RelayCommand]
    public void Navegar(string titulo)
    {
        _navigationService?.Navegar(titulo);
    }

    [RelayCommand]
    public async Task ActualizarResumen()
    {
        if (EstaCargando || _n8nService == null)
        {
            return;
        }

        EstaCargando = true;
        MensajeError = null;
        EstadoConexion = "Conectando con el servidor...";

        try
        {
            var perfumes = await _n8nService.SelectPerfumes();
            var categorias = await _n8nService.SelectCategorias();
            var proveedores = await _n8nService.SelectProveedores();

            TotalPerfumes = perfumes.Count;
            TotalCategorias = categorias.Count;
            TotalProveedores = proveedores.Count;

            int stockBajo = 0;
            foreach (var p in perfumes)
            {
                if (p.StockBajo)
                {
                    stockBajo++;
                }
            }
            StockBajoCount = stockBajo;

            UltimosPerfumes.Clear();
            int limite = perfumes.Count < 5 ? perfumes.Count : 5;
            for (int i = perfumes.Count - 1; i >= perfumes.Count - limite; i--)
            {
                UltimosPerfumes.Add(perfumes[i]);
            }

            EstadoConexion = "Conectado";
        }
        catch (Exception ex)
        {
            EstadoConexion = "Sin conexión";
            MensajeError = "No se pudieron cargar los datos: " + ex.Message;
        }
        finally
        {
            EstaCargando = false;
        }
    }
}
