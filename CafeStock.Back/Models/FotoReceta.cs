namespace CafeStock.Back.Models;

/// <summary>La foto de una receta tal como la da el Recetario. Tipo es el de la imagen ("image/webp").</summary>
public record FotoReceta(byte[] Contenido, string Tipo);
