using Windows.Devices.Radios;

namespace VexaDesk.Radios;

public sealed record RadioStatus(bool Available, bool On, string Name);

/// <summary>Wi-Fi and Bluetooth state through the Windows Radio API (Windows.Devices.Radios).</summary>
public static class RadioService
{
    public static async Task<RadioStatus> GetAsync(RadioKind kind)
    {
        try
        {
            var radios = await Radio.GetRadiosAsync();
            var radio = radios.FirstOrDefault(item => item.Kind == kind);
            if (radio is null) return new RadioStatus(false, false, "");
            return new RadioStatus(true, radio.State == RadioState.On, radio.Name);
        }
        catch
        {
            return new RadioStatus(false, false, "");
        }
    }

    public static async Task<bool> SetAsync(RadioKind kind, bool on)
    {
        try
        {
            var radios = await Radio.GetRadiosAsync();
            var radio = radios.FirstOrDefault(item => item.Kind == kind);
            if (radio is null) return false;
            var result = await radio.SetStateAsync(on ? RadioState.On : RadioState.Off);
            return result == RadioAccessStatus.Allowed;
        }
        catch
        {
            return false;
        }
    }
}
