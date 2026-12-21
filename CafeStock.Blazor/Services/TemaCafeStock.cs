using MudBlazor;

namespace CafeStock.Blazor.Services;

/// <summary>Un tema visual: su id (el de <c>data-tema</c> y localStorage), su nombre en el menú, los colores que
/// pinta MudBlazor y tres colores de muestra (fondo, banda y acento) para el selector.</summary>
public sealed record TemaVisual(string Id, string Nombre, MudTheme Mud, bool Oscuro, string[] Muestra);

/// <summary>
/// Temas de la app. Cada uno tiene su pareja en app.css (<c>:root[data-tema="..."]</c>), que redefine las
/// variables CSS; aquí viven solo los colores que MudBlazor pinta por su cuenta (botones, cabecera, menú,
/// tablas...). Para añadir un tema: su <see cref="TemaVisual"/> en <see cref="Todos"/> y su bloque en app.css.
/// </summary>
public static class TemaCafeStock
{
    public const string IdCafe = "cafe";
    public const string IdBlancoNegro = "blanconegro";
    public const string IdCafetal = "cafetal";
    public const string IdNoche = "noche";

    public static readonly MudTheme Tema = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#6D4C41",
            Secondary = "#8D6E63",
            AppbarBackground = "#6D4C41",
            Background = "#EFE6DA",
            Surface = "#FFFBF5",
            DrawerBackground = "#B8956A",
            DrawerText = "#3E2723",
            DrawerIcon = "#3E2723",
            TextPrimary = "#2C2C2A",
            Error = "#993C1D",
            Dark = "#3E2723"
        }
    };

    /// <summary>Segundo tema: negro, blanco y crema. Sans (Inter) en vez de la serif de los títulos.</summary>
    public static readonly MudTheme TemaBlancoNegro = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#111111",
            Secondary = "#4A4A4A",
            AppbarBackground = "#111111",
            AppbarText = "#FFFFFF",
            Background = "#FFFFFF",
            Surface = "#FFFFFF",
            DrawerBackground = "#F4F1EA",
            DrawerText = "#111111",
            DrawerIcon = "#111111",
            TextPrimary = "#111111",
            TextSecondary = "#4A4A4A",
            Error = "#A32D2D",
            Dark = "#111111",
            ActionDefault = "#111111",
            LinesDefault = "#DDD6C5",
            TableLines = "#DDD6C5"
        }
    };

    /// <summary>Cafetal: el origen del café. Verde hoja de la planta y rojo de la cereza madura.</summary>
    public static readonly MudTheme TemaCafetal = new()
    {
        PaletteLight = new PaletteLight
        {
            Primary = "#17452F",
            Secondary = "#47604F",
            AppbarBackground = "#17452F",
            AppbarText = "#F8FBF3",
            Background = "#E4EEDC",
            Surface = "#F8FBF3",
            DrawerBackground = "#F8FBF3",
            DrawerText = "#17452F",
            DrawerIcon = "#47604F",
            TextPrimary = "#1B2A20",
            TextSecondary = "#47604F",
            Error = "#A3261B",
            // Azul y ámbar más oscuros que los de MudBlazor: el texto de los avisos llega a 4,5:1 sobre su fondo.
            Info = "#1B5E95",
            Warning = "#8F5600",
            Dark = "#17452F",
            ActionDefault = "#47604F",
            LinesDefault = "#C5D6BA",
            TableLines = "#C5D6BA"
        }
    };

    /// <summary>
    /// Barra de noche (oscuro): petróleo, vino y ámbar. Va en PaletteDark porque MudBlazor solo calcula bien
    /// sus avisos, campos y sombras para fondo oscuro con IsDarkMode (ver TemaVisual.Oscuro y MainLayout).
    /// </summary>
    public static readonly MudTheme TemaNoche = new()
    {
        PaletteDark = new PaletteDark
        {
            Primary = "#F4B860",
            PrimaryContrastText = "#2A1A05",
            Secondary = "#B9CBCB",
            SecondaryContrastText = "#10252B",
            AppbarBackground = "#0B1B20",
            AppbarText = "#FFF4E0",
            Background = "#10252B",
            BackgroundGray = "#0B1B20",
            Surface = "#193740",
            DrawerBackground = "#193740",
            DrawerText = "#F3EADB",
            DrawerIcon = "#B9CBCB",
            TextPrimary = "#F3EADB",
            TextSecondary = "#B9CBCB",
            TextDisabled = "rgba(243,234,219,0.45)",
            ActionDefault = "#B9CBCB",
            ActionDisabled = "rgba(243,234,219,0.30)",
            ActionDisabledBackground = "rgba(243,234,219,0.12)",
            LinesDefault = "rgba(185,203,203,0.20)",
            LinesInputs = "#6F8C8E",
            TableLines = "rgba(185,203,203,0.16)",
            TableStriped = "rgba(185,203,203,0.05)",
            TableHover = "rgba(185,203,203,0.09)",
            Divider = "rgba(185,203,203,0.20)",
            // Colores claros sobre fondo oscuro: los botones rellenos de estos colores llevan texto oscuro.
            Error = "#FF9E8C",
            ErrorContrastText = "#2A1A05",
            Success = "#9BD68A",
            SuccessContrastText = "#10252B",
            Warning = "#F4B860",
            WarningContrastText = "#2A1A05",
            Info = "#8EC5E8",
            InfoContrastText = "#10252B",
            Dark = "#0B1B20"
        }
    };

    /// <summary>Los temas del selector, en el orden en que se muestran. El primero es el de por defecto.</summary>
    public static readonly IReadOnlyList<TemaVisual> Todos =
    [
        new(IdCafe, "Café", Tema, false, ["#F5EFE6", "#3E2723", "#A8481F"]),
        new(IdBlancoNegro, "Blanco y negro", TemaBlancoNegro, false, ["#FFFFFF", "#111111", "#E0BC4F"]),
        new(IdCafetal, "Cafetal", TemaCafetal, false, ["#E4EEDC", "#17452F", "#B01638"]),
        new(IdNoche, "Barra de noche", TemaNoche, true, ["#10252B", "#6B2430", "#F4B860"]),
    ];

    /// <summary>El tema con ese id; si no existe (valor viejo, vacío o manipulado), el Café.</summary>
    public static TemaVisual Buscar(string? id) => Todos.FirstOrDefault(t => t.Id == id) ?? Todos[0];

    public static MudTheme Por(string? id) => Buscar(id).Mud;
}
