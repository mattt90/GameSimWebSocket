using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TrackRaceWebSocket.Models;
using TrackRaceWebSocket.Services;

namespace TrackRaceWebSocket
{
    public class TrackTournament
    {
        public List<Race> Races { get; private set; } = new List<Race>();
        private readonly RaceManager _raceManager;

        public TrackTournament(RaceManager raceManager)
        {
            _raceManager = raceManager;
        }

        public void AddRace(Race race)
        {
            Races.Add(race);
        }

        public async Task RunAllRacesAsync()
        {
            foreach (var race in Races)
            {
                Console.WriteLine($"Starting race: {race.Name}");
                await RunRaceAsync(race);
                Console.WriteLine($"Finished race: {race.Name}");
            }
        }

        private async Task RunRaceAsync(Race race)
        {
            // Set up the race in the repositories and start the race
            //_raceManager.CreateRaceFromEvent(race);
            //await _raceManager.WaitForRaceToFinishAsync();
        }
    }
}
