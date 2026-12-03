/// <summary>
/// Guarda a fase (região) escolhida no menu para a cena do jogo usar.
/// Continua valendo no "Jogar de novo" (a cena recarrega, a escolha fica).
/// </summary>
public static class RegionSelection
{
    public static RegionData Current { get; set; }
}
