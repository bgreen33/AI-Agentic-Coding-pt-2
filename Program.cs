try
{
    Game game = new Game();
    game.StartGame();
}
catch (Exception ex)
{
    Console.ForegroundColor = ConsoleColor.Red;
    Console.WriteLine($"The game could not start: {ex.Message}");
    Console.ResetColor();
}
