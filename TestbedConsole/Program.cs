using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using SMAARTRailway.DAL.Services;

class Program
{
    static async Task Main()
    {
        try
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(Directory.GetCurrentDirectory())
                .AddJsonFile("appsettings.json")
                .Build();

            var repo = new SmartRailwayRepository(config);
            
            var pilots = await repo.GetLocoPilots(null);
            Console.WriteLine("List of Loco Pilots...");
            Console.WriteLine($" CrewId | FirstName LastName | Designation | Head Quarters | Active ");
            foreach (var p in pilots)
            {
                Console.WriteLine($"{p.CrewId} | {p.FirstName} {p.LastName} | {p.Designation} | {p.HeadQuarters} | {p.IsActive}");
            }
            var schedules = await repo.GetLocomotiveStopages("22834");

            foreach (var s in schedules)
            {
                Console.WriteLine($"{s.PairNumber}. {s.TrainNo} - {s.LocoNo} {s.JourneyDate} {s.StartTime} {s.StopTime}");
            }
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine(ex);
        }
        Console.WriteLine("Press any key to exit...");
        Console.ReadKey();
    }
}
