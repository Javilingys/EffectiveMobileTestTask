namespace EffectiveMobile.Core.Abstractions;

public interface IAdPlatformService
{
    /// <summary>
    /// Перезаписать индекс из потока файла.
    Task LoadAsync(Stream input);

    /// <summary>
    /// Вернуть список площадок, подходящих для указанной локации.
    /// </summary>
    IReadOnlyCollection<string> Find(string location);
}
