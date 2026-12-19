namespace RPGGame;

public interface ICharacterRepository
{
    IReadOnlyList<Character> LoadAll();
    void SaveAll(IEnumerable<Character> characters);
}

public interface IGameOutput
{
    void WriteLine(string message);
}

public interface IGameLogger
{
    void Info(string message);
    void Warning(string message);
    void Error(string message, Exception? exception = null);
}
