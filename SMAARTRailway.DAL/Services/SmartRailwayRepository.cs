
namespace SMAARTRailway.DAL.Services
{
    using Microsoft.Extensions.Configuration;
    using Npgsql;
    using SMAARTRailway.DAL.Models;
    using SMAARTRailway.Model;
    using System.Security.Claims;

    public class SmartRailwayRepository
    {
        private readonly string _connectionString;
        private readonly List<string> _designations = ["CLI", "LP", "ALP"];

        public SmartRailwayRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("SmartRailDB");
            if (string.IsNullOrWhiteSpace(_connectionString))
            {
                throw new ArgumentNullException("Database Connection string 'SmartRailDB' not found.");
            }
        }

        public async Task<List<LocoPilot>> GetLocoPilots(string designation, string crewId = "")
        {
            bool hasWhereCondition = false;
            string _sql = @"select lp.id, lp.pilotid , lp.firstname, lp.lastname, lp.designation, lp.headquarters, lp.is_active, lp.cliid, concat(cli.firstname, ' ',cli.lastname) cliname
                from ""Railway"".""LocoPilot"" lp
                left join ""Railway"".""LocoPilot"" cli on cli.pilotid = lp.cliid ";
            if (IsValidDesignation(designation))
            {
                hasWhereCondition = true;
                _sql += @"where lp.designation='" + designation.ToUpper() + "' ";
            }
            if (!string.IsNullOrWhiteSpace(crewId))
                _sql += hasWhereCondition ? " and lp.pilotid='" + crewId + "' " : " where lp.pilotid='" + crewId + "' ";

            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(_sql, conn);
            await using var reader = await cmd.ExecuteReaderAsync();
            var result = new List<LocoPilot>();
            while (await reader.ReadAsync())
            {
                long id = reader.GetInt64(reader.GetOrdinal("id"));
                string pilotId = reader.GetString(reader.GetOrdinal("pilotid"));
                string firstName = reader.GetString(reader.GetOrdinal("firstname"));
                string lastName = reader.GetString(reader.GetOrdinal("lastname"));
                string desig = reader.GetString(reader.GetOrdinal("designation"));
                string headQuarters = reader.GetString(reader.GetOrdinal("headquarters"));
                string cliId = reader.IsDBNull(reader.GetOrdinal("cliid")) ? null : reader.GetString(reader.GetOrdinal("cliid"));
                string cliName = reader.IsDBNull(reader.GetOrdinal("cliname")) ? null : reader.GetString(reader.GetOrdinal("cliname"));
                bool isActive = reader.GetBoolean(reader.GetOrdinal("is_active"));
                result.Add(new LocoPilot
                {
                    Id = id,
                    CrewId = pilotId,
                    FirstName = firstName,
                    LastName = lastName,
                    Designation = desig,
                    HeadQuarters = headQuarters,
                    CliId = cliId,
                    CliName = cliName,
                    IsActive = isActive
                });
            }

            return result;
        }

        private bool IsValidDesignation(string designation)
        {
            return !string.IsNullOrWhiteSpace(designation) && _designations.Contains(designation.ToUpper());
        }

