using CommunityToolkit.Mvvm.ComponentModel;
using Material.Icons;

namespace PerfumeriaPaco.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    public string Titulo { get; set; } = string.Empty;
    public MaterialIconKind Icon { get; set; }
    public MaterialIconKind Icono { get => Icon; set => Icon = value; }
}
