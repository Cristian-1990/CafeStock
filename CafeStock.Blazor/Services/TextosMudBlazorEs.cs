using Microsoft.Extensions.Localization;
using MudBlazor;

namespace CafeStock.Blazor.Services;

/// <summary>Textos propios de MudBlazor (vienen en inglés) de los componentes que usa la app.</summary>
public class TextosMudBlazorEs : MudLocalizer
{
    private static readonly Dictionary<string, string> Textos = new()
    {
        ["Converter_InvalidNumber"] = "No es un número válido",
        ["Converter_InvalidDateTime"] = "No es una fecha válida",
        ["MudAlert_Close"] = "Cerrar",
        ["MudDialog_Close"] = "Cerrar",
        ["MudSnackbar_Close"] = "Cerrar",
        ["MudInput_Clear"] = "Borrar",
        ["MudInput_Increment"] = "Sumar",
        ["MudInput_Decrement"] = "Restar",
        ["MudBaseDatePicker_Open"] = "Abrir calendario",
        ["MudBaseDatePicker_NextMonth"] = "Mes siguiente {0}",
        ["MudBaseDatePicker_PrevMonth"] = "Mes anterior {0}",
        ["MudBaseDatePicker_NextYear"] = "Año siguiente {0}",
        ["MudBaseDatePicker_PrevYear"] = "Año anterior {0}",
        ["MudTablePager_FirstPage"] = "Primera página",
        ["MudTablePager_LastPage"] = "Última página",
        ["MudTablePager_NextPage"] = "Página siguiente",
        ["MudTablePager_PreviousPage"] = "Página anterior",
        ["MudTabs_ScrollLeft"] = "Ver pestañas anteriores",
        ["MudTabs_ScrollRight"] = "Ver pestañas siguientes"
    };

    // Lo que no está aquí se marca como no encontrado y MudBlazor usa su texto de serie.
    public override LocalizedString this[string key] =>
        Textos.TryGetValue(key, out var texto) ? new(key, texto) : new(key, key, resourceNotFound: true);
}
