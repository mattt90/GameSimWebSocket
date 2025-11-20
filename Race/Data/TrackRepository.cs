using System.Collections.Generic;
using TrackRaceWebSocket.Models;

namespace TrackRaceWebSocket.Data;

public class TrackRepository
{
    // For now, use a static list. You can later move this to a DB if needed.
    private static readonly List<Track> Tracks = new()
    { // 500 - 10000
        new Track { Id = 1, Name = "Classic Oval", Length = 500, Style = TrackStyle.Blacktop },
        new Track { Id = 2, Name = "Desert Sprint", Length = 500, Style = TrackStyle.Sand },
        new Track { Id = 3, Name = "Clay Circuit", Length = 500, Style = TrackStyle.Clay },
        new Track { Id = 4, Name = "Dirt Thunder", Length = 500, Style = TrackStyle.Dirt },
        new Track { Id = 5, Name = "Mountain Pass", Length = 500, Style = TrackStyle.Stone },
    };

    public Track GetRandomTrack()
    {
        var random = new Random();
        int index = random.Next(Tracks.Count);
        return Tracks[index];
    }
    public List<Track> GetAllTracks() => Tracks;
    public Track? GetTrackById(int id) => Tracks.Find(t => t.Id == id);
}
