using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using TrackRaceWebSocket;
using TrackRaceWebSocket.Data;
using TrackRaceWebSocket.Services;
using TrackRaceWebSocket.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile(
    "appsettings.json",
    optional: false,
    reloadOnChange: false);
builder.Services.AddSingleton<RacerRepository>();
builder.Services.AddSingleton<RaceRepository>();
builder.Services.AddSingleton<RaceRacersRepository>();
builder.Services.AddSingleton<RaceResultsRepository>();
builder.Services.AddSingleton<RaceManager>();
builder.Services.AddSingleton<TrackRepository>();

builder.Services.AddSingleton<ITrackEffectFactory, TrackEffectFactory>();

var app = builder.Build();
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseWebSockets();

app.Map("/basketball/ws", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    var ticktime = 2 * 1000; // ms

    var socket  = await context.WebSockets.AcceptWebSocketAsync();
    var home = new BasketballTeam("Germantown Shooters", new[]
    {
        new BasketballPlayer("A. Parker",BasketballPosition.PG,  68, 76, 88, 85,  35, 25, 40, 80, 86,  54, 60, 58, 30,  45, 52, 74, 88),
        new BasketballPlayer("B. Rivers",BasketballPosition.SG,  70, 72, 84, 82,  30, 35, 60, 74, 78,  58, 62, 60, 32,  48, 55, 76, 85),
        new BasketballPlayer("C. Morgan",BasketballPosition.SF,  78, 74, 77, 78,  45, 30, 40, 70, 72,  60, 70, 68, 48,  62, 70, 80, 88),
        new BasketballPlayer("D. Hayes",BasketballPosition.PF,   84, 68, 65, 74,  60, 25, 15, 62, 66,  62, 74, 70, 70,  78, 82, 82, 90),
        new BasketballPlayer("E. Carter",BasketballPosition.C,   86, 62, 50, 70,  70, 15,  5, 58, 60,  64, 78, 74, 84,  90, 92, 84, 92),
    });

    var away = new BasketballTeam("Milwaukee Boards", new[]
    {
        new BasketballPlayer("J. Stone",BasketballPosition.PG,  64, 70, 80, 83,  28, 30, 55, 78, 82,  66, 76, 75, 38,  46, 52, 73, 86),
        new BasketballPlayer("K. Allen",BasketballPosition.SG,  72, 76, 86, 84,  32, 35, 58, 72, 76,  62, 74, 72, 40,  50, 56, 76, 84),
        new BasketballPlayer("L. James",BasketballPosition.SF,  82, 78, 79, 79,  44, 34, 44, 74, 80,  64, 78, 76, 58,  66, 72, 81, 90),
        new BasketballPlayer("M. Grant",BasketballPosition.PF,  85, 70, 62, 75,  62, 22, 12, 64, 68,  62, 78, 74, 72,  84, 86, 83, 90),
        new BasketballPlayer("N. Oaks",BasketballPosition.C,    88, 64, 50, 71,  70, 18,  6, 58, 60,  64, 80, 76, 86,  92, 94, 85, 92),
    });

    var sim = new BasketballSimulator(home, away);//seed: 42);
    //sim.SimulateGame(home, away, verbose: true);

    var buffer = new byte[1024];
    while (socket.State == WebSocketState.Open)
    {
        //var result = await socket.ReceiveAsync(buffer, default);
        //if (result.MessageType == WebSocketMessageType.Close)
        //{
        //    break;
        //}

        var begin = DateTime.Now;
        //var possessionOutcome = sim.SimulatePossession();
        var outcome = sim.Next();
        var end = DateTime.Now;
        var elapsed = (end - begin).TotalMilliseconds;
        var wait = ticktime - (int)elapsed;
        if (wait > 0)
        {
            await Task.Delay(wait);
        }

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
        var payload = JsonSerializer.Serialize(outcome, options);
        var buff = Encoding.UTF8.GetBytes(payload);

        await socket.SendAsync(buff, WebSocketMessageType.Text, true, CancellationToken.None);
        //foreach (var ws in _clients)
        //{
        //    if (ws.State != WebSocketState.Open)
        //        continue;
        //    try
        //    {
        //        await ws.SendAsync(buff, WebSocketMessageType.Text, true, CancellationToken.None);
        //    }
        //    catch { }
        //}

        var propertyValue = outcome.GetType().GetProperty("Type")?.GetValue(outcome, null);
        if (propertyValue == "GameOver")
        {
            break;
        }
    }

    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "", default);

    Console.WriteLine("Tip: set verbose = true in SimulateGame to see a full play log.");
});

