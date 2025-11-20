using TrackRaceWebSocket.Models;

namespace TrackRaceWebSocket.Services;

public interface ITrackEffectFactory
{
    TrackEffect GetTrackEffect(TrackStyle style);
}