using Material.Icons;
using PerfumeriaPaco.Services;

namespace PerfumeriaPaco.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public NavigationService Navegacion { get; } = new();
    private readonly N8NService _n8nService = new();

    public MainViewModel()
    {
        Titulo = "Perfumería Paco";
        Icono = MaterialIconKind.SprayBottle;

        Navegacion.ListaVistas.Add(new HomeViewModel(Navegacion, _n8nService));
        Navegacion.ListaVistas.Add(new AltasViewModel(Navegacion, _n8nService));
        Navegacion.ListaVistas.Add(new ConsultasViewModel(_n8nService));
        Navegacion.ListaVistas.Add(new CatalogosViewModel(_n8nService));

        Navegacion.Navegar("Inicio");
    }
}
