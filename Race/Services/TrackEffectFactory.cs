using TrackRaceWebSocket.Models;

namespace TrackRaceWebSocket.Services;

public class TrackEffectFactory : ITrackEffectFactory
{
    private IConfiguration _configuration;
    public TrackEffectFactory(
        IConfiguration configuration)
    {
        _configuration = configuration;
    }
    public TrackEffect GetTrackEffect(TrackStyle style)
    {
        return _configuration.GetSection($"TrackEffects:{style}")
            .Get<TrackEffect>() ?? new TrackEffect();
    }
}