        public async Task<List<LocoPilot>> SaveLocoPilot(LocoPilot locoPilot)
        {
            string _sql =
                @"INSERT INTO ""Railway"".""LocoPilot""(pilotid, firstname, lastname, designation, headquarters, cliid, is_active) 
                  VALUES(@pilotid, @firstname, @lastname, @designation, @headquarters, @cliid, @is_active) ";

            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(_sql, conn);
            cmd.Parameters.AddWithValue("pilotid", locoPilot.CrewId);
            cmd.Parameters.AddWithValue("firstname", locoPilot.FirstName);
            cmd.Parameters.AddWithValue("lastname", locoPilot.LastName);
            cmd.Parameters.AddWithValue("designation", locoPilot.Designation);
            cmd.Parameters.AddWithValue("headquarters", locoPilot.HeadQuarters);
            cmd.Parameters.AddWithValue("cliid", locoPilot.CliId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("is_active", locoPilot.IsActive);
            var rowsAffected = await cmd.ExecuteNonQueryAsync();

            if (rowsAffected > 0)
            {
                var pilots = await GetLocoPilots(locoPilot.Designation, locoPilot.CrewId);
                return pilots;
            }

            return [];
        }

        public async Task<bool> SaveTripAnalysisRequest(LocoTripAnalysisRequest request)
        {
            string _sql =
            @"INSERT INTO ""Railway"".""LocoAnalysisRequests""(
                    id, tripDate, analysisDate, checkedBy,
                    lpCrewId, lpFirstName, lpLastName, lpDesignation, lpHeadQuarters, lpCliId,
                    alpCrewId, alpFirstName, alpLastName, alpDesignation, alpHeadQuarters, alpCliId,
                    locoNo, locoHeadQuarters, locoType, spm, maximumSpeed_KMPH,    
                    trainNo, departure, arrival, veh, length, service, loadOrEmpty, load,
                    stationFrom, fromKMNo, stationTo, toKMNo, sectionName, direction, trainMPS
                ) VALUES (
                    @id, @tripDate, NOW(), @checkedBy,
                    @lpCrewId, @lpFirstName, @lpLastName, @lpDesignation, @lpHeadQuarters, @lpCliId,
                    @alpCrewId, @alpFirstName, @alpLastName, @alpDesignation, @alpHeadQuarters, @alpCliId,
                    @locoNo, @locoHeadQuarters, @locoType, @spm, @maximumSpeed_KMPH,
                    @trainNo, @departure, @arrival, @veh, @length, @service, @loadOrEmpty, @load,
                    @stationFrom, @fromKMNo, @stationTo, @toKMNo, @sectionName, @direction, @trainMPS
                );";
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(_sql, conn);
            cmd.Parameters.AddWithValue("id", Guid.Parse(request.Id));
            cmd.Parameters.AddWithValue("tripDate", request.TripHeader.TripDate);
            cmd.Parameters.AddWithValue("checkedBy", request.TripHeader.CheckedBy ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("lpCrewId", request.LocoPilot?.CrewId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("lpFirstName", request.LocoPilot?.FirstName ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("lpLastName", request.LocoPilot?.LastName ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("lpDesignation", request.LocoPilot?.Designation ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("lpHeadQuarters", request.LocoPilot?.HeadQuarters ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("lpCliId", request.LocoPilot?.CliId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("alpCrewId", request.AsstLocoPilot?.CrewId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("alpFirstName", request.AsstLocoPilot?.FirstName ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("alpLastName", request.AsstLocoPilot?.LastName ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("alpDesignation", request.AsstLocoPilot?.Designation ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("alpHeadQuarters", request.AsstLocoPilot?.HeadQuarters ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("alpCliId", request.AsstLocoPilot?.CliId ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("alpIsActive", request.AsstLocoPilot?.IsActive ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("locoNo", request.Loco?.LocoNo ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("locoHeadQuarters", request.Loco?.HeadQuarters ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("locoType", request.Loco?.LocoType ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("spm", request.Loco?.SPM ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("maximumSpeed_KMPH", request.Loco?.MaximumSpeed_KMPH ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("trainNo", request.Train?.TrainNo ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("departure", request.Train?.Departure ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("arrival", request.Train?.Arrival ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("veh", request.Train?.VEH ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("length", request.Train?.Length ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("service", request.Train?.Service ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("loadOrEmpty", request.Train?.LoadOrEmpty ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("load", request.Train?.Load ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("stationFrom", request.Section?.StationFrom ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("fromKMNo", request.Section?.FromKMNo ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("stationTo", request.Section?.StationTo ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("toKMNo", request.Section?.ToKMNo ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("sectionName", request.Section?.SectionName ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("direction", request.Section?.Direction ?? (object)DBNull.Value);
            cmd.Parameters.AddWithValue("trainMPS", request.Section?.TrainMPS ?? (object)DBNull.Value);

            var rowsAffected = await cmd.ExecuteNonQueryAsync();

            return rowsAffected > 0;
        }

        public async Task<LocoTripAnalysisRequest> GetTripAnalysisRequest(Guid requestId)
        {
            string _sql =
            @"SELECT id, tripDate, analysisDate, checkedBy,
                    lpCrewId, lpFirstName, lpLastName, lpDesignation, lpHeadQuarters, lpCliId,
                    alpCrewId, alpFirstName, alpLastName, alpDesignation, alpHeadQuarters, alpCliId,
                    locoNo, locoHeadQuarters, locoType, spm, maximumSpeed_KMPH,    
                    trainNo, departure, arrival, veh, length, service, loadOrEmpty, load,
                    stationFrom, fromKMNo, stationTo, toKMNo, sectionName, direction, trainMPS
            FROM ""Railway"".""LocoAnalysisRequests""
            WHERE id=@requestId;";
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(_sql, conn);
            cmd.Parameters.AddWithValue("requestId", requestId);

            await using var reader = await cmd.ExecuteReaderAsync();
            var result = new LocoTripAnalysisRequest();
            while (await reader.ReadAsync())
            {
                result.Id = reader.GetGuid(reader.GetOrdinal("id")).ToString();
                result.TripHeader = new LocoTripHeader
                {
                    TripDate = reader.GetDateTime(reader.GetOrdinal("tripDate")),
                    AnalysisDate = reader.GetDateTime(reader.GetOrdinal("analysisDate")),
                    CheckedBy = reader.IsDBNull(reader.GetOrdinal("checkedBy")) ? null : reader.GetString(reader.GetOrdinal("checkedBy"))
                };
                result.LocoPilot = new LocoPilot
                {
                    CrewId = reader.IsDBNull(reader.GetOrdinal("lpCrewId")) ? null : reader.GetString(reader.GetOrdinal("lpCrewId")),
                    FirstName = reader.IsDBNull(reader.GetOrdinal("lpFirstName")) ? null : reader.GetString(reader.GetOrdinal("lpFirstName")),
                    LastName = reader.IsDBNull(reader.GetOrdinal("lpLastName")) ? null : reader.GetString(reader.GetOrdinal("lpLastName")),
                    Designation = reader.IsDBNull(reader.GetOrdinal("lpDesignation")) ? null : reader.GetString(reader.GetOrdinal("lpDesignation")),
                    HeadQuarters = reader.IsDBNull(reader.GetOrdinal("lpHeadQuarters")) ? null : reader.GetString(reader.GetOrdinal("lpHeadQuarters")),
                    CliId = reader.IsDBNull(reader.GetOrdinal("lpCliId")) ? null : reader.GetString(reader.GetOrdinal("lpCliId"))
                };
                result.AsstLocoPilot = new LocoPilot
                {
                    CrewId = reader.IsDBNull(reader.GetOrdinal("alpCrewId")) ? null : reader.GetString(reader.GetOrdinal("alpCrewId")),
                    FirstName = reader.IsDBNull(reader.GetOrdinal("alpFirstName")) ? null : reader.GetString(reader.GetOrdinal("alpFirstName")),
                    LastName = reader.IsDBNull(reader.GetOrdinal("alpLastName")) ? null : reader.GetString(reader.GetOrdinal("alpLastName")),
                    Designation = reader.IsDBNull(reader.GetOrdinal("alpDesignation")) ? null : reader.GetString(reader.GetOrdinal("alpDesignation")),
                    HeadQuarters = reader.IsDBNull(reader.GetOrdinal("alpHeadQuarters")) ? null : reader.GetString(reader.GetOrdinal("alpHeadQuarters")),
                    CliId = reader.IsDBNull(reader.GetOrdinal("alpCliId")) ? null : reader.GetString(reader.GetOrdinal("alpCliId"))
                };
                result.Loco = new Loco
                {
                    LocoNo = reader.IsDBNull(reader.GetOrdinal("locoNo")) ? null : reader.GetString(reader.GetOrdinal("locoNo")),
                    HeadQuarters = reader.IsDBNull(reader.GetOrdinal("locoHeadQuarters")) ? null : reader.GetString(reader.GetOrdinal("locoHeadQuarters")),
                    LocoType = reader.IsDBNull(reader.GetOrdinal("locoType")) ? null : reader.GetString(reader.GetOrdinal("locoType")),
                    SPM = reader.IsDBNull(reader.GetOrdinal("spm")) ? null : reader.GetString(reader.GetOrdinal("spm")),
                    MaximumSpeed_KMPH = reader.IsDBNull(reader.GetOrdinal("maximumSpeed_KMPH")) ? 0 : reader.GetDouble(reader.GetOrdinal("maximumSpeed_KMPH"))
                };
                result.Train = new Train
                {
                    TrainNo = reader.IsDBNull(reader.GetOrdinal("trainNo")) ? null : reader.GetString(reader.GetOrdinal("trainNo")),
                    Departure = reader.IsDBNull(reader.GetOrdinal("departure")) ? null : reader.GetString(reader.GetOrdinal("departure")),
                    Arrival = reader.IsDBNull(reader.GetOrdinal("arrival")) ? null : reader.GetString(reader.GetOrdinal("arrival")),
                    VEH = reader.IsDBNull(reader.GetOrdinal("veh")) ? null : reader.GetString(reader.GetOrdinal("veh")),
                    Length = reader.IsDBNull(reader.GetOrdinal("length")) ? "0" : reader.GetString(reader.GetOrdinal("length")),
                    Service = reader.IsDBNull(reader.GetOrdinal("service")) ? null : reader.GetString(reader.GetOrdinal("service")),
                    LoadOrEmpty = reader.IsDBNull(reader.GetOrdinal("loadOrEmpty")) ? null : reader.GetString(reader.GetOrdinal("loadOrEmpty")),
                    Load = reader.IsDBNull(reader.GetOrdinal("load")) ? 0 : reader.GetDouble(reader.GetOrdinal("load"))
                };
                result.Section = new Section
                {
                    StationFrom = reader.IsDBNull(reader.GetOrdinal("stationFrom")) ? null : reader.GetString(reader.GetOrdinal("stationFrom")),
                    FromKMNo = reader.IsDBNull(reader.GetOrdinal("fromKMNo")) ? 0 : reader.GetDouble(reader.GetOrdinal("fromKMNo")),
                    StationTo = reader.IsDBNull(reader.GetOrdinal("stationTo")) ? null : reader.GetString(reader.GetOrdinal("stationTo")),
                    ToKMNo = reader.IsDBNull(reader.GetOrdinal("toKMNo")) ? 0 : reader.GetDouble(reader.GetOrdinal("toKMNo")),
                    SectionName = reader.IsDBNull(reader.GetOrdinal("sectionName")) ? null : reader.GetString(reader.GetOrdinal("sectionName")),
                    Direction = reader.IsDBNull(reader.GetOrdinal("direction")) ? null : reader.GetString(reader.GetOrdinal("direction")),
                    TrainMPS = reader.IsDBNull(reader.GetOrdinal("trainMPS")) ? 0 : reader.GetDouble(reader.GetOrdinal("trainMPS"))
                };
            }

            return result;
        }

        public async Task<List<LocoTripAnalysis>> GetTripAnalyses()
        {
            string _sql =
            @"SELECT id, tripDate, analysisDate, checkedBy,
                    lpCrewId, lpFirstName, lpLastName, lpDesignation, lpHeadQuarters, lpCliId,
                    alpCrewId, alpFirstName, alpLastName, alpDesignation, alpHeadQuarters, alpCliId,
                    locoNo, locoHeadQuarters, locoType, spm, maximumSpeed_KMPH,    
                    trainNo, departure, arrival, veh, length, service, loadOrEmpty, load,
                    stationFrom, fromKMNo, stationTo, toKMNo, sectionName, direction, trainMPS
            FROM ""Railway"".""LocoAnalysisRequests""
            ORDER BY analysisDate DESC ";
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(_sql, conn);

            await using var reader = await cmd.ExecuteReaderAsync();
            var tripList = new List<LocoTripAnalysis>();
            int index = 1;
            while (await reader.ReadAsync())
            {
                var trip = new LocoTripAnalysis();
                trip.Id = index++;
                trip.TripAnalysisRequestId = reader.GetGuid(reader.GetOrdinal("id"));

                trip.TripDate = reader.GetDateTime(reader.GetOrdinal("tripDate"));
                trip.AnalysisDate = reader.GetDateTime(reader.GetOrdinal("analysisDate"));
                trip.CheckedBy = reader.IsDBNull(reader.GetOrdinal("checkedBy")) ? string.Empty : reader.GetString(reader.GetOrdinal("checkedBy"));

                trip.LpCrewId = reader.IsDBNull(reader.GetOrdinal("lpCrewId")) ? string.Empty : reader.GetString(reader.GetOrdinal("lpCrewId"));
                trip.LpFirstName = reader.IsDBNull(reader.GetOrdinal("lpFirstName")) ? string.Empty : reader.GetString(reader.GetOrdinal("lpFirstName"));
                trip.LpLastName = reader.IsDBNull(reader.GetOrdinal("lpLastName")) ? string.Empty : reader.GetString(reader.GetOrdinal("lpLastName"));
                trip.LpDesignation = reader.IsDBNull(reader.GetOrdinal("lpDesignation")) ? string.Empty : reader.GetString(reader.GetOrdinal("lpDesignation"));
                trip.LpHeadQuarters = reader.IsDBNull(reader.GetOrdinal("lpHeadQuarters")) ? string.Empty : reader.GetString(reader.GetOrdinal("lpHeadQuarters"));
                //trip.LpCliId = reader.IsDBNull(reader.GetOrdinal("lpCliId")) ? string.Empty : reader.GetString(reader.GetOrdinal("lpCliId"));
                trip.AlpCrewId = reader.IsDBNull(reader.GetOrdinal("alpCrewId")) ? string.Empty : reader.GetString(reader.GetOrdinal("alpCrewId"));
                trip.AlpFirstName = reader.IsDBNull(reader.GetOrdinal("alpFirstName")) ? string.Empty : reader.GetString(reader.GetOrdinal("alpFirstName"));
                trip.AlpLastName = reader.IsDBNull(reader.GetOrdinal("alpLastName")) ? string.Empty : reader.GetString(reader.GetOrdinal("alpLastName"));
                trip.AlpDesignation = reader.IsDBNull(reader.GetOrdinal("alpDesignation")) ? string.Empty : reader.GetString(reader.GetOrdinal("alpDesignation"));
                trip.AlpHeadQuarters = reader.IsDBNull(reader.GetOrdinal("alpHeadQuarters")) ? string.Empty : reader.GetString(reader.GetOrdinal("alpHeadQuarters"));
                //trip.AlpCliId = reader.IsDBNull(reader.GetOrdinal("alpCliId")) ? string.Empty : reader.GetString(reader.GetOrdinal("alpCliId"));
                trip.LocoNo = reader.IsDBNull(reader.GetOrdinal("locoNo")) ? string.Empty : reader.GetString(reader.GetOrdinal("locoNo"));
                trip.LocoHeadQuarters = reader.IsDBNull(reader.GetOrdinal("locoHeadQuarters")) ? string.Empty : reader.GetString(reader.GetOrdinal("locoHeadQuarters"));
                trip.LocoType = reader.IsDBNull(reader.GetOrdinal("locoType")) ? string.Empty : reader.GetString(reader.GetOrdinal("locoType"));
                trip.LocoSPM = reader.IsDBNull(reader.GetOrdinal("spm")) ? string.Empty : reader.GetString(reader.GetOrdinal("spm"));
                trip.MaximumSpeed_KMPH = reader.IsDBNull(reader.GetOrdinal("maximumSpeed_KMPH")) ? 0 : reader.GetDouble(reader.GetOrdinal("maximumSpeed_KMPH"));

                tripList.Add(trip);
            }

            return tripList;
        }

        public async Task<List<TrainJourneyPair>> GetLocomotiveStopages(string locoNo)
        {
            await using var conn = new NpgsqlConnection(_connectionString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(
                @"SELECT JourneyDate, PairNumber, StartTime, StopTime, Avg_Speed_KMPH, Status FROM get_train_journey_pairs(@locoNo)", conn);
            cmd.Parameters.AddWithValue("locoNo", locoNo);

            await using var reader = await cmd.ExecuteReaderAsync();
            var result = new List<TrainJourneyPair>();
            while (await reader.ReadAsync())
            {
                result.Add(new TrainJourneyPair
                {
                    TrainNo = locoNo,
                    LocoNo = locoNo,
                    JourneyDate = reader.GetDateTime(reader.GetOrdinal("JourneyDate")),
                    PairNumber = reader.GetInt32(reader.GetOrdinal("PairNumber")),
                    StartTime = reader.GetTimeSpan(reader.GetOrdinal("StartTime")),
                    StopTime = reader.GetTimeSpan(reader.GetOrdinal("StopTime")),
                    Avg_Speed_KMPH = reader.GetDouble(reader.GetOrdinal("Avg_Speed_KMPH")),
                    Status = reader.GetString(reader.GetOrdinal("Status"))
                });
            }

            return result;
        }
    }
}
