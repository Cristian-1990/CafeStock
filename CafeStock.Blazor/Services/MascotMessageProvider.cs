namespace CafeStock.Blazor.Services;

/// <summary>
/// Claves = ruta relativa EXACTA tal como la declara cada @page. Stock, Catálogo y Recepcionar
/// tienen ruta nueva ("stock", "catalogo", "recepcionar") y conservan la antigua como alias
/// ("productos", "lista-detallada", "lista-compra"): ver RutasAntiguas. Rutas de detalle/edición (p.ej. "productos/5", "productos/nuevo") no están aquí a
/// propósito: no tienen mensaje propio, Get() devuelve null para ellas.
/// </summary>
public class MascotMessageProvider : IMascotMessageProvider
{
    private static readonly Dictionary<string, (MascotPose Pose, string Mensaje)> Mensajes = new()
    {
        // Inicio (ruta vacía): el león con la bolsa de café, ya con el diseño definitivo.
        [""] = (MascotPose.Producto,
            "¡Bienvenido a CafeStock! Desde aquí gestionas proveedores, tu catálogo de productos, la reposición de stock y el café. Vamos paso a paso."),

        ["hoy-toca"] = (MascotPose.Tablet,
            "Esto es lo que toca hoy: qué llega, a quién hay que hacerle el stock y qué se ha agotado. Se va tachando solo a medida que lo hacéis."),

        ["facturas"] = (MascotPose.Albaranes,
            "Aquí consultas el historial de compras con su factura o albarán adjunto. Si buscas las de un proveedor concreto, entra en su ficha y toca 'Ver facturas'."),

        ["vender"] = (MascotPose.Celebracion,
            "¡Un café más! Toca un recuadro del mapa cuando uses o vendas un paquete: queda marcado con tu nombre y así sabemos cuánto se ha consumido de cada uno."),

        ["recepcionar"] = (MascotPose.Recepcion,
            "Aquí confirmas lo que ha llegado del pedido. Marca las cantidades recibidas y el stock se actualiza solo. Si algo no llega completo, no pasa nada: queda pendiente para la próxima entrega."),

        ["stock"] = (MascotPose.Caja,
            "Esta es tu lista de reposición: la columna 'Necesario' te dice qué falta comprar según el máximo de cada producto. Toca el logo de un proveedor para hacer su stock; al terminar podrás generar su pedido."),

        ["catalogo"] = (MascotPose.Producto,
            "Este es tu catálogo: cada producto con su foto, proveedor y precio de referencia. Toca uno para ver o editar sus datos."),

        ["escandallo"] = (MascotPose.Producto,
            "Aquí ves lo que cuesta cada receta. Enlaza cada ingrediente con el producto que compras: solo hay que hacerlo una vez y vale para todas las recetas."),

        ["proveedores"] = (MascotPose.Telefono,
            "Aquí tienes el contacto de cada proveedor: teléfono, día de reparto y notas. También puedes ver su historial de compras desde su ficha."),

        ["informes"] = (MascotPose.Tablet,
            "Aquí analizas cómo va el negocio: gasto por proveedor, evolución de precios y comparativas mes a mes."),
    };

    // Rutas antiguas que siguen abriendo la misma página (enlaces y marcadores guardados).
    private static readonly Dictionary<string, string> RutasAntiguas = new()
    {
        ["productos"] = "stock",
        ["lista-detallada"] = "catalogo",
        ["lista-compra"] = "recepcionar",
    };

    public (MascotPose Pose, string Mensaje)? Get(string relativePath) =>
        Mensajes.TryGetValue(RutasAntiguas.GetValueOrDefault(relativePath, relativePath), out var entry) ? entry : null;
}
