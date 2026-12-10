using System.Threading.Tasks;

// IConfigService.cs (Assets/Scripts/Services): what, not how
public interface IConfigService
{
    EconomyConfig Economy { get; }
    Task FetchAsync();
}