app.Map("/race/ws", async context =>
{
    if (!context.WebSockets.IsWebSocketRequest)
    {
        context.Response.StatusCode = 400;
        return;
    }

    var socket  = await context.WebSockets.AcceptWebSocketAsync();
    var manager = context.RequestServices.GetRequiredService<RaceManager>();
    manager.AddClient(socket);
    manager.CreateRace();

    var buffer = new byte[1024];
    while (socket.State == WebSocketState.Open)
    {
        var result = await socket.ReceiveAsync(buffer, default);
        if (result.MessageType == WebSocketMessageType.Close)
        {
            break;
        }
        if (result.MessageType == WebSocketMessageType.Text)
        {
            var msg = Encoding.UTF8.GetString(buffer, 0, result.Count);
            try
            {
                var doc = JsonDocument.Parse(msg);
                if (doc.RootElement.TryGetProperty("action", out var actionProp))
                {
                    var action = actionProp.GetString();
                    if (action == "restart")
                    {
                        manager.EndRace();
                        manager.CreateRace();
                    }
                }
            }
            catch {  }
        }
    }

    await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "", default);
});

app.MapGet("/race-history", (RaceRepository raceRepo, RaceResultsRepository resultsRepo, RacerRepository racerRepo, TrackRepository trackRepo) => {
    var racers = racerRepo.LoadRacers();
    var races = raceRepo.GetRecentRaces(5);
    var summaries = new List<object>();
    foreach (var race in races) {
        var results = resultsRepo.GetRaceResults(race.Id);
        if (results.Count > 0) {
            var winner = results.OrderBy(r => r.Place).First();
            var winnerRacer = racers.FirstOrDefault(r => (racerRepo.GetRacerIdByName(r.Name) ?? 0) == winner.RacerId);
            if (winnerRacer == null) {
                // fallback: try to find by ID directly if available
                winnerRacer = racers.FirstOrDefault(r => r.Id == winner.RacerId);
            }
            var track = trackRepo.GetTrackById(race.TrackId);
            summaries.Add(new {
                date = race.Date.ToString("yyyy-MM-dd HH:mm"),
                name = race.Name,
                track = track != null ? track.Name : "?",
                trackStyle = track?.Style.ToString() ?? "?",
                winnerName = winnerRacer?.Name ?? "?",
                winnerTime = winner.FinishedTime
            });
        }
    }
    return Results.Json(summaries);
});

app.MapGet("/racer-podiums", (RaceResultsRepository resultsRepo, RacerRepository racerRepo) => {
    var racers = racerRepo.LoadRacers();
    var allResults = new List<(int RacerId, int Place)>();
    foreach (var racer in racers)
    {
        // Get all results for this racer
        foreach (var raceResult in resultsRepo.GetAllResultsForRacer(racer.Id))
        {
            allResults.Add((raceResult.RacerId, raceResult.Place));
        }
    }
    // Aggregate podiums
    var podiums = racers.Select(r => new {
        name = r.Name,
        color = r.Color,
        first = allResults.Count(res => res.RacerId == (r.Id) && res.Place == 1),
        second = allResults.Count(res => res.RacerId == (r.Id) && res.Place == 2),
        third = allResults.Count(res => res.RacerId == (r.Id) && res.Place == 3)
    });
    return Results.Json(podiums);
});

app.MapGet("/racer-results/{racerId:int}", (int racerId, RaceResultsRepository resultsRepo) => {
    var results = resultsRepo.GetAllResultsForRacer(racerId);
    return Results.Json(results);
});

app.Run();
