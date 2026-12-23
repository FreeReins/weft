using Microsoft.Extensions.DependencyInjection;

namespace Weft.Boards;

/// <summary>Wires up the board managers and the engines behind them. Empty until M2 adds boards, lists and cards.</summary>
public static class BoardsRegistration
{
    public static IServiceCollection AddBoards(this IServiceCollection services) => services;
}
