using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TrackRaceWebSocket.Data;
using TrackRaceWebSocket.Models;

namespace TrackRaceWebSocket.Services;

public class RaceManager
{
    private readonly List<Racer> _racers = new();
    private readonly ConcurrentBag<WebSocket> _clients = new();
    private bool _running;
    private readonly RacerRepository _repo;
    private readonly RaceRepository _raceRepo;
    private readonly RaceRacersRepository _raceRacersRepo;
    private readonly RaceResultsRepository _raceResultsRepo;
    private readonly TrackRepository _trackRepo;
    private readonly ITrackEffectFactory _trackEffectFactory;
    private int? _currentRaceId;
    private readonly List<string> _stateBacklog = new();
    private const int MaxBacklog = 100;

    public RaceManager(
        RacerRepository repo,
        RaceRepository raceRepo,
        RaceRacersRepository raceRacersRepo,
        RaceResultsRepository raceResultsRepo,
        TrackRepository trackRepo,
        ITrackEffectFactory trackEffectFactory)
    {
        _repo = repo;
        _raceRepo = raceRepo;
        _raceRacersRepo = raceRacersRepo;
        _raceResultsRepo = raceResultsRepo;
        _trackRepo = trackRepo;
        _trackEffectFactory = trackEffectFactory;
        var loaded = _repo.LoadRacers();
        _racers.AddRange(loaded);
        
        if (_racers.Count == 0)
        {
            // Insert default racers if DB is empty
            var defaults = new[]
            {
                new Racer (5,5,5,5) { Name="Control", Color="#654321" },
                new Racer (9,6,2,3) { Name="Bolt",  Color="#FFD700" },
                new Racer (6,9,2,3) { Name="Flash", Color="#00CED1" },
                new Racer (9,6,3,2) { Name="Dash",  Color="#FF69B4" },
                new Racer (6,9,3,2) { Name="Zoom",  Color="#ADFF2F" },
                new Racer (2,3,9,6) { Name="Blaze", Color="#FF4500" },
                new Racer (2,3,9,6) { Name="Comet",  Color="#1E90FF" },
                new Racer (3,2,9,6) { Name="Vortex", Color="#8A2BE2" },
            };
            foreach (var r in defaults)
                _repo.InsertRacer(r);
            _racers.Clear();
            _racers.AddRange(_repo.LoadRacers());
        }
    }

    public void AddClient(WebSocket socket)
    {
        _clients.Add(socket);
        SendBacklog(socket);
    }

    public void RemoveClient(WebSocket socket)
    {
        // no direct removal in ConcurrentBag; clients will be cleaned up on send error
    }

    public void CreateRace()
    {
        if (_running) return;
        _running = true;
        var racerIds = _racers.Select(r => _repo.GetRacerIdByName(r.Name) ?? 0).ToList();
        var track = _trackRepo.GetRandomTrack();
        _currentRaceId = _raceRepo.CreateRace($"Race {DateTime.UtcNow:yyyyMMddHHmmss}", "Main Stadium", track.Id);
        _raceRacersRepo.AddRacersToRace(_currentRaceId.Value, racerIds);
        _ = RunLoopAsync();
    }

    public void EndRace()
    {
        // Save race results if race is running and has a valid ID
        if (_running && _currentRaceId.HasValue)
        {
            var results = _racers
                .Where(r => r.Finished)
                .OrderBy(r => r.FinishedTime)
                .Select((r, i) => (
                    RacerId: _repo.GetRacerIdByName(r.Name) ?? r.Id,
                    FinishedTime: r.FinishedTime,
                    Place: i + 1
                ))
                .ToList();
            if (results.Count > 0)
            {
                _raceResultsRepo.SaveRaceResults(_currentRaceId.Value, results);
            }
        }
        foreach (var r in _racers)
        {
            r.Reset();
        }
        _running = false;
    }

    private async Task RunLoopAsync()
    {
        var rnd = new Random();
        var race = _currentRaceId.HasValue ? _raceRepo.GetRace(_currentRaceId.Value) : null;
        var track = race != null ? _trackRepo.GetTrackById(race.TrackId) : null;
        var trackEffect = _trackEffectFactory.GetTrackEffect(track!.Style);
        
        var raceInfo = new RaceData
        {
            Name = race!.Name,
            Track = track!.Name,
            TrackStyle = track!.Style.ToString(),
            TrackLength = track!.Length,
        };

        var initLeaderboard = _racers
            .Select((r, i) => new RaceLeaderboard { Name = r.Name, Color = r.Color, Position = r.Position, Speed = r.Speed, Finished = r.Finished, FinishedTime = r.FinishedTime, Index = i, Place = i + 1 })
            .OrderByDescending(r => r.Position)
            .ThenBy(r => r.FinishedTime)
            //.Select((r, i) => new { r.Name, r.Color, r.Position, r.Speed, r.Finished, r.FinishedTime, Place = i + 1 })
            .ToList();

        await SendUpdateToClientsAsync(initLeaderboard, raceInfo);
        await Task.Delay(2000); // Delay 2 seconds


        //var last = DateTime.UtcNow;
        //var start = last;
        var delay = 50;

        while (_racers.Any(r => !r.Finished))
        {
            //var now = DateTime.UtcNow;
            //var dt = (now - last).TotalSeconds;
            //last = now;

            foreach (var r in _racers.Where(r => !r.Finished))
            {
                delay = r.UpdatePosition(track!, trackEffect, race!.Variability);
                //r.UpdatePosition(dt, track!, trackEffect, race!.Variability, last, start);
            }

            // broadcast state to each client
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            // Add leaderboard ordering to payload
            var leaderboard = _racers
                .Select((r, i) => new RaceLeaderboard { Name = r.Name, Color = r.Color, Position = r.Position, Speed = r.Speed, Finished = r.Finished, FinishedTime = r.FinishedTime, Index = i, Place = i + 1 })
                .OrderByDescending(r => r.Position)
                .ThenBy(r => r.FinishedTime)
                .ToList();
            // Get current race info for overlay

            await SendUpdateToClientsAsync(leaderboard, raceInfo);
            await Task.Delay(delay);
        }
        EndRace();
    }

    public async Task SendUpdateToClientsAsync(List<RaceLeaderboard> leaderboard, RaceData raceInfo)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        var payload = JsonSerializer.Serialize(new { racers = _racers, leaderboard, raceInfo }, options);
        var buffer = Encoding.UTF8.GetBytes(payload);

        foreach (var ws in _clients)
        {
            if (ws.State != WebSocketState.Open)
                continue;
            try
            {
                await ws.SendAsync(buffer, WebSocketMessageType.Text, true, CancellationToken.None);
            }
            catch { }
        }
    }

    public void SendBacklog(WebSocket socket)
    {
        foreach (var state in _stateBacklog)
        {
            var buffer = Encoding.UTF8.GetBytes(state);
            if (socket.State == WebSocketState.Open)
            {
                socket.SendAsync(buffer, WebSocketMessageType.Text, true, CancellationToken.None).Wait();
            }
        }
    }
}
