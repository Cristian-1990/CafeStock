using CafeStock.Back.Models.Agenda;

namespace CafeStock.Back.Services.Agenda;

/// <summary>
/// Lo que toca hoy en la cafetería (pantalla Hoy toca): recepciones, stocks por hacer, pedidos atrasados y
/// productos agotados. Las reglas están en <see cref="CalculadoraAgenda"/>.
/// </summary>
public interface IAgendaService
{
    Task<AgendaDia> ObtenerHoyAsync();
}
