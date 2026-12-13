using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;

namespace PerfumeriaPaco.Services;

public class FilePickerService
{
    public async Task<IReadOnlyList<IStorageFile>> SeleccionarImagenes()
    {
        var ventana = App.Current?.ApplicationLifetime as Avalonia.Controls
                                                          .ApplicationLifetimes
                                                          .IClassicDesktopStyleApplicationLifetime;
        var window = ventana?.MainWindow;

        if (window == null)
        {
            return new List<IStorageFile>();
        }

        var archivos = await window.StorageProvider.OpenFilePickerAsync(
            new FilePickerOpenOptions
            {
                Title = "Seleccionar Imágenes",
                AllowMultiple = true,
                FileTypeFilter =
                [
                    new FilePickerFileType("Imágenes")
                    {
                        Patterns = ["*.jpg", "*.jpeg", "*.png", "*.webp"]
                    }
                ]
            });

        return archivos;
    }
}
